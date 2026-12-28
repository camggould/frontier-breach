using System;
using UnityEngine;

namespace IdhHarness
{
    // ==================== GAME LOOP CHANNEL (Abstract Decisions) ====================

    [Serializable]
    public class GameMoveDto
    {
        public string move_id;
        public string label;
        public float cost;
        public string tradeoff_summary;
        public float risk_delta;
        public bool reversible = true;
    }

    [Serializable]
    public class GameSpawnEntityParams
    {
        public string entity_id;
        public string archetype; // JAM | RESOURCE_NODE | BET | HAZARD
        public float severity;
        public float cost;
        public string stream_id; // sector_01 .. sector_10
        public string principle_tension;
        public string decision_brief;
        public float urgency;
        public float risk_score;
        public float upside_variance;
        public string reversibility; // HIGH | MEDIUM | LOW
        public GameMoveDto[] available_moves;
    }

    [Serializable]
    public class GameResolveEntityParams
    {
        public string entity_id;
        public string status; // RESOLVED | REJECTED | EXPIRED
        public string feedback;
    }

    [Serializable]
    public class GameSystemAlertParams
    {
        public string level;
        public string message;
    }

    // ==================== DIRECT INBOX CHANNEL (Raw Focus / Safety Confirm) ====================

    [Serializable]
    public class InboxOptionDto
    {
        public string option_id;
        public string label;
        public string description;
        public string intent_type;
        public float cost_units;
        public float risk_delta;
        public bool reversible = true;
    }

    [Serializable]
    public class InboxItemParams
    {
        public string decision_id;
        public string kind; // ESCAPED_TO_RAW | CONFIRMING
        public string title;
        public string description;
        public string reason;
        public string raw_context_ref;
        public string category;
        public float urgency;
        public float risk_score;
        public string reversibility;
        public string pending_option_id;
        public InboxOptionDto[] options;
    }

    [Serializable]
    public class InboxResolvedParams
    {
        public string decision_id;
        public string status;
        public string chosen_option_id;
        public string reason;
    }

    // ==================== JSON-RPC 2.0 ENVELOPES ====================

    [Serializable] public class JsonRpcMethodProbe { public string jsonrpc; public string method; }
    [Serializable] public class JsonRpcSpawnNotification { public string jsonrpc; public string method; public GameSpawnEntityParams @params; }
    [Serializable] public class JsonRpcResolveNotification { public string jsonrpc; public string method; public GameResolveEntityParams @params; }
    [Serializable] public class JsonRpcSystemAlertNotification { public string jsonrpc; public string method; public GameSystemAlertParams @params; }
    [Serializable] public class JsonRpcInboxArrivedNotification { public string jsonrpc; public string method; public InboxItemParams @params; }
    [Serializable] public class JsonRpcInboxResolvedNotification { public string jsonrpc; public string method; public InboxResolvedParams @params; }

    public static class IdhJsonRpcBuilder
    {
        /// <summary>
        /// Registers this game frontend with Decisional, supplying the game developer's
        /// own `translator_context` so the Translator Agent understands how decisions map
        /// to Frontier Breach's Safe House beacons & crystal targets, plus enabling the
        /// direct `supports_inbox` pause-and-focus hook.
        /// </summary>
        public static string BuildRegisterGameRequest(int rpcId, string gameId, string displayName)
        {
            string translatorContext =
                "Frontier Breach is a sci-fi first-person extraction shooter. Each decision spawns at a Safe House Beacon with 2-4 floating shootable energy crystals. " +
                "Write crisp, concrete, distinct labels (3-5 words max) and specific 1-sentence tradeoff summaries so the player immediately understands cost vs. risk reduction vs. upside vs. reversibility. " +
                "Low-risk stabilizing moves trigger an EMP shockwave in-game; high-upside bets trigger Overdrive rapid-fire; cheap defers grant quick Shards.";

            return "{"
                + "\"jsonrpc\":\"2.0\","
                + "\"id\":" + rpcId + ","
                + "\"method\":\"harness.register_game\","
                + "\"params\":{"
                + "\"game_id\":\"" + Escape(gameId) + "\","
                + "\"display_name\":\"" + Escape(displayName) + "\","
                + "\"supported_categories\":[\"BOTTLENECK_TRIAGE\",\"RESOURCE_ALLOCATION\",\"EXPLORE_VS_EXPLOIT\",\"RISK_TRADEOFF\"],"
                + "\"supports_inbox\":true,"
                + "\"translator_context\":\"" + Escape(translatorContext) + "\","
                + "\"inbound_tools\":["
                + "{\"name\":\"game.spawn_entity\",\"description\":\"Spawn a 3D shootable decision crystal cluster inside a Sector Safe House.\",\"inputSchema\":{\"type\":\"object\"}},"
                + "{\"name\":\"game.resolve_entity\",\"description\":\"Clear the decision beacon after harness confirmation.\",\"inputSchema\":{\"type\":\"object\"}}"
                + "],"
                + "\"genre_vocabulary\":{"
                + "\"genre\":\"first_person_extraction_shooter\","
                + "\"world_theme\":\"Sunlit alien canyon outposts with Safe House shields, plasma rifles, and faceted crystal relays\","
                + "\"archetype_metaphors\":{"
                + "\"JAM\":\"Conduit Jam Relay\","
                + "\"RESOURCE_NODE\":\"Power Allocation Pylon\","
                + "\"BET\":\"Rift Overdrive Matrix\","
                + "\"HAZARD\":\"Containment Anomaly\""
                + "},"
                + "\"interaction_verbs\":[\"Stabilize & Purge\",\"Defer & Conserve\",\"Split Power Load\",\"Commit Overdrive\",\"Probe High-Upside Rift\",\"Quarantine Anomaly\"]"
                + "}}}";
        }

        public static string BuildPlayerActionRequest(int rpcId, string entityId, string moveId)
        {
            string timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
            return "{"
                + "\"jsonrpc\":\"2.0\","
                + "\"id\":" + rpcId + ","
                + "\"method\":\"harness.player_action\","
                + "\"params\":{"
                + "\"entity_id\":\"" + Escape(entityId) + "\","
                + "\"move_id\":\"" + Escape(moveId) + "\","
                + "\"client_timestamp\":\"" + timestamp + "\""
                + "}}";
        }

        public static string BuildInboxResolveRequest(int rpcId, string decisionId, string optionId, bool? approved, string note)
        {
            string optField = optionId != null ? ("\"option_id\":\"" + Escape(optionId) + "\"") : "\"option_id\":null";
            string appField = approved.HasValue ? (",\"approved\":" + (approved.Value ? "true" : "false")) : "";
            string noteField = !string.IsNullOrEmpty(note) ? (",\"note\":\"" + Escape(note) + "\"") : "";
            return "{"
                + "\"jsonrpc\":\"2.0\","
                + "\"id\":" + rpcId + ","
                + "\"method\":\"harness.inbox_resolve\","
                + "\"params\":{"
                + "\"decision_id\":\"" + Escape(decisionId) + "\","
                + optField + appField + noteField
                + "}}";
        }

        private static string Escape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "");
        }
    }
}
