using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace IdhHarness
{
    /// <summary>
    /// Clean, self-contained Decisional WebSocket client for Unity.
    /// Speaks both channels on a single JSON-RPC 2.0 WebSocket (`/ws/game`):
    ///   1. Game Loop Channel: `game.spawn_entity`, `game.resolve_entity`, `harness.player_action`
    ///   2. Direct Inbox Channel: `inbox.item_arrived`, `inbox.item_resolved`, `harness.inbox_resolve`
    /// </summary>
    public class IdhGameClient : MonoBehaviour
    {
        [Header("Decisional Rust Daemon Connection")]
        public string WebSocketUrl = "ws://127.0.0.1:3456/ws/game";
        public string GameId = "game.unity_fps.v1";
        public string DisplayName = "Frontier Breach (Unity FPS)";
        public float ReconnectDelaySeconds = 2.5f;

        public bool IsConnected { get; private set; }
        public string ConnectionStatus { get; private set; } = "Disconnected";

        // Game Loop events
        public event Action<GameSpawnEntityParams> OnEntitySpawned;
        public event Action<GameResolveEntityParams> OnEntityResolved;
        public event Action<GameSystemAlertParams> OnSystemAlert;

        // Direct Pause-and-Focus Inbox events
        public event Action<InboxItemParams> OnInboxItemArrived;
        public event Action<InboxResolvedParams> OnInboxItemResolved;

        public event Action<string> OnStatusChanged;
        public event Action<string> OnRawWireMessage;

        private ClientWebSocket _ws;
        private CancellationTokenSource _cts;
        private readonly ConcurrentQueue<Action> _mainThreadQueue = new ConcurrentQueue<Action>();
        private int _nextRpcId = 1;

        private void Start()
        {
            _cts = new CancellationTokenSource();
            _ = ConnectionLoopAsync(_cts.Token);
        }

        private void Update()
        {
            while (_mainThreadQueue.TryDequeue(out var action))
            {
                try { action?.Invoke(); }
                catch (Exception ex) { Debug.LogError("[IDH] Main-thread handler error: " + ex); }
            }
        }

        private void OnDestroy()
        {
            if (_cts != null)
            {
                _cts.Cancel();
                _cts.Dispose();
                _cts = null;
            }
            CloseSocketQuietly();
        }

        public void SendPlayerAction(string entityId, string moveId)
        {
            if (_ws == null || _ws.State != WebSocketState.Open) return;
            int rpcId = Interlocked.Increment(ref _nextRpcId);
            string json = IdhJsonRpcBuilder.BuildPlayerActionRequest(rpcId, entityId, moveId);
            _ = SendTextAsync(json, _cts != null ? _cts.Token : CancellationToken.None);
        }

        public void SendInboxResolve(string decisionId, string optionId, bool? approved = null, string note = null)
        {
            if (_ws == null || _ws.State != WebSocketState.Open) return;
            int rpcId = Interlocked.Increment(ref _nextRpcId);
            string json = IdhJsonRpcBuilder.BuildInboxResolveRequest(rpcId, decisionId, optionId, approved, note);
            _ = SendTextAsync(json, _cts != null ? _cts.Token : CancellationToken.None);
        }

        private async Task ConnectionLoopAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    SetStatus("Connecting to " + WebSocketUrl + " ...", false);
                    _ws = new ClientWebSocket();
                    await _ws.ConnectAsync(new Uri(WebSocketUrl), ct);

                    int regId = Interlocked.Increment(ref _nextRpcId);
                    string regJson = IdhJsonRpcBuilder.BuildRegisterGameRequest(regId, GameId, DisplayName);
                    await SendTextAsync(regJson, ct);

                    SetStatus("ONLINE · " + GameId, true);
                    await ReceiveLoopAsync(_ws, ct);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex) { SetStatus("Reconnecting (" + ex.Message + ")", false); }
                finally { CloseSocketQuietly(); }

                try { await Task.Delay(TimeSpan.FromSeconds(ReconnectDelaySeconds), ct); }
                catch (OperationCanceledException) { break; }
            }
        }

        private async Task ReceiveLoopAsync(ClientWebSocket socket, CancellationToken ct)
        {
            byte[] buffer = new byte[16 * 1024];
            while (socket.State == WebSocketState.Open && !ct.IsCancellationRequested)
            {
                using (var ms = new MemoryStream())
                {
                    WebSocketReceiveResult result;
                    do
                    {
                        result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
                        if (result.MessageType == WebSocketMessageType.Close) return;
                        ms.Write(buffer, 0, result.Count);
                    } while (!result.EndOfMessage);

                    HandleIncomingJson(Encoding.UTF8.GetString(ms.ToArray()));
                }
            }
        }

        private void HandleIncomingJson(string json)
        {
            _mainThreadQueue.Enqueue(() => OnRawWireMessage?.Invoke("IN: " + json));

            JsonRpcMethodProbe probe;
            try { probe = JsonUtility.FromJson<JsonRpcMethodProbe>(json); }
            catch { return; }
            if (probe == null || string.IsNullOrEmpty(probe.method)) return;

            if (probe.method == "game.spawn_entity")
            {
                var msg = JsonUtility.FromJson<JsonRpcSpawnNotification>(json);
                if (msg != null && msg.@params != null)
                    _mainThreadQueue.Enqueue(() => OnEntitySpawned?.Invoke(msg.@params));
            }
            else if (probe.method == "game.resolve_entity")
            {
                var msg = JsonUtility.FromJson<JsonRpcResolveNotification>(json);
                if (msg != null && msg.@params != null)
                    _mainThreadQueue.Enqueue(() => OnEntityResolved?.Invoke(msg.@params));
            }
            else if (probe.method == "game.system_alert")
            {
                var msg = JsonUtility.FromJson<JsonRpcSystemAlertNotification>(json);
                if (msg != null && msg.@params != null)
                    _mainThreadQueue.Enqueue(() => OnSystemAlert?.Invoke(msg.@params));
            }
            else if (probe.method == "inbox.item_arrived")
            {
                var msg = JsonUtility.FromJson<JsonRpcInboxArrivedNotification>(json);
                if (msg != null && msg.@params != null)
                    _mainThreadQueue.Enqueue(() => OnInboxItemArrived?.Invoke(msg.@params));
            }
            else if (probe.method == "inbox.item_resolved")
            {
                var msg = JsonUtility.FromJson<JsonRpcInboxResolvedNotification>(json);
                if (msg != null && msg.@params != null)
                    _mainThreadQueue.Enqueue(() => OnInboxItemResolved?.Invoke(msg.@params));
            }
        }

        private async Task SendTextAsync(string text, CancellationToken ct)
        {
            if (_ws == null || _ws.State != WebSocketState.Open) return;
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            await _ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct);
            _mainThreadQueue.Enqueue(() => OnRawWireMessage?.Invoke("OUT: " + text));
        }

        private void SetStatus(string status, bool connected)
        {
            IsConnected = connected;
            ConnectionStatus = status;
            _mainThreadQueue.Enqueue(() => OnStatusChanged?.Invoke(status));
        }

        private void CloseSocketQuietly()
        {
            if (_ws != null)
            {
                try { _ws.Abort(); } catch { }
                try { _ws.Dispose(); } catch { }
                _ws = null;
            }
        }
    }
}
