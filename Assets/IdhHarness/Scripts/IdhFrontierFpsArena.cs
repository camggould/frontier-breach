using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdhHarness
{
    public enum DecisionTier
    {
        Routine = 1,
        Elevated = 2,
        Critical = 3
    }

    public enum PerkKind
    {
        RapidPlasma,
        ShockwaveRounds,
        TurboJetpack,
        SpeedBoosters,
        ShieldMatrix,
        ApexDamageRelic,
        MedGel,
        AmmoSupply,
        WeaponOverclock,
        CompanionDrone
    }

    public class IdhMoveTarget : MonoBehaviour
    {
        public string EntityId;
        public string MoveId;
        public string Label;
        public string TradeoffSummary;
        public float Cost;
        public float RiskDelta;
        public bool Reversible = true;
        public string Archetype;
        public float UpsideVariance;
        public DecisionTier Tier = DecisionTier.Routine;
        public bool Pending;
    }

    public class IdhPerkPedestal : MonoBehaviour
    {
        public PerkKind Perk;
        public string Title;
        public string Description;
        public int Cost;
        public bool Repeatable;
        public bool Claimed;
        public GameObject HoloVisual;
        public int WingIndex = -1;
    }

    public class IdhWingGate : MonoBehaviour
    {
        public int WingIndex;
        public string WingName;
        public int UnlockCost;
        public bool Unlocked;
        public GameObject BarrierVisual;
        public Transform LeftLeaf;
        public Transform RightLeaf;
        public Vector3 LeftClosedLocal;
        public Vector3 RightClosedLocal;
        public float SlideDistance = 9.5f;
        public float OpenProgress;
        public Renderer[] LockBars;
    }

    /// <summary>
    /// FRONTIER BREACH v8 — Full Demo Polish Edition.
    ///
    /// Upgrades in v8:
    /// 1. FULL SOUND & MUSIC LANDSCAPE: Wave Start/Clear fanfares, Boss horn, canyon wind bed,
    ///    paced footsteps, jetpack thruster loop + exhaust plumes, resonant Dash whoosh,
    ///    3D enemy gunfire & mech/boss vocal cues, layered grenade & impact bomb explosions!
    /// 2. [G] PLASMA FRAG GRENADES + GROUND-IMPACT BOSS CARPET BOMBS:
    ///    - [G] launches an arced glowing plasma grenade (bounces once, detonates on contact or 1.3s fuse)
    ///      with multi-layer ParticleSystem fireball, sparks, smoke, shockwave ring & PointLight flash!
    ///    - Boss carpet bombs & Ground Boss mortar shells fall with gravity and detonate ON GROUND IMPACT
    ///      with real AoE blast damage & full fireball VFX!
    /// 3. 3 GROUND ENEMY VARIETIES + GOLIATH GROUND BOSS:
    ///    - Recon Spider-Stalker (fast 4-legged hunter), Assault Strider, Heavy Shield Juggernaut,
    ///      plus the towering quad-legged Goliath Ground Siege Boss (alternating with Aerial Dreadnought)!
    /// 4. WAVE-SCALED PLAYER & ENEMY HEALTH + PHYSICAL WEAPON UPGRADE ATTACHMENTS (NO PINK GUN!)
    /// 5. HIGH-SNR GRADIENT & ICONOGRAPHY HUD v2 + ANIMATED CRACKLING GRAPPLE TETHER + ANCHOR CLAW!
    /// </summary>
    public class IdhFrontierFpsArena : MonoBehaviour
    {
        private const int SectorCount = 10;
        private const float SectorRingRadius = 64f;
        private const float SafeHouseRadius = 10.5f;
        private const int MaxSimultaneousEncounters = 4;
        private const float PostDecisionDomeGraceSeconds = 3.0f;
        private const float WaveIntermissionDuration = 10.0f;
        private const float GrenadeCooldownSeconds = 5.0f;
        private const int MaxCompanionDrones = 2;
        private const string PrefsBestWaveKey = "IDH_FRONTIER_BEST_WAVE_V9";
        private const string PrefsHighScoreKey = "IDH_FRONTIER_HIGH_SCORE_V9";

        private class ActiveEncounter
        {
            public GameSpawnEntityParams Data;
            public DecisionTier Tier;
            public int SectorIndex;
            public GameObject Root;
            public GameObject CoreVisual;
            public GameObject SkyBeam;
            public List<IdhMoveTarget> Targets = new List<IdhMoveTarget>();
            public bool Pending;
            public IdhMoveTarget ChosenTarget;
        }

        private class LaserTracer
        {
            public LineRenderer Line;
            public float ExpireAt;
        }

        private class EnemyProjectile
        {
            public GameObject Go;
            public Vector3 Velocity;
            public float ExpireAt;
            public int Damage;
            public bool IsImpactBomb;
            public float BlastRadius;
            public float NextTrailSparkAt;
        }

        private class PlayerGrenade
        {
            public GameObject Go;
            public Vector3 Velocity;
            public float DetonateAt;
            public float BlastRadius;
            public int Damage;
            public int Bounces;
        }

        private class AmmoDropPickup
        {
            public GameObject Go;
            public Vector3 Position;
            public int Amount;
            public float ExpireAt;
        }

        private class SyphonOrbPickup
        {
            public GameObject Go;
            public Vector3 Position;
            public float ExpireAt;
        }

        private class ScrapPartPickup
        {
            public GameObject Go;
            public Vector3 Position;
            public int Amount;
            public float ExpireAt;
        }

        private class TurretHardpoint
        {
            public string Name;
            public Vector3 Position;
            public int Level; // 0 = empty pad, 1..3 = built turret
            public int Hp;
            public int MaxHp;
            public bool IsWrecked;
            public GameObject BaseVisual;
            public GameObject TurretVisual;
            public Transform TurretHead;
            public float NextFireAt;
        }

        private class CompanionDroneUnit
        {
            public GameObject Go;
            public float OrbitPhase;
            public float NextFireAt;
        }

        private class FloatingDamagePopup
        {
            public Vector3 WorldPos;
            public string Text;
            public Color Color;
            public float BornAt;
            public float Duration;
            public bool IsCrit;
        }

        private class ArchDebrisGate
        {
            public int ArchIndex; // 0=North, 1=West, 2=South, 3=East
            public string Name;
            public string LeadsTo;
            public Vector3 Center;
            public int Cost;
            public bool Unlocked;
            public float OpenProgress;
            public Color Accent;
            public Collider Blocker;
            public IdhHighFidelityMeshes.FloatingBoulderNode[] Nodes;
        }

        private class SafeHouseZone
        {
            public string Name;
            public Vector3 Center;
            public float Radius;
            public int RequiredWingIndex = -1;
            public int SectorIndex = -1;
            public bool IntermissionOnly;
            public float CountdownEndsAt = -1f;
            public GameObject DomeVisual;
            public Renderer DomeRenderer;
        }

        private IdhGameClient _client;
        private IdhAudioAndVfx _fx;
        private IdhGameHud _hud;
        private Transform _playerRoot;
        private CharacterController _cc;
        private Camera _fpsCamera;
        private IdhSciFiRifleRig _rifle;
        private Vector3 _gunHipPos;
        private Vector3 _gunAdsPos;
        private float _adsBlend;
        private float _baseFov = 62f;

        private Material _metalPadMat;
        private Material _darkMetalMat;
        private Material _hubVaultMat;
        private Material _caveRockMat;
        private Material _canyonRockMat;
        private Material _sanctuaryDomeMat;
        private Material _sanctuaryWarnMat;
        private Material _lockedGateMat;

        private float _muzzleFlashUntil;
        private float _hitmarkerUntil;
        private float _damageFlashUntil;
        private float _cameraShake;
        private float _nextFireTime;
        private float _walkBobTimer;
        private float _nextFootstepAt;
        private float _nextJetpackPuffAt;

        private float _yaw;
        private float _pitch;
        private Vector3 _velocity;
        private bool _wasGrounded = true;
        private bool _isGrappling;
        private Vector3 _grapplePoint;
        private float _grappleWhiffUntil;
        private Vector3 _grappleWhiffDir;
        private LineRenderer _grappleLine;
        private GameObject _grappleAnchorVisual;
        private float _nextGrappleTime;
        private float _nextDashTime;
        private float _dashActiveUntil;
        private float _dashInvulnUntil;
        private Vector3 _dashDirection;
        private float _nextGrenadeTime;

        // Magazine & Finite Reserve Ammo Management + Exponential MK Weapon Scaling
        private int _ammoInMag = 16;
        private int _reserveAmmo = 112;
        private int _weaponMkLevel = 1;
        private bool _isReloading;
        private float _reloadStartedAt;
        private float _reloadFinishesAt;
        private int _reloadAudioStage;

        // Arcade Horde-Survival Run State (Death = Run Over -> Restart Wave 1!)
        private float _shieldHp = 100f;
        private float _hullHp = 100f;
        private bool _isDead;
        private float _lastDamageTime = -10f;
        private float _jetpackFuel = 100f;
        private float _overdriveUntil;

        private int _carriedShards = 0;
        private int _scrapParts;
        private int _score;
        private int _highScore;
        private int _bestWave = 1;
        private int _runKills;
        private int _runCrits;
        private int _runTurretsBuilt;
        private int _comboMultiplier = 1;
        private float _comboExpiresAt;
        private int _waveNumber = 1;
        private bool _inWaveIntermission;
        private float _intermissionEndsAt;
        private bool _openingSequenceActive;
        private float _openingSequenceEndsAt;
        private float _nextWaveSpawnTime;
        private readonly Queue<EnemyKind> _waveSpawnQueue = new Queue<EnemyKind>();
        private readonly Queue<float> _enemyFireTokens = new Queue<float>();
        private string _deathSummary = "";

        private bool _upgRapidPlasma;
        private bool _upgShockwaveRounds;
        private bool _upgTurboJetpack;
        private bool _upgSpeedBoosters;
        private bool _upgShieldMatrix;
        private bool _upgApexDamage;
        private readonly bool[] _wingUnlocked = new bool[] { true, true, false, false };
        private static readonly string[] WingShortNames = { "ARM", "CAV", "CIT", "SNC" };
        private static readonly string[] WingFullNames = { "ARMORY BUNKER", "CRYSTAL CAVERN", "AEON CITADEL", "SUNKEN SANCTUM" };

        private readonly Vector3[] _sectorPositions = new Vector3[SectorCount];
        private readonly Color[] _sectorColors = new Color[SectorCount];
        private readonly List<SafeHouseZone> _safeHouses = new List<SafeHouseZone>();
        private readonly List<IdhPerkPedestal> _pedestals = new List<IdhPerkPedestal>();
        private readonly List<IdhWingGate> _wingGates = new List<IdhWingGate>();
        private readonly List<ArchDebrisGate> _archGates = new List<ArchDebrisGate>();
        private readonly bool[] _archUnlocked = new bool[4];
        private readonly Dictionary<string, ActiveEncounter> _activeEncounters = new Dictionary<string, ActiveEncounter>();
        private readonly List<GameSpawnEntityParams> _radarQueue = new List<GameSpawnEntityParams>();
        private readonly List<IdhEnemyUnit> _enemies = new List<IdhEnemyUnit>();
        private readonly List<LaserTracer> _tracers = new List<LaserTracer>();
        private readonly List<EnemyProjectile> _enemyProjectiles = new List<EnemyProjectile>();
        private readonly List<PlayerGrenade> _playerGrenades = new List<PlayerGrenade>();
        private readonly List<AmmoDropPickup> _ammoDrops = new List<AmmoDropPickup>();
        private readonly List<SyphonOrbPickup> _syphonOrbs = new List<SyphonOrbPickup>();
        private readonly List<ScrapPartPickup> _scrapPartDrops = new List<ScrapPartPickup>();
        private readonly List<TurretHardpoint> _turretHardpoints = new List<TurretHardpoint>();
        private readonly List<CompanionDroneUnit> _companionDrones = new List<CompanionDroneUnit>();
        private readonly List<FloatingDamagePopup> _damagePopups = new List<FloatingDamagePopup>();
        private readonly List<InboxItemParams> _inboxItems = new List<InboxItemParams>();
        private bool _inboxOpen;
        private int _selectedInboxIdx;
        private int _bossAlternator;

        private readonly List<IdhGameHud.CompassBlip> _compassBuf = new List<IdhGameHud.CompassBlip>();
        private readonly List<IdhGameHud.WorldTag> _worldTagBuf = new List<IdhGameHud.WorldTag>();
        private readonly List<IdhGameHud.EnemyHealthBar> _enemyBarBuf = new List<IdhGameHud.EnemyHealthBar>();
        private readonly List<IdhGameHud.DamageNumber> _damageNumBuf = new List<IdhGameHud.DamageNumber>();

        private IdhMoveTarget _aimedTarget;
        private IdhEnemyUnit _aimedEnemy;
        private IdhPerkPedestal _nearbyPedestal;
        private IdhWingGate _nearbyGate;
        private ArchDebrisGate _nearbyArchGate;
        private TurretHardpoint _nearbyHardpoint;
        private SafeHouseZone _currentSafeHouse;
        private string _hudFeed = "RMB ADS · [G] Grenade · [F] Grapple · [Q] Dash I-Frames · [E] Turrets & Perks · [I] Inbox";
        private float _hudFeedUntil;
        private Texture2D _solidWhiteTex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (FindObjectOfType<IdhFrontierFpsArena>() != null) return;
            var root = new GameObject("IdhFrontierFpsArena");
            root.AddComponent<IdhGameClient>();
            root.AddComponent<IdhAudioAndVfx>();
            root.AddComponent<IdhFrontierFpsArena>();
            DontDestroyOnLoad(root);
        }

        private void Awake()
        {
            _client = GetComponent<IdhGameClient>();
            if (_client == null) _client = gameObject.AddComponent<IdhGameClient>();
            _fx = GetComponent<IdhAudioAndVfx>();
            if (_fx == null) _fx = gameObject.AddComponent<IdhAudioAndVfx>();

            _bestWave = PlayerPrefs.GetInt(PrefsBestWaveKey, 1);
            _highScore = PlayerPrefs.GetInt(PrefsHighScoreKey, 0);
            _carriedShards = 0;

            _solidWhiteTex = new Texture2D(1, 1);
            _solidWhiteTex.SetPixel(0, 0, Color.white);
            _solidWhiteTex.Apply();
            _hud = new IdhGameHud(_solidWhiteTex);

            _metalPadMat = IdhProceduralPbr.CreateSciFiMetalPbrMaterial(new Color(0.56f, 0.62f, 0.70f), 0.72f, 0.62f);
            _darkMetalMat = IdhProceduralPbr.CreateSciFiMetalPbrMaterial(new Color(0.22f, 0.25f, 0.31f), 0.78f, 0.56f);
            _hubVaultMat = IdhProceduralPbr.CreateSciFiMetalPbrMaterial(new Color(0.86f, 0.70f, 0.30f), 0.82f, 0.72f);
            _caveRockMat = IdhProceduralPbr.CreateCaveCliffPbrMaterial(new Color(0.68f, 0.55f, 0.45f));
            _canyonRockMat = IdhProceduralPbr.CreateCanyonPbrMaterial();
            _sanctuaryDomeMat = IdhProceduralPbr.CreateTranslucentEnergyMaterial(new Color(0.16f, 0.88f, 1.0f), 0.12f);
            _sanctuaryWarnMat = IdhProceduralPbr.CreateTranslucentEnergyMaterial(new Color(1.0f, 0.68f, 0.14f), 0.16f);
            _lockedGateMat = IdhProceduralPbr.CreateTranslucentEnergyMaterial(new Color(1.0f, 0.20f, 0.28f), 0.36f);

            BuildMultiZoneFrontierWorld();
            BuildFirstPersonRig();
            IdhProceduralPbr.ApplyHighFidelitySkybox(_fpsCamera);
            IdhCinematicLighting.ApplyAaaLightingAndPostFx(_fpsCamera);
            _fx.AttachCanyonDustAtmosphere(_playerRoot);
            InitGrappleLineAndAnchor();
            BeginOpeningArrivalSequence();
            LockCursor(true);
        }

        private void BeginOpeningArrivalSequence()
        {
            _waveNumber = 1;
            _waveSpawnQueue.Clear();
            _inWaveIntermission = false;
            _openingSequenceActive = true;
            _openingSequenceEndsAt = Time.time + 12.5f;

            // Stand right on the Center Hub Pad gazing up at the colossal 4K ringed gas giant!
            float hubY = IdhProceduralPbr.SampleTerrainHeight(0f, 0f, _sectorPositions);
            if (_cc != null) _cc.enabled = false;
            if (_playerRoot != null) _playerRoot.position = new Vector3(0f, hubY + 1.15f, 0f);
            if (_cc != null) _cc.enabled = true;

            _yaw = 17.2f;    // Dead-center on SkyMegaPlanetVista (260, 205, 840)
            _pitch = -14.5f; // Tilted smoothly upward at the ringed planet rising over the canyon!
            if (_playerRoot != null) _playerRoot.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (_fpsCamera != null) _fpsCamera.transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);

            _fx.PlayOpeningArrivalMusic();
            PushFeed("FRONTIER BREACH · Survey the horizon — First contact in 12s ([N] Ready Early)");
        }

        private void OnEnable()
        {
            _client.OnEntitySpawned += HandleSpawnEntity;
            _client.OnEntityResolved += HandleResolveEntity;
            _client.OnInboxItemArrived += HandleInboxItemArrived;
            _client.OnInboxItemResolved += HandleInboxItemResolved;
            _client.OnSystemAlert += alert => PushFeed("⚠ " + alert.message);
            _client.OnStatusChanged += status => PushFeed(status);
        }

        private void OnDisable()
        {
            Time.timeScale = 1f;
            if (_client == null) return;
            _client.OnEntitySpawned -= HandleSpawnEntity;
            _client.OnEntityResolved -= HandleResolveEntity;
            _client.OnInboxItemArrived -= HandleInboxItemArrived;
            _client.OnInboxItemResolved -= HandleInboxItemResolved;
        }

        private void HandleInboxItemArrived(InboxItemParams item)
        {
            if (item == null || string.IsNullOrEmpty(item.decision_id)) return;
            int existing = _inboxItems.FindIndex(x => x.decision_id == item.decision_id);
            if (existing >= 0) _inboxItems[existing] = item;
            else _inboxItems.Add(item);
            _fx.PlayPowerup();
            PushFeed("NEW INBOX DECISION — Press [I] to pause & focus (" + _inboxItems.Count + " pending)");
        }

        private void HandleInboxItemResolved(InboxResolvedParams res)
        {
            if (res == null || string.IsNullOrEmpty(res.decision_id)) return;
            _inboxItems.RemoveAll(x => x.decision_id == res.decision_id);
            if (_selectedInboxIdx >= _inboxItems.Count)
                _selectedInboxIdx = Mathf.Max(0, _inboxItems.Count - 1);
            if (_inboxItems.Count == 0 && _inboxOpen)
                SetInboxOpen(false);
        }

        private void SetInboxOpen(bool open)
        {
            _inboxOpen = open;
            Time.timeScale = open ? 0f : 1f;
            if (open) _fx.SetJetpackThrusting(false, 1f);
            LockCursor(!open);
        }

        private void ResolveInboxFromModal(string decisionId, string optionId, bool? approved)
        {
            _client.SendInboxResolve(decisionId, optionId, approved, null);
            _inboxItems.RemoveAll(x => x.decision_id == decisionId);
            if (_selectedInboxIdx >= _inboxItems.Count)
                _selectedInboxIdx = Mathf.Max(0, _inboxItems.Count - 1);
            if (_inboxItems.Count == 0) SetInboxOpen(false);
            _fx.PlayPowerup();
            PushFeed("Inbox decision submitted!");
        }

        private void Update()
        {
            if (_isDead)
            {
                _fx.SetJetpackThrusting(false, Time.deltaTime);
                if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Space))
                    RedeployAfterDeath();
                UpdateEncountersAndTracers();
                return;
            }

            // [I] toggles the Pause-and-Focus Direct Decision Inbox!
            if (Input.GetKeyDown(KeyCode.I))
            {
                SetInboxOpen(!_inboxOpen);
                return;
            }
            if (_inboxOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) SetInboxOpen(false);
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                LockCursor(false);
            }
            else if (Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0))
            {
                LockCursor(true);
                return;
            }

            UpdateDynamicSafeHousesAndInteractables();
            UpdateFiniteWaveDirector();
            UpdateReloadState();
            UpdateAbilitiesInput();
            UpdateFirstPersonMovementAndAds();
            UpdateAimAndFire();
            UpdatePlayerGrenades();
            UpdateAmmoDrops();
            UpdateSyphonOrbs();
            UpdateScrapPartDrops();
            UpdateTurretsAndCompanions();
            UpdateDamagePopups();
            UpdateEnemiesAndProjectiles();
            UpdateEncountersAndTracers();
            UpdateComboAndRegen();
            _fx.UpdateInteractiveGroundFog(_playerRoot.position, _velocity, Time.deltaTime);

            if (Input.GetKeyDown(KeyCode.Tab))
                BlinkWarpToHighestPrioritySector();

            // [P] or [F12] captures a crisp in-game screenshot directly to `docs/screenshot.png`!
            if (Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.F12))
            {
                string docsDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "docs"));
                System.IO.Directory.CreateDirectory(docsDir);
                string outPath = System.IO.Path.Combine(docsDir, "screenshot.png");
                ScreenCapture.CaptureScreenshot(outPath, 1);
                Debug.Log("[IDH] Screenshot saved to: " + outPath);
                PushFeed("📸 Screenshot saved to docs/screenshot.png!");
            }

            if (_rifle != null)
            {
                bool flashing = Time.time < _muzzleFlashUntil;
                if (_rifle.MuzzleLight != null) _rifle.MuzzleLight.enabled = flashing;
                if (_rifle.MuzzleBurstMesh != null) _rifle.MuzzleBurstMesh.SetActive(flashing);
                _rifle.UpdateAmmoLeds(_ammoInMag, MaxMagSize());
                _rifle.SetUpgradeAttachments(_upgRapidPlasma, _upgShockwaveRounds, _upgApexDamage);
            }
        }

        private bool IsOverdriveActive() => Time.time < _overdriveUntil;
        private int MaxMagSize() => _upgRapidPlasma ? 28 : 16;
        private int MaxReserveAmmo() => _upgRapidPlasma ? 224 : 144;
        private float MaxHull() => 100f + (_waveNumber - 1) * 15f;
        private float MaxShield() => (100f + (_waveNumber - 1) * 15f) * (_upgShieldMatrix ? 1.50f : 1.0f);
        private float GrappleCooldownDuration() => _upgTurboJetpack ? 2.3f : 3.5f;
        private float DashCooldownDuration() => _upgSpeedBoosters ? 1.25f : 2.1f;
        private bool IsPlayerInSafeHouse() => _currentSafeHouse != null;

        private void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void PushFeed(string msg)
        {
            _hudFeed = msg;
            _hudFeedUntil = Time.time + 5.0f;
        }

        // ==================== DYNAMIC SAFE HOUSES (NO CRUTCH DOMES!) & TURRET HARDPOINTS ====================

        private bool IsSafeHouseActive(SafeHouseZone sh)
        {
            if (sh.RequiredWingIndex >= 0 && !_wingUnlocked[sh.RequiredWingIndex]) return false;
            // Central Hub & Wing Vault domes ONLY power on during Wave Intermission — never a combat crutch!
            if (sh.IntermissionOnly) return _inWaveIntermission;
            // Outer Sector domes ONLY power on when an active live Decision is on that sector (+ 3s grace)!
            if (sh.SectorIndex >= 0 && IsSectorOccupied(sh.SectorIndex)) return true;
            if (sh.CountdownEndsAt > Time.time) return true;
            return false;
        }

        private void TriggerPostDecisionCountdown(int sectorIndex)
        {
            foreach (var sh in _safeHouses)
            {
                if (sh.SectorIndex == sectorIndex)
                {
                    sh.CountdownEndsAt = Time.time + PostDecisionDomeGraceSeconds;
                    break;
                }
            }
        }

        private void UpdateDynamicSafeHousesAndInteractables()
        {
            float t = Time.time;
            Vector3 p = _playerRoot.position;
            _currentSafeHouse = null;

            foreach (var sh in _safeHouses)
            {
                bool active = IsSafeHouseActive(sh);
                bool collapsing = sh.CountdownEndsAt > t && (sh.SectorIndex < 0 || !IsSectorOccupied(sh.SectorIndex));

                if (sh.DomeVisual != null)
                {
                    if (sh.DomeVisual.activeSelf != active) sh.DomeVisual.SetActive(active);
                    if (active && sh.DomeRenderer != null)
                    {
                        if (collapsing)
                            sh.DomeRenderer.sharedMaterial = Mathf.Sin(t * 24f) > 0f ? _sanctuaryWarnMat : _sanctuaryDomeMat;
                        else if (sh.DomeRenderer.sharedMaterial != _sanctuaryDomeMat)
                            sh.DomeRenderer.sharedMaterial = _sanctuaryDomeMat;
                    }
                }

                if (!active) continue;
                float dx = p.x - sh.Center.x;
                float dz = p.z - sh.Center.z;
                if (dx * dx + dz * dz <= sh.Radius * sh.Radius && Mathf.Abs(p.y - sh.Center.y) < 10f)
                    _currentSafeHouse = sh;
            }

            _nearbyHardpoint = null;
            float bestHpDist = 5.4f;
            foreach (var hp in _turretHardpoints)
            {
                bool canInteract = hp.Level < 3 || hp.IsWrecked || (hp.Level > 0 && hp.Hp < hp.MaxHp);
                if (!canInteract) continue;
                float d = Vector3.Distance(p, hp.Position);
                if (d < bestHpDist) { bestHpDist = d; _nearbyHardpoint = hp; }
            }

            _nearbyPedestal = null;
            float bestPedDist = 4.8f;
            foreach (var ped in _pedestals)
            {
                if (ped.HoloVisual != null && !ped.Claimed)
                {
                    ped.HoloVisual.transform.Rotate(Vector3.up, 72f * Time.deltaTime, Space.World);
                    ped.HoloVisual.transform.localPosition = new Vector3(0f, 2.05f + Mathf.Sin(t * 2.6f) * 0.10f, 0f);
                }
                if (ped.Claimed && !ped.Repeatable) continue;
                if (ped.WingIndex >= 0 && !_wingUnlocked[ped.WingIndex]) continue;
                float d = Vector3.Distance(p, ped.transform.position);
                if (d < bestPedDist) { bestPedDist = d; _nearbyPedestal = ped; }
            }

            _nearbyGate = null;
            float bestGateDist = 11.0f;
            foreach (var gate in _wingGates)
            {
                // Smoothly slide unlocked Armored Blast Doors open (or shut on Wave-1 run reset!)
                float targetOpen = gate.Unlocked ? 1f : 0f;
                if (gate.LeftLeaf != null && gate.RightLeaf != null && !Mathf.Approximately(gate.OpenProgress, targetOpen))
                {
                    gate.OpenProgress = Mathf.MoveTowards(gate.OpenProgress, targetOpen, 1.6f * Time.deltaTime);
                    float ease = gate.OpenProgress * gate.OpenProgress * (3f - 2f * gate.OpenProgress);
                    gate.LeftLeaf.localPosition = gate.LeftClosedLocal + Vector3.left * (gate.SlideDistance * ease);
                    gate.RightLeaf.localPosition = gate.RightClosedLocal + Vector3.right * (gate.SlideDistance * ease);
                }
                if (gate.Unlocked) continue;
                float d = Vector3.Distance(p, gate.transform.position);
                if (d < bestGateDist) { bestGateDist = d; _nearbyGate = gate; }
            }

            // Animate & detect the 4 Hub Rubble Gates (Rock Fracture Burst -> Floating Zero-G Boulder Archway!)
            _nearbyArchGate = null;
            float bestArchDist = 11.5f;
            for (int a = 0; a < _archGates.Count; a++)
            {
                var ag = _archGates[a];
                if (ag.Nodes != null)
                {
                    float target = ag.Unlocked ? 1f : 0f;
                    if (!Mathf.Approximately(ag.OpenProgress, target))
                        ag.OpenProgress = Mathf.MoveTowards(ag.OpenProgress, target, 0.58f * Time.deltaTime);
                    float pProg = ag.OpenProgress;
                    float ease = pProg * pProg * (3f - 2f * pProg);
                    // Initial outward kinetic rock fracture burst (peaks at pProg=0.28) before locking into floating arch!
                    float crackBurst = Mathf.Sin(Mathf.Clamp01(pProg / 0.55f) * Mathf.PI) * 1.9f;
                    for (int n = 0; n < ag.Nodes.Length; n++)
                    {
                        var node = ag.Nodes[n];
                        if (node.Transform == null) continue;
                        Vector3 pos = Vector3.Lerp(node.CollapsedLocalPos, node.FloatingLocalPos, ease);
                        Quaternion rot = Quaternion.Slerp(node.CollapsedLocalRot, node.FloatingLocalRot, ease);
                        if (crackBurst > 0.01f)
                        {
                            float sideSign = (node.CollapsedLocalPos.x >= 0f) ? 1f : -1f;
                            if (Mathf.Abs(node.CollapsedLocalPos.x) < 0.35f) sideSign = (n % 2 == 0) ? 1f : -1f;
                            pos += new Vector3(sideSign * crackBurst, crackBurst * 0.45f, ((n % 2 == 0) ? 1f : -1f) * crackBurst * 0.5f);
                        }
                        // Gentle zero-G telekinetic hover bob & slow drift once locked in the floating arch!
                        if (ease > 0.05f)
                        {
                            float bob = Mathf.Sin(t * 1.45f + node.BobPhase) * 0.42f * ease;
                            pos.y += bob;
                            rot *= Quaternion.Euler(Mathf.Sin(t * 0.7f + node.BobPhase) * 6f * ease, (t * 8f * ease) % 360f, 0f);
                        }
                        node.Transform.localPosition = pos;
                        node.Transform.localRotation = rot;
                    }
                }
                if (!ag.Unlocked)
                {
                    float d = Vector3.Distance(p, ag.Center);
                    if (d < bestArchDist) { bestArchDist = d; _nearbyArchGate = ag; }
                }
            }

            if (Input.GetKeyDown(KeyCode.E) && _aimedTarget == null)
            {
                if (_nearbyArchGate != null) TryClearArchDebrisGate(_nearbyArchGate);
                else if (_nearbyGate != null) TryUnlockWingGate(_nearbyGate);
                else if (_nearbyHardpoint != null) TryBuildOrUpgradeTurret(_nearbyHardpoint);
                else if (_nearbyPedestal != null) TryClaimPerkPedestal(_nearbyPedestal);
            }
        }

        private void TryClearArchDebrisGate(ArchDebrisGate ag)
        {
            if (!SpendShards(ag.Cost)) { PushFeed("Need " + ag.Cost + " Shards to clear " + ag.Name); return; }
            ag.Unlocked = true;
            _archUnlocked[ag.ArchIndex] = true;
            if (ag.Blocker != null) ag.Blocker.enabled = false;
            // Kinetic boulder blast & rock avalanche SFX — NO music trigger on Hub arches so music stays clean!
            _fx.PlayRockTumbleAt(ag.Center);
            _fx.SpawnShatterBurst(ag.Center + Vector3.up * 1.8f, new Color(0.76f, 0.62f, 0.48f), 22);
            _fx.SpawnShockwave(ag.Center + Vector3.up * 1.2f, ag.Accent, 16f);
            _fx.ImpulseGroundFogBlast(ag.Center, 24f, 16f);
            _cameraShake = Mathf.Max(_cameraShake, 0.34f);
            PushFeed("★ " + ag.Name + " BLASTED CLEAR — Path to " + ag.LeadsTo + " Open!");
        }

        private bool SpendShards(int cost)
        {
            if (_carriedShards < cost) return false;
            _carriedShards -= cost;
            return true;
        }

        private int TurretActionCost(int currentLevel)
        {
            // Tight escalating deploy cost — forces real build choices before Wave 5 Boss!
            if (currentLevel == 0) return 650 + ActiveTurretCount() * 450;
            if (currentLevel == 1) return 850;
            return 1400;
        }

        private static int TurretMaxHpForLevel(int lvl) => lvl == 1 ? 140 : (lvl == 2 ? 230 : 340);

        private void RebuildTurretVisual(TurretHardpoint hp)
        {
            if (hp.TurretVisual != null) Destroy(hp.TurretVisual);
            if (hp.IsWrecked)
            {
                hp.TurretVisual = IdhHighFidelityMeshes.CreateTurretWreckVisual(_darkMetalMat);
                hp.TurretVisual.transform.position = hp.Position;
                hp.TurretHead = null;
                return;
            }
            Color glowCol = hp.Level == 1 ? new Color(0.16f, 0.90f, 1.0f)
                : (hp.Level == 2 ? new Color(0.22f, 0.96f, 0.58f) : new Color(1.0f, 0.78f, 0.22f));
            hp.TurretVisual = IdhHighFidelityMeshes.CreateSentryTurretVisual(_metalPadMat, _darkMetalMat, glowCol, out Transform head);
            hp.TurretVisual.transform.position = hp.Position;
            hp.TurretVisual.transform.localScale = Vector3.one * (1.0f + (hp.Level - 1) * 0.14f);
            hp.TurretHead = head;
        }

        private void TryBuildOrUpgradeTurret(TurretHardpoint hp)
        {
            // 1. Rebuild a DESTROYED turret wreck using Scrap Parts (4 Parts, zero Shards!)
            if (hp.IsWrecked)
            {
                const int rebuildParts = 4;
                if (_scrapParts < rebuildParts) { PushFeed("Need " + rebuildParts + " Scrap Parts to rebuild " + hp.Name + " (Have " + _scrapParts + ")"); return; }
                _scrapParts -= rebuildParts;
                hp.IsWrecked = false;
                hp.MaxHp = TurretMaxHpForLevel(hp.Level);
                hp.Hp = hp.MaxHp;
                RebuildTurretVisual(hp);
                _fx.PlayTurretRepair();
                _fx.SpawnShockwave(hp.Position, new Color(0.22f, 0.96f, 0.58f), 11f);
                PushFeed("⚙ REBUILT " + hp.Name + " SENTRY MK " + hp.Level + " (-" + rebuildParts + " Parts)");
                return;
            }

            // 2. Repair a DAMAGED active turret using Scrap Parts (2 Parts -> 100% HP!)
            if (hp.Level > 0 && hp.Hp < hp.MaxHp)
            {
                const int repairParts = 2;
                if (_scrapParts < repairParts) { PushFeed("Need " + repairParts + " Scrap Parts to repair " + hp.Name + " (Have " + _scrapParts + ")"); return; }
                _scrapParts -= repairParts;
                hp.Hp = hp.MaxHp;
                _fx.PlayTurretRepair();
                _fx.SpawnShatterBurst(hp.Position + Vector3.up * 1.6f, new Color(0.22f, 0.96f, 0.58f), 10);
                PushFeed("⚙ REPAIRED " + hp.Name + " SENTRY TO 100% (-" + repairParts + " Parts)");
                return;
            }

            // 3. Deploy new turret or Upgrade healthy turret with escalating Shards!
            if (hp.Level >= 3) { PushFeed(hp.Name + " already at MAX MK 3"); return; }
            int cost = TurretActionCost(hp.Level);
            if (!SpendShards(cost)) { PushFeed("Need " + cost + " Shards for " + hp.Name); return; }

            hp.Level++;
            hp.IsWrecked = false;
            hp.MaxHp = TurretMaxHpForLevel(hp.Level);
            hp.Hp = hp.MaxHp;
            RebuildTurretVisual(hp);
            if (hp.Level == 1) _runTurretsBuilt++;

            _fx.PlayPowerup();
            _fx.SpawnShockwave(hp.Position, new Color(0.16f, 0.92f, 1.0f), 12f);
            PushFeed("★ " + hp.Name + " SENTRY ONLINE (MK " + hp.Level + " · " + hp.MaxHp + " Armor)");
        }

        private void DamageTurret(TurretHardpoint hp, int dmg, Vector3 hitPos)
        {
            if (hp == null || hp.Level <= 0 || hp.IsWrecked) return;
            hp.Hp = Mathf.Max(0, hp.Hp - dmg);
            _fx.SpawnShatterBurst(hitPos, new Color(1.0f, 0.62f, 0.16f), 6);
            if (hp.Hp <= 0)
            {
                hp.IsWrecked = true;
                RebuildTurretVisual(hp);
                _fx.SpawnRealExplosion(hp.Position + Vector3.up * 1.5f, new Color(1.0f, 0.36f, 0.12f), 9f, true);
                PushFeed("⚠ " + hp.Name + " SENTRY DESTROYED! Scavenge 4 Scrap Parts to rebuild");
            }
        }

        private void TryUnlockWingGate(IdhWingGate gate)
        {
            if (!SpendShards(gate.UnlockCost)) { PushFeed("Need " + gate.UnlockCost + " Shards to open " + gate.WingName); return; }
            gate.Unlocked = true;
            _wingUnlocked[gate.WingIndex] = true;
            if (gate.LockBars != null)
            {
                Material openMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(new Color(0.20f, 0.96f, 0.58f));
                foreach (var r in gate.LockBars) if (r != null) r.sharedMaterial = openMat;
            }
            _fx.PlayDoorSlideOpenAt(gate.transform.position);
            _fx.PlayRoomRevealMusic(gate.WingIndex);
            _fx.SpawnShockwave(gate.transform.position, new Color(0.2f, 1f, 0.65f), 16f);
            PushFeed("★ BLAST DOOR OPENING — " + gate.WingName);
        }

        // Exponential Pack-a-Punch Overclock Scaling tuned to Wave 5 Boss economy (~2,100 Shards earned Waves 1-4):
        //  MK2 = 420, MK3 = 777, MK4 = 1,438, MK5 = 2,660
        private int WeaponOverclockCost() => Mathf.RoundToInt(420f * Mathf.Pow(1.85f, _weaponMkLevel - 1));
        private float WeaponDamageScale() => 1f + (_weaponMkLevel - 1) * 0.34f;
        private float GrenadeDamageScale() => 1f + (_weaponMkLevel - 1) * 0.28f;

        private void TryClaimPerkPedestal(IdhPerkPedestal ped)
        {
            if (ped.Perk == PerkKind.MedGel && _hullHp >= MaxHull()) { PushFeed("Hull already at 100%"); return; }
            if (ped.Perk == PerkKind.AmmoSupply && _reserveAmmo >= MaxReserveAmmo() && _ammoInMag >= MaxMagSize()) { PushFeed("Ammo already full"); return; }
            if (ped.Perk == PerkKind.CompanionDrone && _companionDrones.Count >= MaxCompanionDrones) { PushFeed("Max " + MaxCompanionDrones + " Companion Drones already active!"); return; }
            int effectiveCost = ped.Perk == PerkKind.WeaponOverclock ? WeaponOverclockCost() : ped.Cost;
            if (!SpendShards(effectiveCost)) { PushFeed("Need " + effectiveCost + " Shards for " + ped.Title); return; }

            switch (ped.Perk)
            {
                case PerkKind.RapidPlasma: _upgRapidPlasma = true; _ammoInMag = MaxMagSize(); _reserveAmmo = Mathf.Max(_reserveAmmo, MaxReserveAmmo() / 2); break;
                case PerkKind.ShockwaveRounds: _upgShockwaveRounds = true; break;
                case PerkKind.TurboJetpack: _upgTurboJetpack = true; break;
                case PerkKind.SpeedBoosters: _upgSpeedBoosters = true; break;
                case PerkKind.ShieldMatrix: _upgShieldMatrix = true; _shieldHp = MaxShield(); break;
                case PerkKind.ApexDamageRelic: _upgApexDamage = true; break;
                case PerkKind.MedGel: _hullHp = Mathf.Min(MaxHull(), _hullHp + MaxHull() * 0.65f); break;
                case PerkKind.AmmoSupply: _ammoInMag = MaxMagSize(); _reserveAmmo = MaxReserveAmmo(); break;
                case PerkKind.WeaponOverclock:
                    _weaponMkLevel++;
                    _ammoInMag = MaxMagSize();
                    PushFeed("★ RIFLE OVERCLOCKED TO MK " + _weaponMkLevel + "! (+" + Mathf.RoundToInt((_weaponMkLevel - 1) * 34f) + "% Damage)");
                    break;
                case PerkKind.CompanionDrone:
                    SpawnCompanionDrone();
                    PushFeed("★ WINGMAN COMBAT DRONE DEPLOYED (" + _companionDrones.Count + "/" + MaxCompanionDrones + ")!");
                    break;
            }

            if (!ped.Repeatable)
            {
                ped.Claimed = true;
                if (ped.HoloVisual != null) ped.HoloVisual.SetActive(false);
            }

            RefreshRifleVisuals();
            _fx.PlayPowerup();
            _fx.SpawnShatterBurst(ped.transform.position + Vector3.up * 1.6f, new Color(0.25f, 1f, 0.7f), 16);
            if (ped.Perk != PerkKind.WeaponOverclock && ped.Perk != PerkKind.CompanionDrone)
                PushFeed("EQUIPPED: " + ped.Title);
        }

        private void SpawnCompanionDrone()
        {
            Color col = _companionDrones.Count == 0 ? new Color(0.18f, 0.94f, 1.0f) : new Color(0.22f, 0.96f, 0.58f);
            var go = IdhHighFidelityMeshes.CreateCompanionDroneVisual(_metalPadMat, _darkMetalMat, col);
            go.transform.position = _playerRoot.position + Vector3.up * 2.4f;
            // Companion drones stay whisper-silent while orbiting right beside your ear (no distracting continuous hum!)
            _companionDrones.Add(new CompanionDroneUnit
            {
                Go = go,
                OrbitPhase = _companionDrones.Count * Mathf.PI,
                NextFireAt = Time.time + 0.5f
            });
        }

        private void UpdateTurretsAndCompanions()
        {
            float t = Time.time;
            float dt = Time.deltaTime;

            // 1. Update Placed Archway & Hub Auto-Sentry Turrets (balanced support DPS, disabled when wrecked!)
            foreach (var hp in _turretHardpoints)
            {
                if (hp.Level <= 0 || hp.IsWrecked || hp.TurretHead == null) continue;
                IdhEnemyUnit target = FindNearestEnemy(hp.Position, 52f);
                if (target != null)
                {
                    Vector3 aimPos = target.transform.position + (target.IsGroundUnit() ? Vector3.up * 1.6f : Vector3.zero);
                    Vector3 dir = aimPos - hp.TurretHead.position;
                    if (dir.sqrMagnitude > 0.01f)
                        hp.TurretHead.rotation = Quaternion.Slerp(hp.TurretHead.rotation, Quaternion.LookRotation(dir.normalized), 10f * dt);

                    if (t >= hp.NextFireAt)
                    {
                        float fireRate = hp.Level == 1 ? 0.78f : (hp.Level == 2 ? 0.54f : 0.36f);
                        hp.NextFireAt = t + fireRate;
                        int dmg = Mathf.RoundToInt(hp.Level * (1f + (_waveNumber - 1) * 0.10f));
                        Color beamCol = hp.Level == 3 ? new Color(1f, 0.80f, 0.24f) : new Color(0.16f, 0.92f, 1f);
                        Vector3 muzzle = hp.TurretHead.position + hp.TurretHead.forward * 1.6f;
                        SpawnLaserTracer(muzzle, aimPos, beamCol, 0.06f);
                        _fx.PlayTurretFireAt(muzzle);
                        DamageEnemy(target, dmg, aimPos, true);
                    }
                }
                else
                {
                    hp.TurretHead.Rotate(Vector3.up, 28f * dt, Space.World);
                }
            }

            // 2. Update Orbiting Companion Wingman Drones!
            for (int i = 0; i < _companionDrones.Count; i++)
            {
                var dr = _companionDrones[i];
                if (dr.Go == null) continue;
                dr.OrbitPhase += 1.35f * dt;
                Vector3 desired = _playerRoot.position
                    + new Vector3(Mathf.Cos(dr.OrbitPhase) * 3.4f, 2.25f + Mathf.Sin(t * 3f + i) * 0.35f, Mathf.Sin(dr.OrbitPhase) * 3.4f);
                dr.Go.transform.position = Vector3.Lerp(dr.Go.transform.position, desired, 6.5f * dt);

                IdhEnemyUnit target = FindNearestEnemy(dr.Go.transform.position, 44f);
                if (target != null)
                {
                    Vector3 aimPos = target.transform.position + (target.IsGroundUnit() ? Vector3.up * 1.5f : Vector3.zero);
                    Vector3 dir = aimPos - dr.Go.transform.position;
                    if (dir.sqrMagnitude > 0.01f)
                        dr.Go.transform.rotation = Quaternion.Slerp(dr.Go.transform.rotation, Quaternion.LookRotation(dir.normalized), 14f * dt);

                    if (t >= dr.NextFireAt)
                    {
                        dr.NextFireAt = t + 0.42f;
                        int dmg = Mathf.Max(1, Mathf.RoundToInt(1.5f * (1f + (_waveNumber - 1) * 0.14f)));
                        SpawnLaserTracer(dr.Go.transform.position + dr.Go.transform.forward * 0.8f, aimPos, new Color(0.22f, 0.96f, 0.58f), 0.05f);
                        _fx.PlayTurretFireAt(dr.Go.transform.position);
                        DamageEnemy(target, dmg, aimPos, true);
                    }
                }
                else
                {
                    dr.Go.transform.rotation = Quaternion.Slerp(dr.Go.transform.rotation, _playerRoot.rotation, 4f * dt);
                }
            }
        }

        private IdhEnemyUnit FindNearestEnemy(Vector3 origin, float maxRange)
        {
            IdhEnemyUnit best = null;
            float bestSq = maxRange * maxRange;
            for (int i = 0; i < _enemies.Count; i++)
            {
                var e = _enemies[i];
                if (e == null || e.Hp <= 0) continue;
                float sq = (e.transform.position - origin).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = e; }
            }
            return best;
        }

        private int ActiveTurretCount()
        {
            int c = 0;
            for (int i = 0; i < _turretHardpoints.Count; i++)
                if (_turretHardpoints[i].Level > 0 && !_turretHardpoints[i].IsWrecked) c++;
            return c;
        }

        private TurretHardpoint FindNearestActiveTurret(Vector3 origin, float maxRange)
        {
            TurretHardpoint best = null;
            float bestSq = maxRange * maxRange;
            for (int i = 0; i < _turretHardpoints.Count; i++)
            {
                var hp = _turretHardpoints[i];
                if (hp.Level <= 0 || hp.IsWrecked) continue;
                float sq = (hp.Position - origin).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = hp; }
            }
            return best;
        }

        private void RefreshRifleVisuals()
        {
            if (_rifle == null) return;
            _rifle.SetUpgradeAttachments(_upgRapidPlasma, _upgShockwaveRounds, _upgApexDamage);
            _rifle.SetWeaponOverclockTier(_weaponMkLevel);
            // Distinct energy color evolution per Overclock MK tier / Relic / Overdrive!
            Color c = IsOverdriveActive()
                ? new Color(1.0f, 0.86f, 0.22f)
                : (_weaponMkLevel >= 5 || _upgApexDamage ? new Color(1.0f, 0.72f, 0.16f)
                : (_weaponMkLevel == 4 ? new Color(0.86f, 0.22f, 1.0f)
                : (_weaponMkLevel == 3 ? new Color(1.0f, 0.36f, 0.14f)
                : (_weaponMkLevel == 2 || _upgShockwaveRounds ? new Color(0.20f, 0.66f, 1.0f) : new Color(0.12f, 0.94f, 1.0f)))));
            _rifle.SetEnergyColor(c);
        }

        private bool IsPointInsideAnySafeHouse(Vector3 pos)
        {
            foreach (var sh in _safeHouses)
            {
                if (!IsSafeHouseActive(sh)) continue;
                float dx = pos.x - sh.Center.x;
                float dz = pos.z - sh.Center.z;
                if (dx * dx + dz * dz <= sh.Radius * sh.Radius && pos.y >= sh.Center.y - 2f && pos.y <= sh.Center.y + sh.Radius)
                    return true;
            }
            return false;
        }

        private Vector3 EnforceSafeHouseRepulsion(Vector3 pos)
        {
            foreach (var sh in _safeHouses)
            {
                if (!IsSafeHouseActive(sh)) continue;
                float minR = sh.Radius + 2.4f;
                float dx = pos.x - sh.Center.x;
                float dz = pos.z - sh.Center.z;
                float distSq = dx * dx + dz * dz;
                if (distSq < minR * minR)
                {
                    float dist = Mathf.Sqrt(distSq);
                    Vector2 push = dist > 0.01f ? new Vector2(dx / dist, dz / dist) : Vector2.up;
                    pos.x = sh.Center.x + push.x * minR;
                    pos.z = sh.Center.z + push.y * minR;
                }
            }
            return pos;
        }

        // ==================== FINITE WAVE DIRECTOR + ROUND MUSIC + HEALTH SCALING ====================

        private void StartFiniteWave(int waveNum, bool skipTransitionMusic = false)
        {
            _waveNumber = waveNum;
            _inWaveIntermission = false;
            _openingSequenceActive = false;
            _waveSpawnQueue.Clear();

            // Wave-scaled player survivability boost + modest emergency reserve top-up if empty
            _shieldHp = MaxShield();
            _hullHp = Mathf.Min(MaxHull(), _hullHp + 20f);
            if (_reserveAmmo < MaxMagSize()) _reserveAmmo = MaxMagSize();

            // Economy-Tuned Wave 1 -> Wave 5 Boss Checkpoint -> Wave 8 Aerial Boss -> Endless Escalation:
            //  Wave 1 (6 bots, ~277 Shards):       Ground Robots ONLY (cannot breach 350-Shard arch yet!)
            //  Wave 2 (10 bots, ~707 cum Shards):  Ground Robots + Fast Scouts -> breach 1st Wing + 1st Upgrade!
            //  Wave 3 (14 bots, ~1,290 cum):       First Aerial Drones enter the skies!
            //  Wave 4 (17 bots, ~2,100 cum):       First Armored Heavy Mechs (unshielded) — Final prep before Boss!
            //  Wave 5 (FIRST BOSS CHECKPOINT!):    DEDICATED GOLIATH GROUND BOSS (520 HP + 3 lethal phases — obliterates unupgraded players!)
            //  Wave 6:                             Shielded Juggernauts deploy with Energy Riot Shields!
            //  Wave 7:                             Heavy Aerial Gunships debut!
            //  Wave 8 (SECOND BOSS CHECKPOINT!):   DEDICATED SOVEREIGN AERIAL BOSS (835 HP + interceptor wings!)
            //  Wave 9:                             Intense mixed vanguard
            //  Wave 10:                            Boss + tactical escorts
            //  Wave 11+:                           Full mixed endless horde + Bosses every 2 rounds (Multi-Boss convergence at Wave 14+!)
            string banner;
            bool dedicatedBossWave = false;

            if (waveNum == 1)
            {
                EnqueueBatch(EnemyKind.GroundRobot, 6);
                banner = "WAVE 1 — 6 GROUND ROBOTS · HOLD THE HUB";
            }
            else if (waveNum == 2)
            {
                EnqueueMixed(6, 4, 0, 0, 0);
                banner = "WAVE 2 — 10 HOSTILES · FAST SCOUT BOTS DETECTED";
            }
            else if (waveNum == 3)
            {
                EnqueueMixed(5, 4, 5, 0, 0);
                banner = "WAVE 3 — 14 HOSTILES · EYES UP! AERIAL DRONES INBOUND";
            }
            else if (waveNum == 4)
            {
                EnqueueMixed(5, 5, 5, 2, 0);
                banner = "WAVE 4 — 17 HOSTILES · HEAVY ARMORED MECHS! UPGRADE BEFORE WAVE 5 BOSS";
            }
            else if (waveNum == 5)
            {
                _waveSpawnQueue.Enqueue(EnemyKind.GroundBossColossus);
                dedicatedBossWave = true;
                banner = "☠ WAVE 5 BOSS CHECKPOINT — GOLIATH COLOSSUS HAS BREACHED THE CANYON!";
            }
            else if (waveNum == 6)
            {
                EnqueueMixed(6, 5, 7, 3, 0);
                banner = "WAVE 6 — 21 HOSTILES · SHIELDED JUGGERNAUTS DEPLOYED!";
            }
            else if (waveNum == 7)
            {
                EnqueueMixed(6, 6, 8, 3, 3);
                banner = "WAVE 7 — 26 HOSTILES · HEAVY AERIAL GUNSHIPS INBOUND!";
            }
            else if (waveNum == 8)
            {
                _waveSpawnQueue.Enqueue(EnemyKind.SectorBoss);
                dedicatedBossWave = true;
                banner = "☠ WAVE 8 BOSS CHECKPOINT — SOVEREIGN DREADNOUGHT DESCENDING!";
            }
            else if (waveNum == 10)
            {
                _waveSpawnQueue.Enqueue(EnemyKind.GroundBossColossus);
                EnqueueMixed(4, 4, 4, 2, 1);
                banner = "☠ WAVE 10 — GOLIATH TITAN + ESCORT SQUAD!";
            }
            else
            {
                // Wave 9, 11, and Wave 12+ full endless escalation!
                int totalEnemies = 20 + waveNum * 2 + (waveNum * waveNum) / 40;
                int bossesToSpawn = 0;
                if (waveNum >= 12 && waveNum % 2 == 0)
                    bossesToSpawn = waveNum >= 14 ? (2 + (waveNum - 14) / 6) : 1;

                int gunships = Mathf.Clamp(2 + (waveNum - 7) / 2, 2, 8);
                int juggs = Mathf.Clamp(3 + (waveNum - 6) / 2, 3, 10);
                int rem = Mathf.Max(8, totalEnemies - gunships - juggs - bossesToSpawn);
                EnqueueMixed(rem / 3, rem / 3, rem - (rem / 3) * 2, juggs, gunships);

                for (int b = 0; b < bossesToSpawn; b++)
                {
                    _bossAlternator++;
                    EnemyKind bk = (_bossAlternator % 2 == 1) ? EnemyKind.GroundBossColossus : EnemyKind.SectorBoss;
                    _waveSpawnQueue.Enqueue(bk);
                }

                banner = bossesToSpawn >= 2
                    ? "☠ WAVE " + waveNum + " — MULTI-BOSS CONVERGENCE (" + bossesToSpawn + " BOSSES + " + (_waveSpawnQueue.Count - bossesToSpawn) + " HOSTILES)!"
                    : (bossesToSpawn == 1
                        ? "☠ WAVE " + waveNum + " — " + _waveSpawnQueue.Count + " HOSTILES · BOSS INBOUND!"
                        : "WAVE " + waveNum + " — " + _waveSpawnQueue.Count + " HOSTILES");
            }

            _nextWaveSpawnTime = Time.time + (dedicatedBossWave ? 0.85f : 0.55f);
            if (!dedicatedBossWave && !skipTransitionMusic) _fx.PlayWaveStartMusic();

            PushFeed(banner);
        }

        private void EnqueueBatch(EnemyKind kind, int count)
        {
            for (int i = 0; i < count; i++) _waveSpawnQueue.Enqueue(kind);
        }

        private void EnqueueMixed(int robots, int scouts, int strikers, int juggs, int gunships)
        {
            var list = new List<EnemyKind>();
            for (int i = 0; i < robots; i++) list.Add(EnemyKind.GroundRobot);
            for (int i = 0; i < scouts; i++) list.Add(EnemyKind.GroundScout);
            for (int i = 0; i < strikers; i++) list.Add(EnemyKind.AirStriker);
            for (int i = 0; i < juggs; i++) list.Add(EnemyKind.GroundJuggernaut);
            for (int i = 0; i < gunships; i++) list.Add(EnemyKind.MiniBossGunship);
            // Fisher-Yates shuffle so waves feel organic while keeping heavies staggered
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                var tmp = list[i]; list[i] = list[j]; list[j] = tmp;
            }
            for (int i = 0; i < list.Count; i++) _waveSpawnQueue.Enqueue(list[i]);
        }

        private void UpdateFiniteWaveDirector()
        {
            float t = Time.time;

            // Opening 12.5s planet-gaze arrival sequence — ZERO enemy spawns while taking in the world!
            if (_openingSequenceActive)
            {
                if (Input.GetKeyDown(KeyCode.N) || t >= _openingSequenceEndsAt)
                    StartFiniteWave(1, true);
                return;
            }

            // Continuously drive Dynamic Intensity Music Director (Calm / Combat / Ground Boss / Aerial Boss / Multi-Boss)!
            int groundBossCount = 0;
            int aerialBossCount = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                var e = _enemies[i];
                if (e == null) continue;
                if (e.Kind == EnemyKind.GroundBossColossus) groundBossCount++;
                else if (e.Kind == EnemyKind.SectorBoss) aerialBossCount++;
            }
            _fx.SetCombatMusicState(_enemies.Count > 0 || _waveSpawnQueue.Count > 0, groundBossCount, aerialBossCount, _inWaveIntermission);

            if (_inWaveIntermission)
            {
                if (Input.GetKeyDown(KeyCode.N) || t >= _intermissionEndsAt)
                    StartFiniteWave(_waveNumber + 1);
                return;
            }

            // Up to 24 concurrent active hostiles on screen!
            int maxConcurrent = Mathf.Min(24, 10 + _waveNumber * 2);
            if (_waveSpawnQueue.Count > 0 && _enemies.Count < maxConcurrent && t >= _nextWaveSpawnTime)
            {
                EnemyKind nextKind = _waveSpawnQueue.Dequeue();
                SwarmPersonality p = (SwarmPersonality)UnityEngine.Random.Range(0, 4);
                SpawnEnemyUnit(nextKind, Vector3.zero, p);
                _nextWaveSpawnTime = t + Mathf.Max(0.35f, 0.95f - _waveNumber * 0.04f);
            }

            if (_waveSpawnQueue.Count == 0 && _enemies.Count == 0)
            {
                _inWaveIntermission = true;
                _intermissionEndsAt = t + WaveIntermissionDuration;
                int bonus = 60 + _waveNumber * 25;
                _carriedShards += bonus;
                _shieldHp = MaxShield();
                if (_waveNumber > _bestWave)
                {
                    _bestWave = _waveNumber;
                    PlayerPrefs.SetInt(PrefsBestWaveKey, _bestWave);
                    PlayerPrefs.Save();
                }
                _fx.PlayWaveClearMusic();
                PushFeed("★ WAVE " + _waveNumber + " CLEARED! +" + bonus + " Shards · Hub Shield ON · [N] Launch Wave " + (_waveNumber + 1));
            }
        }

        // ==================== FINITE AMMO RELOAD, [G] GRENADE, [F] GRAPPLE & [Q] DASH ====================

        private void StartReload()
        {
            if (_isReloading || _ammoInMag >= MaxMagSize()) return;
            if (_reserveAmmo <= 0)
            {
                PushFeed("OUT OF RESERVE AMMO! Scoop enemy drops or buy at Ammo Terminal (40 Shards)");
                return;
            }
            _isReloading = true;
            _reloadStartedAt = Time.time;
            _reloadFinishesAt = Time.time + (_upgRapidPlasma ? 0.92f : 1.18f);
            _reloadAudioStage = 0;
            _fx.PlayReloadStage(0);
        }

        private void UpdateReloadState()
        {
            if (Input.GetKeyDown(KeyCode.R)) StartReload();
            if (_isReloading)
            {
                float progress = Mathf.InverseLerp(_reloadStartedAt, _reloadFinishesAt, Time.time);
                if (_reloadAudioStage == 0 && progress >= 0.48f) { _reloadAudioStage = 1; _fx.PlayReloadStage(1); }
                else if (_reloadAudioStage == 1 && progress >= 0.64f) { _reloadAudioStage = 2; _fx.PlayReloadStage(2); }
                if (_rifle != null) _rifle.AnimateReload(true, progress);
                if (Time.time >= _reloadFinishesAt)
                {
                    _isReloading = false;
                    int needed = MaxMagSize() - _ammoInMag;
                    int taken = Mathf.Min(needed, _reserveAmmo);
                    _ammoInMag += taken;
                    _reserveAmmo -= taken;
                    if (_rifle != null) _rifle.AnimateReload(false, 0f);
                }
            }
            else if (_rifle != null)
            {
                _rifle.AnimateReload(false, 0f);
            }
        }

        private void InitGrappleLineAndAnchor()
        {
            var go = new GameObject("AnimatedGrappleTether");
            _grappleLine = go.AddComponent<LineRenderer>();
            _grappleLine.positionCount = 14;
            _grappleLine.startWidth = 0.08f;
            _grappleLine.endWidth = 0.04f;
            _grappleLine.material = new Material(Shader.Find("Sprites/Default"));
            _grappleLine.startColor = new Color(0.18f, 0.95f, 1f);
            _grappleLine.endColor = new Color(0.85f, 0.98f, 1f);
            _grappleLine.enabled = false;

            _grappleAnchorVisual = new GameObject("GrappleAnchorClaw");
            Material glow = IdhProceduralPbr.CreateCrystalEnergyMaterial(new Color(0.18f, 0.95f, 1f));
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            DestroyImmediate(ring.GetComponent<Collider>());
            ring.transform.SetParent(_grappleAnchorVisual.transform, false);
            ring.transform.localScale = new Vector3(0.85f, 0.08f, 0.85f);
            ring.GetComponent<Renderer>().sharedMaterial = glow;
            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DestroyImmediate(core.GetComponent<Collider>());
            core.transform.SetParent(_grappleAnchorVisual.transform, false);
            core.transform.localScale = Vector3.one * 0.36f;
            core.GetComponent<Renderer>().sharedMaterial = glow;
            _grappleAnchorVisual.SetActive(false);
        }

        private void UpdateAbilitiesInput()
        {
            if (Cursor.lockState != CursorLockMode.Locked) return;

            // [G] = THROW PLASMA FRAG GRENADE!
            if (Input.GetKeyDown(KeyCode.G) && Time.time >= _nextGrenadeTime)
            {
                if (IsPlayerInSafeHouse())
                {
                    PushFeed("Weapons & Grenades safetied inside Sanctuary");
                }
                else
                {
                    ThrowPlayerGrenade();
                }
            }

            // [F] = GROUNDED GRAPPLING HOOK (diegetic fall-short whiff animation + misfire audio if no solid target!)
            if (Input.GetKeyDown(KeyCode.F) && Time.time >= _nextGrappleTime)
            {
                Ray ray = _fpsCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                if (Physics.Raycast(ray, out RaycastHit hit, 64f) && hit.point.y <= 26f)
                {
                    _grapplePoint = hit.point;
                    _isGrappling = true;
                    _grappleWhiffUntil = 0f;
                    _nextGrappleTime = Time.time + GrappleCooldownDuration();
                    _fx.PlayGrapple();
                    _fx.SpawnShatterBurst(_grapplePoint, new Color(0.20f, 0.95f, 1f), 10);
                }
                else
                {
                    _grappleWhiffUntil = Time.time + 0.30f;
                    _grappleWhiffDir = ray.direction;
                    _nextGrappleTime = Time.time + 0.45f;
                    _fx.PlayNoGrappleClick();
                }
            }

            if (Input.GetKeyUp(KeyCode.F) || Input.GetKeyDown(KeyCode.Space))
            {
                if (_isGrappling)
                {
                    _velocity.y = Mathf.Max(_velocity.y, 8.2f);
                    _isGrappling = false;
                }
            }

            // [Q] / LeftCtrl = KINETIC DASH!
            if ((Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.LeftControl)) && Time.time >= _nextDashTime)
            {
                float h = Input.GetAxisRaw("Horizontal");
                float v = Input.GetAxisRaw("Vertical");
                Vector3 dir = (_playerRoot.forward * v + _playerRoot.right * h);
                if (dir.sqrMagnitude < 0.01f) dir = _playerRoot.forward;
                _dashDirection = dir.normalized;
                _dashActiveUntil = Time.time + 0.18f;
                _dashInvulnUntil = Time.time + 0.32f; // Tactile i-frames for dodging out in the open!
                _nextDashTime = Time.time + DashCooldownDuration();
                _velocity = _dashDirection * (_upgSpeedBoosters ? 38f : 32f) + Vector3.up * 2.5f;
                _cameraShake = Mathf.Max(_cameraShake, 0.16f);
                _fx.PlayDash();
            }
        }

        private void ThrowPlayerGrenade()
        {
            _nextGrenadeTime = Time.time + GrenadeCooldownSeconds;
            _fx.PlayGrenadeThrow();

            Vector3 spawnPos = _fpsCamera.transform.position + _fpsCamera.transform.forward * 0.9f - _fpsCamera.transform.up * 0.15f;
            var go = IdhHighFidelityMeshes.CreatePlayerGrenadeVisual(_darkMetalMat, new Color(1.0f, 0.56f, 0.12f));
            go.transform.position = spawnPos;

            Vector3 throwVel = _fpsCamera.transform.forward * 24f + Vector3.up * 5.8f + _velocity * 0.25f;
            int dmg = Mathf.RoundToInt((8 + _waveNumber * 2) * GrenadeDamageScale() * (_upgApexDamage ? 1.75f : 1f));

            _playerGrenades.Add(new PlayerGrenade
            {
                Go = go,
                Velocity = throwVel,
                DetonateAt = Time.time + 1.35f,
                BlastRadius = 12.0f,
                Damage = dmg,
                Bounces = 0
            });
        }

        private void UpdatePlayerGrenades()
        {
            float t = Time.time;
            float dt = Time.deltaTime;

            for (int i = _playerGrenades.Count - 1; i >= 0; i--)
            {
                var g = _playerGrenades[i];
                if (g.Go == null) { _playerGrenades.RemoveAt(i); continue; }

                g.Velocity += Vector3.down * 22f * dt;
                Vector3 prev = g.Go.transform.position;
                Vector3 next = prev + g.Velocity * dt;
                g.Go.transform.Rotate(new Vector3(240f, 360f, 180f) * dt);

                bool detonateNow = t >= g.DetonateAt;

                // Direct enemy contact detonates immediately!
                foreach (var e in _enemies)
                {
                    if (e != null && Vector3.Distance(next, e.transform.position + Vector3.up * 1.2f) < (e.IsBoss() ? 4.2f : 2.1f))
                    {
                        detonateNow = true;
                        break;
                    }
                }

                // Terrain/wall bounce
                if (!detonateNow && Physics.Linecast(prev, next, out RaycastHit hit))
                {
                    if (hit.collider.GetComponentInParent<IdhEnemyUnit>() != null)
                    {
                        detonateNow = true;
                        next = hit.point;
                    }
                    else
                    {
                        next = hit.point + hit.normal * 0.22f;
                        g.Velocity = Vector3.Reflect(g.Velocity, hit.normal) * 0.48f;
                        g.Bounces++;
                        _fx.PlayGrenadeBounceAt(next);
                        if (g.Bounces >= 2) detonateNow = true;
                    }
                }

                float floorY = IdhProceduralPbr.SampleTerrainHeight(next.x, next.z, _sectorPositions) + 0.22f;
                if (!detonateNow && next.y < floorY)
                {
                    next.y = floorY;
                    g.Velocity.y = Mathf.Abs(g.Velocity.y) * 0.45f;
                    g.Velocity.x *= 0.65f;
                    g.Velocity.z *= 0.65f;
                    g.Bounces++;
                    _fx.PlayGrenadeBounceAt(next);
                }

                g.Go.transform.position = next;

                if (detonateNow)
                {
                    DetonatePlayerGrenade(g, next);
                    Destroy(g.Go);
                    _playerGrenades.RemoveAt(i);
                }
            }
        }

        private void DetonatePlayerGrenade(PlayerGrenade g, Vector3 center)
        {
            _fx.SpawnRealExplosion(center, new Color(1.0f, 0.52f, 0.14f), g.BlastRadius * 0.85f, true);
            _cameraShake = Mathf.Max(_cameraShake, 0.55f);

            int hits = 0;
            foreach (var enemy in new List<IdhEnemyUnit>(_enemies))
            {
                if (enemy == null) continue;
                float dist = Vector3.Distance(enemy.transform.position + Vector3.up * 1.2f, center);
                if (dist <= g.BlastRadius)
                {
                    float falloff = Mathf.Lerp(1.0f, 0.45f, dist / g.BlastRadius);
                    int dmg = Mathf.Max(2, Mathf.RoundToInt(g.Damage * falloff));
                    DamageEnemy(enemy, dmg, enemy.transform.position + Vector3.up * 1.2f, true);
                    hits++;
                }
            }
            if (hits > 0) _hitmarkerUntil = Time.time + 0.24f;
        }

        // ==================== MOVEMENT, FOOTSTEPS, JETPACK AUDIO+VFX & RMB ADS ====================

        private void UpdateFirstPersonMovementAndAds()
        {
            bool wantsAds = Cursor.lockState == CursorLockMode.Locked && !_isReloading && Input.GetMouseButton(1);
            _adsBlend = Mathf.MoveTowards(_adsBlend, wantsAds ? 1f : 0f, 10f * Time.deltaTime);

            if (_fpsCamera != null)
                _fpsCamera.fieldOfView = Mathf.Lerp(_baseFov, 42f, _adsBlend);

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                float sens = Mathf.Lerp(2.4f, 1.45f, _adsBlend);
                _yaw += Input.GetAxis("Mouse X") * sens;
                _pitch = Mathf.Clamp(_pitch - Input.GetAxis("Mouse Y") * (sens * 0.88f), -80f, 80f);
                _playerRoot.rotation = Quaternion.Euler(0f, _yaw, 0f);
            }

            Vector3 shakeOffset = Vector3.zero;
            if (_cameraShake > 0.001f)
            {
                float shakeScale = Mathf.Lerp(0.15f, 0.06f, _adsBlend);
                shakeOffset = UnityEngine.Random.insideUnitSphere * _cameraShake * shakeScale;
                _cameraShake = Mathf.Max(0f, _cameraShake - 3.8f * Time.deltaTime);
            }
            _fpsCamera.transform.localPosition = new Vector3(0f, 0.72f, 0f) + shakeOffset;
            _fpsCamera.transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);

            bool grounded = _cc.isGrounded;
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            bool sprint = Input.GetKey(KeyCode.LeftShift) && _adsBlend < 0.25f;
            float speedMult = (_upgSpeedBoosters ? 1.35f : 1.0f) * Mathf.Lerp(1f, 0.72f, _adsBlend);
            float moveSpeed = (sprint ? 17.8f : 11.4f) * speedMult;
            Vector3 wishMove = (_playerRoot.forward * v + _playerRoot.right * h).normalized * moveSpeed;

            bool jetpackingNow = false;

            if (_isGrappling)
            {
                Vector3 toAnchor = _grapplePoint - _playerRoot.position;
                if (toAnchor.magnitude < 4.5f || _playerRoot.position.y > 25f)
                {
                    _isGrappling = false;
                    _velocity.y = Mathf.Clamp(_velocity.y, 0f, 7.2f);
                }
                else
                {
                    Vector3 pull = toAnchor.normalized * 32f + Vector3.up * 3.0f;
                    pull.y = Mathf.Min(pull.y, 11.5f);
                    _velocity = Vector3.Lerp(_velocity, pull, 7f * Time.deltaTime);
                }
            }
            else if (Time.time < _dashActiveUntil)
            {
                _velocity = Vector3.Lerp(_velocity, _dashDirection * 32f, 10f * Time.deltaTime);
            }
            else
            {
                float blend = grounded ? 14f : 3.2f;
                _velocity.x = Mathf.Lerp(_velocity.x, wishMove.x, blend * Time.deltaTime);
                _velocity.z = Mathf.Lerp(_velocity.z, wishMove.z, blend * Time.deltaTime);

                float localGroundY = IdhProceduralPbr.SampleTerrainHeight(_playerRoot.position.x, _playerRoot.position.z, _sectorPositions);
                float altitudeAboveGround = _playerRoot.position.y - localGroundY;

                if (grounded)
                {
                    if (_velocity.y < -2f) _velocity.y = -2f;
                    if (Input.GetKeyDown(KeyCode.Space)) { _velocity.y = _upgTurboJetpack ? 10.6f : 8.8f; _fx.PlayJump(); }
                }
                else if (Input.GetKey(KeyCode.Space) && _jetpackFuel > 2f && altitudeAboveGround < (_upgTurboJetpack ? 9.5f : 7.5f))
                {
                    // Tactical Jump-Pack (lets you dodge & vault cover, NOT hop over natural +13m canyon mesas!)
                    jetpackingNow = true;
                    _velocity.y = Mathf.Lerp(_velocity.y, _upgTurboJetpack ? 6.0f : 4.4f, 6.0f * Time.deltaTime);
                    _jetpackFuel = Mathf.Max(0f, _jetpackFuel - (_upgTurboJetpack ? 46f : 62f) * Time.deltaTime);
                }
                else
                {
                    _velocity.y -= 25f * Time.deltaTime;
                }
            }

            // Jetpack looping thruster audio + glowing exhaust plasma plume!
            _fx.SetJetpackThrusting(jetpackingNow, Time.deltaTime);
            if (jetpackingNow && Time.time >= _nextJetpackPuffAt)
            {
                _nextJetpackPuffAt = Time.time + 0.06f;
                _fx.SpawnJetpackExhaustPuff(_playerRoot.position + Vector3.down * 0.85f);
                _cameraShake = Mathf.Max(_cameraShake, 0.05f);
            }

            // Paced canyon gravel footsteps when grounded & moving!
            if (grounded && wishMove.magnitude > 1.0f && Time.time >= _nextFootstepAt)
            {
                _fx.PlayFootstep(sprint);
                _nextFootstepAt = Time.time + (sprint ? 0.27f : 0.40f);
            }

            _cc.Move(_velocity * Time.deltaTime);

            Vector3 p = _playerRoot.position;
            float terrainY = IdhProceduralPbr.SampleTerrainHeight(p.x, p.z, _sectorPositions);
            if (p.y < terrainY + 0.9f)
            {
                _cc.enabled = false;
                _playerRoot.position = new Vector3(p.x, terrainY + 1.05f, p.z);
                _cc.enabled = true;
                if (_velocity.y < 0f) _velocity.y = 0f;
            }
            // Butter-smooth SDF wall-sliding (millimeter penetration push + velocity projection — ZERO 5ft teleport jitter!)
            Vector2 p2 = new Vector2(_playerRoot.position.x, _playerRoot.position.z);
            if (IdhCanyonMapLayout.SmoothSlideInsideCanyon(ref p2, 1.8f, out Vector2 wallNorm, out float curFloorY))
            {
                _cc.enabled = false;
                _playerRoot.position = new Vector3(p2.x, _playerRoot.position.y, p2.y);
                _cc.enabled = true;
                float pushOut = _velocity.x * wallNorm.x + _velocity.z * wallNorm.y;
                if (pushOut > 0f)
                {
                    _velocity.x -= wallNorm.x * pushOut;
                    _velocity.z -= wallNorm.y * pushOut;
                }
            }
            if (_playerRoot.position.y > curFloorY + 12.0f)
            {
                _cc.enabled = false;
                _playerRoot.position = new Vector3(_playerRoot.position.x, curFloorY + 12.0f, _playerRoot.position.z);
                _cc.enabled = true;
                if (_velocity.y > 0f) _velocity.y = 0f;
                _isGrappling = false;
            }
            Vector2 horiz = new Vector2(_playerRoot.position.x, _playerRoot.position.z);
            if (horiz.magnitude > 142f)
            {
                horiz = horiz.normalized * 142f;
                _cc.enabled = false;
                _playerRoot.position = new Vector3(horiz.x, _playerRoot.position.y, horiz.y);
                _cc.enabled = true;
            }

            if (_cc.isGrounded && !_wasGrounded) _fx.PlayLand();
            _wasGrounded = _cc.isGrounded;

            // Animated crackling plasma grapple tether + diegetic "fall-short whiff" animation when misfired!
            if (_grappleLine != null)
            {
                bool whiffing = !_isGrappling && Time.time < _grappleWhiffUntil;
                _grappleLine.enabled = _isGrappling || whiffing;
                if (_grappleAnchorVisual != null) _grappleAnchorVisual.SetActive(_isGrappling);

                if (_isGrappling)
                {
                    _grappleLine.startColor = new Color(0.18f, 0.95f, 1f);
                    _grappleLine.endColor = new Color(0.85f, 0.98f, 1f);
                    Vector3 handOrigin = _fpsCamera.transform.position - _fpsCamera.transform.right * 0.34f - _fpsCamera.transform.up * 0.22f;
                    Vector3 right = _fpsCamera.transform.right;
                    Vector3 up = _fpsCamera.transform.up;
                    int segs = _grappleLine.positionCount;
                    for (int i = 0; i < segs; i++)
                    {
                        float f = i / (float)(segs - 1);
                        Vector3 basePt = Vector3.Lerp(handOrigin, _grapplePoint, f);
                        float amp = Mathf.Sin(f * Mathf.PI) * 0.26f;
                        float wave = Time.time * 28f + f * 18f;
                        Vector3 coil = (right * Mathf.Cos(wave) + up * Mathf.Sin(wave)) * amp;
                        _grappleLine.SetPosition(i, basePt + coil);
                    }
                    if (_grappleAnchorVisual != null)
                    {
                        _grappleAnchorVisual.transform.position = _grapplePoint;
                        _grappleAnchorVisual.transform.Rotate(Vector3.up, 320f * Time.deltaTime, Space.Self);
                    }
                }
                else if (whiffing)
                {
                    // Tether shoots out ~22m, arcs limply downward with gravity, and retracts — zero nagging text!
                    float pWhiff = 1f - ((_grappleWhiffUntil - Time.time) / 0.30f); // 0 -> 1
                    float extend = Mathf.Sin(pWhiff * Mathf.PI); // shoots out then retracts
                    float reach = 22f * extend;
                    _grappleLine.startColor = new Color(1.0f, 0.54f, 0.16f);
                    _grappleLine.endColor = new Color(1.0f, 0.28f, 0.14f, 0.45f);
                    Vector3 handOrigin = _fpsCamera.transform.position - _fpsCamera.transform.right * 0.34f - _fpsCamera.transform.up * 0.22f;
                    int segs = _grappleLine.positionCount;
                    for (int i = 0; i < segs; i++)
                    {
                        float f = i / (float)(segs - 1);
                        float droop = f * f * (3.8f + pWhiff * 4.2f);
                        Vector3 pt = handOrigin + _grappleWhiffDir * (reach * f) + Vector3.down * droop;
                        _grappleLine.SetPosition(i, pt);
                    }
                }
            }

            if (_rifle != null)
            {
                Transform t = _rifle.transform;
                if (_isReloading)
                {
                    // Let IdhSciFiRifleRig.AnimateReload's 4-stage choreography drive the exact cant/slap/rack motion cleanly!
                    t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.identity, 16f * Time.deltaTime);
                    t.localPosition = Vector3.Lerp(t.localPosition, _gunHipPos, 14f * Time.deltaTime);
                }
                else
                {
                    t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.identity, 16f * Time.deltaTime);
                    float moving = wishMove.magnitude > 0.5f && _cc.isGrounded ? 1f : 0f;
                    _walkBobTimer += Time.deltaTime * (sprint ? 12f : 8f) * moving;
                    float bobScale = Mathf.Lerp(1f, 0.16f, _adsBlend);
                    Vector3 bob = new Vector3(
                        Mathf.Cos(_walkBobTimer * 0.5f) * 0.013f * moving * bobScale,
                        Mathf.Abs(Mathf.Sin(_walkBobTimer)) * 0.016f * moving * bobScale,
                        0f
                    );
                    Vector3 targetPose = Vector3.Lerp(_gunHipPos, _gunAdsPos, _adsBlend);
                    t.localPosition = Vector3.Lerp(t.localPosition, targetPose + bob, 16f * Time.deltaTime);
                }
            }
        }

        private void UpdateAimAndFire()
        {
            _aimedTarget = null;
            _aimedEnemy = null;

            Ray aimRay = _fpsCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            RaycastHit hit;
            bool hasHit = Physics.Raycast(aimRay, out hit, 180f);
            if (hasHit)
            {
                _aimedTarget = hit.collider.GetComponentInParent<IdhMoveTarget>();
                _aimedEnemy = hit.collider.GetComponentInParent<IdhEnemyUnit>();
            }

            if (Input.GetKeyDown(KeyCode.E) && _aimedTarget != null)
            {
                ExecuteCrystalTarget(_aimedTarget);
                return;
            }

            if (_isReloading) return;

            bool rapidMode = _upgRapidPlasma || IsOverdriveActive();
            bool fireInput = Cursor.lockState == CursorLockMode.Locked &&
                             (rapidMode ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0));
            float cooldown = IsOverdriveActive() ? 0.09f : (_upgRapidPlasma ? 0.13f : 0.22f);

            if (fireInput && Time.time >= _nextFireTime)
            {
                if (IsPlayerInSafeHouse() && _aimedTarget == null)
                {
                    _nextFireTime = Time.time + 0.45f;
                    PushFeed("🛡 WEAPONS SAFETIED — Step outside Sanctuary to engage hostiles");
                    return;
                }

                // Always allow shooting Decision Crystals even if dry on ammo (or use [E]),
                // while combat shots consume finite magazine & reserve ammunition!
                if (_ammoInMag <= 0 && _aimedTarget == null)
                {
                    if (_reserveAmmo > 0) StartReload();
                    else
                    {
                        _nextFireTime = Time.time + 0.5f;
                        PushFeed("OUT OF AMMO! Collect enemy ammo cells or buy at Ammo Terminal (40 Shards)");
                    }
                    return;
                }

                if (!IsOverdriveActive() && _aimedTarget == null) _ammoInMag = Mathf.Max(0, _ammoInMag - 1);
                _nextFireTime = Time.time + cooldown;
                _fx.PlayBlaster(rapidMode);
                _muzzleFlashUntil = Time.time + 0.055f;
                _cameraShake = Mathf.Max(_cameraShake, Mathf.Lerp(0.18f, 0.08f, _adsBlend));

                Vector3 muzzle = (_rifle != null && _rifle.MuzzleTip != null)
                    ? _rifle.MuzzleTip.position
                    : _fpsCamera.transform.position;
                Vector3 endPoint = hasHit ? hit.point : aimRay.origin + aimRay.direction * 115f;

                if (_rifle != null)
                {
                    Vector3 basePose = Vector3.Lerp(_gunHipPos, _gunAdsPos, _adsBlend);
                    float kick = Mathf.Lerp(0.095f, 0.042f, _adsBlend);
                    _rifle.transform.localPosition = basePose + new Vector3(0f, kick * 0.2f, -kick);
                }

                Color beamCol = IsOverdriveActive()
                    ? new Color(1.0f, 0.84f, 0.16f)
                    : (_upgApexDamage ? new Color(1.0f, 0.62f, 0.14f)
                    : (_upgShockwaveRounds ? new Color(0.24f, 0.68f, 1.0f) : new Color(0.10f, 0.92f, 1.0f)));
                SpawnLaserTracer(muzzle, endPoint, beamCol, _upgShockwaveRounds ? 0.10f : 0.06f);

                if (_aimedTarget != null)
                {
                    _hitmarkerUntil = Time.time + 0.18f;
                    ExecuteCrystalTarget(_aimedTarget);
                }
                else if (_aimedEnemy != null)
                {
                    _hitmarkerUntil = Time.time + 0.18f;
                    bool hitPhysicalShield = hit.collider.GetComponent<IdhEnemyShieldCollider>() != null;
                    if (hitPhysicalShield)
                    {
                        // Pixel-accurate physical shield block — ONLY hitting the actual Energy Riot Shield blocks!
                        _fx.SpawnShatterBurst(hit.point, new Color(1f, 0.52f, 0.12f), 12);
                        _fx.PlayShieldBlockedAt(hit.point);
                        _damagePopups.Add(new FloatingDamagePopup
                        {
                            WorldPos = hit.point + Vector3.up * 0.45f,
                            Text = "SHIELD BLOCKED",
                            Color = new Color(1.0f, 0.55f, 0.16f),
                            BornAt = Time.time,
                            Duration = 0.85f,
                            IsCrit = false
                        });
                    }
                    else
                    {
                        int baseDmg = (_upgShockwaveRounds ? 2 : 1) * (IsOverdriveActive() ? 2 : 1) * (_upgApexDamage ? 2 : 1);
                        int scaledDmg = Mathf.Max(1, Mathf.RoundToInt(baseDmg * WeaponDamageScale()));
                        DamageEnemy(_aimedEnemy, scaledDmg, hit.point, false);

                        if (_upgShockwaveRounds)
                        {
                            _fx.SpawnRealExplosion(hit.point, new Color(0.24f, 0.72f, 1.0f), 4.5f, false);
                            int splashDmg = Mathf.Max(1, Mathf.RoundToInt(WeaponDamageScale()));
                            foreach (var other in new List<IdhEnemyUnit>(_enemies))
                            {
                                if (other != null && other != _aimedEnemy &&
                                    Vector3.Distance(other.transform.position, hit.point) < 8f)
                                {
                                    DamageEnemy(other, splashDmg, other.transform.position, true);
                                }
                            }
                        }
                    }
                }
                else if (hasHit)
                {
                    _fx.SpawnShatterBurst(hit.point, beamCol, 6);
                }

                if (_ammoInMag <= 0) StartReload();
            }
        }

        private void ExecuteCrystalTarget(IdhMoveTarget target)
        {
            if (target.Pending) return;
            if (!_activeEncounters.TryGetValue(target.EntityId, out var enc)) return;
            if (enc.Pending) return;

            enc.Pending = true;
            enc.ChosenTarget = target;
            foreach (var t in enc.Targets) t.Pending = true;

            _fx.SpawnShatterBurst(target.transform.position, Color.cyan, 14);
            _client.SendPlayerAction(target.EntityId, target.MoveId);
            PushFeed("COMMITTED: " + target.Label);
        }

        private void BlinkWarpToHighestPrioritySector()
        {
            ActiveEncounter top = null;
            foreach (var kv in _activeEncounters)
                if (top == null || kv.Value.Data.severity > top.Data.severity) top = kv.Value;

            if (top == null) { PushFeed("All decision beacons clear"); return; }

            Vector3 sectorPos = _sectorPositions[top.SectorIndex];
            Vector3 inwardDir = (-new Vector3(sectorPos.x, 0f, sectorPos.z)).normalized;
            Vector3 dest = sectorPos + inwardDir * 15.5f;
            dest.y = IdhProceduralPbr.SampleTerrainHeight(dest.x, dest.z, _sectorPositions) + 1.6f;

            _isGrappling = false;
            _velocity = Vector3.zero;
            _cc.enabled = false;
            _playerRoot.position = dest;
            _cc.enabled = true;

            Vector3 lookDir = (sectorPos + Vector3.up * 2.5f) - _fpsCamera.transform.position;
            _yaw = Quaternion.LookRotation(lookDir.normalized).eulerAngles.y;
            _pitch = 0f;
            _playerRoot.rotation = Quaternion.Euler(0f, _yaw, 0f);
            _fpsCamera.transform.localRotation = Quaternion.identity;
            _fx.PlayPowerup();
        }

        // ==================== ARCADE RUN-OVER & WAVE-1 RESTART ====================

        private void DamagePlayer(int amount)
        {
            if (_isDead || IsPlayerInSafeHouse() || Time.time < _dashInvulnUntil) return;
            _lastDamageTime = Time.time;
            _damageFlashUntil = Time.time + 0.25f;
            _cameraShake = Mathf.Max(_cameraShake, 0.44f);

            float shieldBefore = _shieldHp;
            float hullBefore = _hullHp;
            if (_shieldHp > 0f)
            {
                float absorbed = Mathf.Min(_shieldHp, amount);
                _shieldHp -= absorbed;
                float overflow = amount - absorbed;
                if (overflow > 0f) _hullHp = Mathf.Max(0f, _hullHp - overflow);
            }
            else
            {
                _hullHp = Mathf.Max(0f, _hullHp - amount);
            }

            _fx.PlayPlayerDamage(shieldBefore > 0f, shieldBefore > 0f && _shieldHp <= 0f, _hullHp < hullBefore);

            if (_hullHp <= 0f) TriggerPlayerDeath();
        }

        private void TriggerPlayerDeath()
        {
            _isDead = true;
            _isGrappling = false;
            _adsBlend = 0f;
            _velocity = Vector3.zero;
            _fx.SetJetpackThrusting(false, 1f);
            _fx.PlayDeath();
            LockCursor(false);

            bool newBestWave = _waveNumber > _bestWave;
            if (newBestWave)
            {
                _bestWave = _waveNumber;
                PlayerPrefs.SetInt(PrefsBestWaveKey, _bestWave);
            }
            bool newHighScore = _score > _highScore;
            if (newHighScore)
            {
                _highScore = _score;
                PlayerPrefs.SetInt(PrefsHighScoreKey, _highScore);
            }
            PlayerPrefs.Save();

            _deathSummary =
                "Wave Reached: <b>" + _waveNumber + "</b>  (Personal Best: Wave " + _bestWave + (newBestWave ? " ★ NEW RECORD!" : "") + ")\n" +
                "Final Score: <b>" + _score.ToString("N0") + "</b>  (High Score: " + _highScore.ToString("N0") + (newHighScore ? " ★ NEW BEST!" : "") + ")\n" +
                "Hostiles Eliminated: " + _runKills + "   ·   Weakpoint Crits: " + _runCrits + "   ·   Turrets Deployed: " + _runTurretsBuilt + "\n" +
                "Weapon Tier Reached: MK " + _weaponMkLevel + "\n\n" +
                "All perks, turrets, drones, and upgrades reset for a fresh arcade run from Wave 1.";
        }

        private void RedeployAfterDeath()
        {
            _isDead = false;
            _waveNumber = 1;
            _score = 0;
            _carriedShards = 0;
            _scrapParts = 0;
            _runKills = 0;
            _runCrits = 0;
            _runTurretsBuilt = 0;
            _comboMultiplier = 1;
            _upgRapidPlasma = false;
            _upgShockwaveRounds = false;
            _upgTurboJetpack = false;
            _upgSpeedBoosters = false;
            _upgShieldMatrix = false;
            _upgApexDamage = false;
            _weaponMkLevel = 1;
            _hullHp = MaxHull();
            _shieldHp = MaxShield();
            _ammoInMag = MaxMagSize();
            _reserveAmmo = 112;
            _isReloading = false;
            _jetpackFuel = 100f;
            _bossAlternator = 0;
            RefreshRifleVisuals();

            foreach (var p in _enemyProjectiles) if (p.Go != null) Destroy(p.Go);
            _enemyProjectiles.Clear();
            foreach (var g in _playerGrenades) if (g.Go != null) Destroy(g.Go);
            _playerGrenades.Clear();
            foreach (var d in _ammoDrops) if (d.Go != null) Destroy(d.Go);
            _ammoDrops.Clear();
            foreach (var orb in _syphonOrbs) if (orb.Go != null) Destroy(orb.Go);
            _syphonOrbs.Clear();
            foreach (var sp in _scrapPartDrops) if (sp.Go != null) Destroy(sp.Go);
            _scrapPartDrops.Clear();
            foreach (var e in _enemies) if (e != null) Destroy(e.gameObject);
            _enemies.Clear();
            foreach (var dr in _companionDrones) if (dr.Go != null) Destroy(dr.Go);
            _companionDrones.Clear();
            foreach (var hp in _turretHardpoints)
            {
                hp.Level = 0;
                hp.Hp = 0;
                hp.MaxHp = 0;
                hp.IsWrecked = false;
                if (hp.TurretVisual != null) { Destroy(hp.TurretVisual); hp.TurretVisual = null; hp.TurretHead = null; }
            }
            foreach (var ped in _pedestals)
            {
                ped.Claimed = false;
                if (ped.HoloVisual != null) ped.HoloVisual.SetActive(true);
            }
            // Re-collapse all 4 Hub Boulder Rubble Gates for a fresh Wave 1 run!
            for (int a = 0; a < _archGates.Count; a++)
            {
                _archGates[a].Unlocked = false;
                _archGates[a].OpenProgress = 0f;
                _archUnlocked[a] = false;
                if (_archGates[a].Blocker != null) _archGates[a].Blocker.enabled = true;
            }
            // Re-lock & slide shut outer blast doors for the fresh Wave 1 run!
            Material lockMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(new Color(1.0f, 0.36f, 0.14f));
            for (int i = 0; i < _wingGates.Count; i++)
            {
                _wingGates[i].Unlocked = false;
                _wingGates[i].OpenProgress = 0f;
                _wingUnlocked[_wingGates[i].WingIndex] = false;
                if (_wingGates[i].LeftLeaf != null) _wingGates[i].LeftLeaf.localPosition = _wingGates[i].LeftClosedLocal;
                if (_wingGates[i].RightLeaf != null) _wingGates[i].RightLeaf.localPosition = _wingGates[i].RightClosedLocal;
                if (_wingGates[i].LockBars != null)
                    foreach (var r in _wingGates[i].LockBars) if (r != null) r.sharedMaterial = lockMat;
            }

            BeginOpeningArrivalSequence();
            LockCursor(true);
        }

        private void RegisterComboAndRewards(int basePoints, int flatShards)
        {
            if (Time.time < _comboExpiresAt) _comboMultiplier = Mathf.Min(5, _comboMultiplier + 1);
            else _comboMultiplier = 1;
            _comboExpiresAt = Time.time + 8.5f;

            // Score scales with combo & wave; Shards stay TIGHT & FLAT so economy never hyperinflates!
            float scoreMult = 1f + (_waveNumber - 1) * 0.2f;
            _score += Mathf.RoundToInt(basePoints * _comboMultiplier * scoreMult);
            _carriedShards += flatShards;
        }

        private void UpdateComboAndRegen()
        {
            if (_comboMultiplier > 1 && Time.time >= _comboExpiresAt) _comboMultiplier = 1;
            RefreshRifleVisuals();

            if (_shieldHp < MaxShield() && (IsPlayerInSafeHouse() || Time.time - _lastDamageTime >= 4.2f))
            {
                float rate = IsPlayerInSafeHouse() ? 50f : (_upgShieldMatrix ? 36f : 24f);
                _shieldHp = Mathf.Min(MaxShield(), _shieldHp + rate * Time.deltaTime);
            }

            if (_cc.isGrounded)
            {
                float jpRegen = _upgTurboJetpack ? 44f : 28f;
                _jetpackFuel = Mathf.Min(100f, _jetpackFuel + jpRegen * Time.deltaTime);
            }
        }

        // ==================== DECISION ENCOUNTERS ====================

        private static DecisionTier ClassifyDecisionTier(GameSpawnEntityParams e)
        {
            bool lowRev = !string.IsNullOrEmpty(e.reversibility) && e.reversibility != "HIGH";
            if (e.severity >= 0.76f || lowRev) return DecisionTier.Critical;
            if (e.severity >= 0.52f) return DecisionTier.Elevated;
            return DecisionTier.Routine;
        }

        private void HandleSpawnEntity(GameSpawnEntityParams entity)
        {
            if (_activeEncounters.ContainsKey(entity.entity_id)) return;
            if (_radarQueue.Exists(e => e.entity_id == entity.entity_id)) return;

            int sectorIdx = ParseSectorIndex(entity.stream_id);
            if (_activeEncounters.Count >= MaxSimultaneousEncounters || IsSectorOccupied(sectorIdx))
            {
                _radarQueue.Add(entity);
                _radarQueue.Sort((a, b) => b.severity.CompareTo(a.severity));
                return;
            }
            DeployEncounter(entity);
        }

        private bool IsSectorOccupied(int sectorIdx)
        {
            foreach (var kv in _activeEncounters)
                if (kv.Value.SectorIndex == sectorIdx) return true;
            return false;
        }

        private void DeployEncounter(GameSpawnEntityParams entity)
        {
            int sectorIdx = ParseSectorIndex(entity.stream_id);
            DecisionTier tier = ClassifyDecisionTier(entity);
            Vector3 basePos = _sectorPositions[sectorIdx];
            Color accent = tier == DecisionTier.Critical ? new Color(1f, 0.16f, 0.26f) : ArchetypeColor(entity.archetype);

            var root = new GameObject("Encounter_" + entity.entity_id);
            root.transform.position = basePos;

            float coreScale = tier == DecisionTier.Critical ? 4.4f : (tier == DecisionTier.Elevated ? 3.5f : 2.8f);
            var core = IdhHighFidelityMeshes.CreateDecisionCrystalCore(coreScale, accent, _darkMetalMat);
            core.transform.SetParent(root.transform, false);
            core.transform.localPosition = new Vector3(0f, 0.30f, 0f);

            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            DestroyImmediate(beam.GetComponent<Collider>());
            beam.transform.SetParent(root.transform, false);
            beam.transform.localPosition = new Vector3(0f, 45f, 0f);
            float beamWidth = tier == DecisionTier.Critical ? 1.15f : (tier == DecisionTier.Elevated ? 0.78f : 0.50f);
            beam.transform.localScale = new Vector3(beamWidth, 45f, beamWidth);
            SetMaterialColor(beam, accent, true);

            var enc = new ActiveEncounter
            {
                Data = entity,
                Tier = tier,
                SectorIndex = sectorIdx,
                Root = root,
                CoreVisual = core,
                SkyBeam = beam,
            };

            if (entity.available_moves != null)
            {
                Vector3 towardCenter = (-new Vector3(basePos.x, 0f, basePos.z)).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, towardCenter).normalized;
                int count = entity.available_moves.Length;

                for (int i = 0; i < count; i++)
                {
                    var move = entity.available_moves[i];
                    float offset = (i - (count - 1) * 0.5f) * 5.2f;
                    Vector3 localPos = towardCenter * 4.5f + side * offset + new Vector3(0f, 2.2f, 0f);

                    Color moveColor;
                    if (!move.reversible) moveColor = new Color(0.98f, 0.18f, 0.28f);
                    else if (move.risk_delta < -0.05f) moveColor = new Color(0.10f, 0.90f, 1.0f);
                    else if (entity.upside_variance >= 0.60f && move.risk_delta >= 0f) moveColor = new Color(0.78f, 0.34f, 1.0f);
                    else if (move.risk_delta > 0.05f) moveColor = new Color(1.0f, 0.68f, 0.14f);
                    else moveColor = new Color(0.20f, 0.94f, 0.58f);

                    var crystal = IdhHighFidelityMeshes.CreateOptionCrystalTarget(moveColor, _darkMetalMat);
                    crystal.name = "MoveCrystal_" + move.move_id;
                    crystal.transform.SetParent(root.transform, false);
                    crystal.transform.localPosition = localPos;

                    var hitCol = crystal.AddComponent<BoxCollider>();
                    hitCol.size = new Vector3(1.8f, 2.5f, 1.8f);
                    hitCol.center = Vector3.zero;

                    var target = crystal.AddComponent<IdhMoveTarget>();
                    target.EntityId = entity.entity_id;
                    target.MoveId = move.move_id;
                    target.Label = move.label;
                    target.TradeoffSummary = move.tradeoff_summary;
                    target.Cost = move.cost;
                    target.RiskDelta = move.risk_delta;
                    target.Reversible = move.reversible;
                    target.Archetype = entity.archetype;
                    target.UpsideVariance = entity.upside_variance;
                    target.Tier = tier;
                    enc.Targets.Add(target);
                }
            }

            _activeEncounters[entity.entity_id] = enc;

            if (tier == DecisionTier.Critical)
            {
                SpawnEnemyUnit(EnemyKind.GroundBossColossus, basePos, SwarmPersonality.BlinkyPursuer);
                _fx.PlayBossArrivalMusic();
                PushFeed("🔥 CRITICAL SECTOR " + (sectorIdx + 1).ToString("00") + " — Sanctuary Shield ON!");
            }
            else if (tier == DecisionTier.Elevated)
            {
                SpawnEnemyUnit(EnemyKind.MiniBossGunship, basePos, SwarmPersonality.InkyFlanker);
                _fx.PlayPowerup();
                PushFeed("⚠ ELEVATED SECTOR " + (sectorIdx + 1).ToString("00") + " — Sanctuary Shield ON!");
            }
            else
            {
                _fx.PlayPowerup();
                PushFeed("SECTOR " + (sectorIdx + 1).ToString("00") + " DECISION LIVE — Sanctuary Shield ON!");
            }
        }

        private void HandleResolveEntity(GameResolveEntityParams res)
        {
            _radarQueue.RemoveAll(e => e.entity_id == res.entity_id);

            if (_activeEncounters.TryGetValue(res.entity_id, out var enc))
            {
                int sectorIdx = enc.SectorIndex;
                Vector3 pos = _sectorPositions[sectorIdx] + Vector3.up * 2.5f;
                if (res.status == "RESOLVED") ApplyDecisionConsequences(enc, pos);
                else PushFeed(res.entity_id + ": " + res.status);

                if (enc.Root != null) Destroy(enc.Root);
                _activeEncounters.Remove(res.entity_id);
                TriggerPostDecisionCountdown(sectorIdx);
            }

            while (_activeEncounters.Count < MaxSimultaneousEncounters)
            {
                int nextIdx = -1;
                for (int i = 0; i < _radarQueue.Count; i++)
                    if (!IsSectorOccupied(ParseSectorIndex(_radarQueue[i].stream_id))) { nextIdx = i; break; }
                if (nextIdx < 0) break;
                var next = _radarQueue[nextIdx];
                _radarQueue.RemoveAt(nextIdx);
                DeployEncounter(next);
            }
        }

        private void ApplyDecisionConsequences(ActiveEncounter enc, Vector3 sectorCenter)
        {
            _cameraShake = 0.45f;
            _fx.SpawnRealExplosion(sectorCenter, ArchetypeColor(enc.Data.archetype), 12f, true);

            int tierMult = enc.Tier == DecisionTier.Critical ? 3 : (enc.Tier == DecisionTier.Elevated ? 2 : 1);
            var chosen = enc.ChosenTarget;

            if (chosen != null && chosen.RiskDelta < -0.05f)
            {
                int hit = 0;
                foreach (var enemy in new List<IdhEnemyUnit>(_enemies))
                {
                    if (enemy != null && Vector3.Distance(enemy.transform.position, sectorCenter) < 30f)
                    {
                        DamageEnemy(enemy, enemy.IsBoss() ? 8 : 99, enemy.transform.position, true);
                        hit++;
                    }
                }
                _shieldHp = Mathf.Min(MaxShield(), _shieldHp + 40f);
                RegisterComboAndRewards(250 * tierMult, 95 * tierMult);
                PushFeed("EMP SHOCKWAVE! Hit " + hit + " hostiles · Dome collapsing in 3s");
            }
            else if (chosen != null && chosen.UpsideVariance >= 0.60f && chosen.RiskDelta >= 0f)
            {
                _overdriveUntil = Time.time + 14f;
                _ammoInMag = MaxMagSize();
                RegisterComboAndRewards(350 * tierMult, 145 * tierMult);
                PushFeed("OVERDRIVE BET! 14s Unlimited Rapid-Fire · Dome collapsing in 3s");
            }
            else if (chosen != null && chosen.RiskDelta > 0.05f)
            {
                RegisterComboAndRewards(140 * tierMult, 65 * tierMult);
                PushFeed("DEFERRED (+Shards) · Dome collapsing in 3s");
            }
            else
            {
                _jetpackFuel = 100f;
                _shieldHp = Mathf.Min(MaxShield(), _shieldHp + 30f);
                _hullHp = Mathf.Min(MaxHull(), _hullHp + 20f);
                RegisterComboAndRewards(210 * tierMult, 85 * tierMult);
                PushFeed("BALANCED RELAY (+Hull, +Shields) · Dome collapsing in 3s");
            }
        }

        // ==================== WORLD & SCULPTED ROOMS ====================

        private GameObject CreateSolidBlock(Transform parent, string name, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private void BuildMultiZoneFrontierWorld()
        {
            // 1. Place all 10 Decision Sectors cleanly inside the 7 outer rooms & 3 canyon junctions!
            for (int i = 0; i < SectorCount; i++)
            {
                Vector2 xz = IdhCanyonMapLayout.DecisionSectorXZ[i];
                IdhCanyonMapLayout.EvaluateWalkableSdf(xz.x, xz.y, out float fy);
                _sectorPositions[i] = new Vector3(xz.x, fy, xz.y);
                _sectorColors[i] = Color.HSVToRGB(i / (float)SectorCount, 0.72f, 0.90f);
            }

            // 2. Sculpt the exact SDF canyon terrain (flat-topped natural +13m mesas framing every room & corridor!)
            IdhProceduralPbr.CreateSculptedCanyonTerrain(_sectorPositions);

            // 3. Central Hub Arena (0, 0, r=32m)
            IdhHighFidelityMeshes.CreateBeveledPad("CentralHubVaultPad", Vector3.zero, 8.2f, 1.0f, _hubVaultMat, new Color(1f, 0.80f, 0.24f));
            var hubDome = CreateSanctuaryDomeVisual(Vector3.zero, 11.5f, out Renderer hubDomeRend);
            hubDome.SetActive(false);
            _safeHouses.Add(new SafeHouseZone
            {
                Name = "CENTRAL HUB (INTERMISSION)", Center = Vector3.zero, Radius = 11.5f, IntermissionOnly = true,
                DomeVisual = hubDome, DomeRenderer = hubDomeRend
            });

            IdhHighFidelityMeshes.CreateSatelliteRelayTower(new Vector3(11.5f, 0.05f, 11.5f), Quaternion.Euler(0f, -135f, 0f), _metalPadMat, _darkMetalMat, new Color(0.16f, 0.90f, 1f));
            SpawnPerkPedestal(new Vector3(-5.5f, 0.25f, 4.5f), PerkKind.MedGel, "MED-GEL DISPENSER", "+65% Hull HP", 120, true, new Color(0.2f, 1f, 0.45f), -1);
            SpawnPerkPedestal(new Vector3( 5.5f, 0.25f, 4.5f), PerkKind.AmmoSupply, "AMMO REQUISITION", "Refill Full Reserve Ammo", 60, true, new Color(0.18f, 0.88f, 1.0f), -1);
            SpawnPerkPedestal(new Vector3( 0.0f, 0.25f, 7.2f), PerkKind.CompanionDrone, "WINGMAN COMBAT DRONE", "Autonomous Orbiting Companion (Max 2)", 750, true, new Color(0.18f, 0.96f, 0.86f), -1);

            // 6 Grounded Natural Multi-Boulder Cover Clusters inside Central Hub (r=18..24m, skipping N/E/W/S exits!)
            float[] hubClusterAngles = { 38f, 138f, 222f, 315f, 155f, 248f };
            for (int c = 0; c < hubClusterAngles.Length; c++)
            {
                float ca = hubClusterAngles[c] * Mathf.Deg2Rad;
                float cr = (c % 2 == 0) ? 19.5f : 23.5f;
                float cx = Mathf.Cos(ca) * cr;
                float cz = Mathf.Sin(ca) * cr;
                float cy = IdhProceduralPbr.SampleTerrainHeight(cx, cz, _sectorPositions);
                float bScale = (c % 2 == 0) ? 4.8f : 4.2f;
                IdhHighFidelityMeshes.CreateSculptedBoulder(
                    new Vector3(cx, cy - 0.85f, cz), new Vector3(bScale, bScale * 0.80f, bScale * 0.90f),
                    c * 53f, c % 4, (c % 2 == 0) ? _caveRockMat : _canyonRockMat, true);
                Vector3 sideOff = new Vector3(-Mathf.Sin(ca), 0f, Mathf.Cos(ca)) * 3.4f;
                IdhHighFidelityMeshes.CreateSculptedBoulder(
                    new Vector3(cx + sideOff.x, cy - 0.65f, cz + sideOff.z), new Vector3(2.8f, 2.3f, 2.8f),
                    c * 97f, (c + 1) % 4, _canyonRockMat, true);
                IdhHighFidelityMeshes.CreateAlienFloraCluster(
                    new Vector3(cx - sideOff.x * 0.8f, cy - 0.05f, cz - sideOff.z * 0.8f), 1.1f,
                    (c % 2 == 0) ? new Color(0.18f, 0.96f, 0.76f) : new Color(1.0f, 0.64f, 0.18f), 400 + c);
            }

            // 4 Interactive Levitating Boulder Rubble Gates sealing the 4 Hub Canyon Exits (COD Zombies progression!)
            // Each starts collapsed on the ground blocking entry; spend Shards with [E] to levitate them into floating arches!
            // 4 Hub Rubble Arches tuned to kill-path economy (~11-14 kills to breach 1st wing during Wave 2!)
            SpawnArchDebrisGate(0, "NORTH RUBBLE ARCH", "Crystal Grotto & Armory",    new Vector3(-2f, 0f, 32f),   0f, 350, new Color(0.16f, 0.94f, 1.00f));
            SpawnArchDebrisGate(1, "WEST RUBBLE ARCH",  "West Fork, Armory & Star",   new Vector3(-32f, 0f, 4f),  90f, 380, new Color(0.98f, 0.48f, 0.16f));
            SpawnArchDebrisGate(2, "SOUTH RUBBLE ARCH", "Aeon Citadel & Sanctum",     new Vector3( 4f, 0f, -32f),  0f, 420, new Color(0.22f, 0.96f, 0.58f));
            SpawnArchDebrisGate(3, "EAST RUBBLE ARCH",  "Outpost & Horizon Spire",    new Vector3(32f, 0f,  2f),  90f, 400, new Color(0.20f, 0.80f, 1.00f));

            // 6 Strategic Auto-Sentry Turret Hardpoints defending Hub & key canyon junctions!
            SpawnTurretHardpoint("HUB NORTH",     new Vector3( 7.5f, 0f,  24f));
            SpawnTurretHardpoint("HUB SOUTH",     new Vector3(-6.5f, 0f, -24f));
            SpawnTurretHardpoint("WEST FORK",     new Vector3(-69f, IdhProceduralPbr.SampleTerrainHeight(-69f, 9f, _sectorPositions), 9f));
            SpawnTurretHardpoint("NW ARMORY",     new Vector3(-84f, IdhProceduralPbr.SampleTerrainHeight(-84f, 84f, _sectorPositions), 84f));
            SpawnTurretHardpoint("SOUTH CITADEL", new Vector3(-22f, IdhProceduralPbr.SampleTerrainHeight(-22f, -92f, _sectorPositions), -92f));
            SpawnTurretHardpoint("NE OUTPOST",    new Vector3( 68f, IdhProceduralPbr.SampleTerrainHeight( 68f, 54f, _sectorPositions), 54f));

            // 4. Sector Decision Pads inside rooms & canyon junctions
            for (int i = 0; i < SectorCount; i++)
            {
                Vector3 pos = _sectorPositions[i];
                IdhHighFidelityMeshes.CreateBeveledPad("SectorPad_" + (i + 1).ToString("00"), pos, 6.4f, 0.95f, _metalPadMat, _sectorColors[i]);
                var dome = CreateSanctuaryDomeVisual(pos, SafeHouseRadius, out Renderer domeRend);
                dome.SetActive(false);
                _safeHouses.Add(new SafeHouseZone
                {
                    Name = "SECTOR " + (i + 1).ToString("00"), Center = pos, Radius = SafeHouseRadius,
                    SectorIndex = i, IntermissionOnly = false, DomeVisual = dome, DomeRenderer = domeRend
                });
            }

            // 5. Dress all 7 Outer Rooms matching the exact top-down layout!
            BuildRefinedRoomsAndCaves();

            // 6. Humming Sci-Fi Field Power Generators around Hub & outer rooms for rich spatialized world ambience!
            Vector3[] genSpots = {
                new Vector3(-13.5f, 0f, -10.5f),
                new Vector3( 13.5f, 0f, -10.5f),
                new Vector3(-54.0f, IdhProceduralPbr.SampleTerrainHeight(-54f, 64f, _sectorPositions), 64f),
                new Vector3(-99.0f, IdhProceduralPbr.SampleTerrainHeight(-99f, 84f, _sectorPositions), 84f),
                new Vector3(-18.0f, IdhProceduralPbr.SampleTerrainHeight(-18f, -108f, _sectorPositions), -108f),
                new Vector3( 84.0f, IdhProceduralPbr.SampleTerrainHeight( 84f, 54f, _sectorPositions), 54f)
            };
            Color[] genColors = {
                new Color(0.16f, 0.92f, 1.0f), new Color(1.0f, 0.68f, 0.18f),
                new Color(0.16f, 0.94f, 1.0f), new Color(0.98f, 0.48f, 0.16f),
                new Color(0.22f, 0.96f, 0.58f), new Color(0.20f, 0.80f, 1.0f)
            };
            for (int g = 0; g < genSpots.Length; g++)
            {
                var gen = IdhHighFidelityMeshes.CreateFieldPowerGenerator(genSpots[g], g * 58f, _metalPadMat, _darkMetalMat, genColors[g]);
                _fx.AttachGeneratorHumLoop(gen);
            }

            // 7. Lightweight 3D Ground Pebble & Gravel Patches across walkable floors (zero physics cost!)
            UnityEngine.Random.InitState(515);
            int pebblesPlaced = 0;
            for (int pIdx = 0; pIdx < 240 && pebblesPlaced < 120; pIdx++)
            {
                float px = UnityEngine.Random.Range(-115f, 115f);
                float pz = UnityEngine.Random.Range(-115f, 115f);
                if (IdhCanyonMapLayout.EvaluateWalkableSdf(px, pz, out _) <= -1.2f && (px * px + pz * pz) > 9f * 9f)
                {
                    float py = IdhProceduralPbr.SampleTerrainHeight(px, pz, _sectorPositions);
                    IdhHighFidelityMeshes.CreateGroundPebblePatch(new Vector3(px, py, pz), _caveRockMat, 2000 + pIdx);
                    pebblesPlaced++;
                }
            }

            // 8. Natural 3D Poly Haven rock outcrops & glowing alien flora along the sloped canyon walls (`sdf 2.5..7.5m`)!
            Color[] floraColors = {
                new Color(0.18f, 0.96f, 0.72f),
                new Color(0.16f, 0.86f, 1.00f),
                new Color(0.84f, 0.42f, 1.00f),
                new Color(1.00f, 0.68f, 0.20f)
            };
            UnityEngine.Random.InitState(42);
            int bouldersPlaced = 0;
            for (int gx = -126; gx <= 126 && bouldersPlaced < 72; gx += 14)
            {
                for (int gz = -126; gz <= 126 && bouldersPlaced < 72; gz += 14)
                {
                    float px = gx + UnityEngine.Random.Range(-4.5f, 4.5f);
                    float pz = gz + UnityEngine.Random.Range(-4.5f, 4.5f);
                    float sdf = IdhCanyonMapLayout.EvaluateWalkableSdf(px, pz, out _);
                    // Place 3D boulders strictly along the rising canyon walls to make room barriers look 100% natural!
                    if (sdf >= 2.8f && sdf <= 7.8f && UnityEngine.Random.value < 0.42f)
                    {
                        float py = IdhProceduralPbr.SampleTerrainHeight(px, pz, _sectorPositions);
                        float sz = UnityEngine.Random.Range(4.8f, 8.2f);
                        IdhHighFidelityMeshes.CreateSculptedBoulder(
                            new Vector3(px, py - sz * 0.30f, pz), new Vector3(sz, sz * 0.78f, sz * 0.92f),
                            UnityEngine.Random.Range(0f, 360f), bouldersPlaced % 4, (bouldersPlaced % 2 == 0) ? _caveRockMat : _canyonRockMat, true);
                        bouldersPlaced++;
                    }
                    // Tuck glowing alien plants right at the base of the canyon walls (`sdf -1.5..+1.8m`)!
                    else if (sdf >= -1.8f && sdf <= 1.6f && UnityEngine.Random.value < 0.48f)
                    {
                        float fy = IdhProceduralPbr.SampleTerrainHeight(px, pz, _sectorPositions);
                        IdhHighFidelityMeshes.CreateAlienFloraCluster(
                            new Vector3(px, fy - 0.05f, pz),
                            UnityEngine.Random.Range(0.85f, 1.40f),
                            floraColors[(Mathf.Abs(gx + gz)) % floraColors.Length],
                            1000 + gx * 17 + gz);
                    }
                }
            }
        }

        private void SpawnArchDebrisGate(int archIdx, string name, string leadsTo, Vector3 center, float yRotDeg, int cost, Color accent)
        {
            IdhHighFidelityMeshes.CreateLevitatingArchDebrisGate(
                center, yRotDeg, _caveRockMat, accent,
                out var nodes, out Collider blocker);
            _archGates.Add(new ArchDebrisGate
            {
                ArchIndex = archIdx,
                Name = name,
                LeadsTo = leadsTo,
                Center = center,
                Cost = cost,
                Unlocked = false,
                OpenProgress = 0f,
                Accent = accent,
                Blocker = blocker,
                Nodes = nodes
            });
        }

        private bool IsRoomUnlocked(int roomIdx)
        {
            switch (roomIdx)
            {
                case IdhCanyonMapLayout.RoomHub: return true;
                case IdhCanyonMapLayout.RoomNwGrotto: return _archUnlocked[0] || _archUnlocked[1];
                case IdhCanyonMapLayout.RoomNwArmory: return _archUnlocked[0] || _archUnlocked[1];
                case IdhCanyonMapLayout.RoomSwStar: return _archUnlocked[1] || _archUnlocked[2];
                case IdhCanyonMapLayout.RoomSouthCitadel: return _archUnlocked[1] || _archUnlocked[2];
                case IdhCanyonMapLayout.RoomSeHexVault: return _archUnlocked[2] && _wingUnlocked[2];
                case IdhCanyonMapLayout.RoomNeOutpost: return _archUnlocked[3];
                case IdhCanyonMapLayout.RoomNeSpire: return _archUnlocked[3] && _wingUnlocked[3];
                default: return true;
            }
        }

        private bool IsPositionInUnlockedZone(Vector3 worldPos)
        {
            Vector2 p = new Vector2(worldPos.x, worldPos.z);
            if (p.magnitude <= 33f) return true; // Inside Central Hub
            int bestRoom = 0;
            float bestSq = float.MaxValue;
            for (int i = 0; i < IdhCanyonMapLayout.Rooms.Length; i++)
            {
                float sq = (IdhCanyonMapLayout.Rooms[i].Center - p).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; bestRoom = i; }
            }
            return IsRoomUnlocked(bestRoom);
        }

        private bool HasHudLineOfSight(Vector3 targetPos)
        {
            if (_fpsCamera == null) return false;
            Vector3 eye = _fpsCamera.transform.position;
            Vector3 dir = targetPos - eye;
            float dist = dir.magnitude;
            if (dist < 1.5f) return true;
            if (Physics.Raycast(eye, dir / dist, out RaycastHit hit, dist - 1.2f))
            {
                // Allow looking past dynamic enemies/crystals, but block cleanly on terrain, walls, rocks, closed doors!
                if (hit.collider.GetComponentInParent<IdhEnemyUnit>() == null &&
                    hit.collider.GetComponentInParent<IdhMoveTarget>() == null)
                    return false;
            }
            return true;
        }

        private void SpawnTurretHardpoint(string name, Vector3 pos)
        {
            var pad = IdhHighFidelityMeshes.CreateBeveledPad("TurretHardpoint_" + name, pos, 2.3f, 0.85f, _darkMetalMat, new Color(0.16f, 0.90f, 1.0f));
            _turretHardpoints.Add(new TurretHardpoint
            {
                Name = name,
                Position = pos,
                Level = 0,
                BaseVisual = pad
            });
        }

        private void BuildRefinedRoomsAndCaves()
        {
            // 1. NW CIRCULAR GROTTO (-46, 56) — Crystal Cavern (OPEN via North Zig-Zag Trench!)
            var rGrotto = IdhCanyonMapLayout.Rooms[IdhCanyonMapLayout.RoomNwGrotto];
            Vector3 gPos = new Vector3(rGrotto.Center.x, rGrotto.FloorY, rGrotto.Center.y);
            var grotto = new GameObject("Room_NwCrystalGrotto");
            grotto.transform.position = gPos;
            Material cyanCrystal = IdhProceduralPbr.CreateCrystalEnergyMaterial(rGrotto.Accent);
            for (int c = 0; c < 6; c++)
            {
                float ca = (c / 6f) * Mathf.PI * 2f;
                Vector3 spirePos = new Vector3(Mathf.Cos(ca) * 12.2f, 2.2f, Mathf.Sin(ca) * 12.2f);
                var cry = new GameObject("GrottoCrystal_" + c);
                cry.transform.SetParent(grotto.transform, false);
                cry.transform.localPosition = spirePos;
                cry.transform.localScale = new Vector3(1.1f, 2.8f, 1.1f);
                cry.AddComponent<MeshFilter>().sharedMesh = IdhHighFidelityMeshes.GetFacetedCrystalMesh();
                cry.AddComponent<MeshRenderer>().sharedMaterial = cyanCrystal;
                IdhHighFidelityMeshes.CreateAlienFloraCluster(gPos + new Vector3(Mathf.Cos(ca) * 10.5f, 0f, Mathf.Sin(ca) * 10.5f), 1.3f, rGrotto.Accent, 910 + c);
            }
            AddInteriorLight(grotto.transform, new Vector3(0f, 7.5f, 0f), rGrotto.Accent, 38f, 3.8f);
            SpawnPerkPedestal(gPos + new Vector3(-7.5f, 0.2f, -4.5f), PerkKind.TurboJetpack, "TURBO JETPACK CORE", "High Lift + Fast Grapple", 320, false, rGrotto.Accent, -1);
            SpawnPerkPedestal(gPos + new Vector3( 7.5f, 0.2f, -4.5f), PerkKind.SpeedBoosters, "KINETIC SPEED BOOSTERS", "+35% Speed + Fast Dash", 300, false, new Color(1f, 0.85f, 0.2f), -1);

            // 2. NW DIAMOND FORTRESS (-92, 92) — Ironclad Armory (OPEN via NW Loop & West Fork!)
            var rArm = IdhCanyonMapLayout.Rooms[IdhCanyonMapLayout.RoomNwArmory];
            Vector3 aPos = new Vector3(rArm.Center.x, rArm.FloorY, rArm.Center.y);
            var armory = new GameObject("Room_NwDiamondArmory");
            armory.transform.position = aPos;
            for (int p = 0; p < 4; p++)
            {
                float pa = (p * 90f + 45f) * Mathf.Deg2Rad;
                CreateSolidBlock(armory.transform, "ArmoryPillar_" + p, new Vector3(Mathf.Cos(pa) * 11.5f, 4.2f, Mathf.Sin(pa) * 11.5f), new Vector3(1.4f, 8.6f, 1.4f), Vector3.zero, _darkMetalMat);
            }
            IdhHighFidelityMeshes.CreateSatelliteRelayTower(aPos + new Vector3(-11f, 0f, 11f), Quaternion.Euler(0f, 135f, 0f), _metalPadMat, _darkMetalMat, rArm.Accent);
            AddInteriorLight(armory.transform, new Vector3(0f, 8.0f, 0f), rArm.Accent, 42f, 3.8f);
            SpawnPerkPedestal(aPos + new Vector3(-9.5f, 0.2f, -2.5f), PerkKind.RapidPlasma, "RAPID PLASMA BARREL", "Twin Barrels + 2x RPM + 28-Mag", 420, false, rArm.Accent, -1);
            SpawnPerkPedestal(aPos + new Vector3( 9.5f, 0.2f, -2.5f), PerkKind.ShockwaveRounds, "SHOCKWAVE AoE LAUNCHER", "Under-Barrel AoE Blast Rounds", 580, false, new Color(0.24f, 0.72f, 1.0f), -1);
            SpawnPerkPedestal(aPos + new Vector3(-5.0f, 0.2f,  9.5f), PerkKind.AmmoSupply, "ARMORY AMMO CRATE", "Refill Full Reserve Ammo", 60, true, new Color(0.18f, 0.88f, 1.0f), -1);
            SpawnPerkPedestal(aPos + new Vector3( 5.0f, 0.2f,  9.5f), PerkKind.WeaponOverclock, "WEAPON OVERCLOCK (MK+)", "Exponential Scaling: +34% Rifle & +28% Grenade DMG", 420, true, new Color(1.0f, 0.78f, 0.20f), -1);

            // 3. SW 4-POINT STAR RELAY BASIN (-84, -56) — Open tactical combat clearing!
            var rStar = IdhCanyonMapLayout.Rooms[IdhCanyonMapLayout.RoomSwStar];
            Vector3 stPos = new Vector3(rStar.Center.x, rStar.FloorY, rStar.Center.y);
            IdhHighFidelityMeshes.CreateSatelliteRelayTower(stPos + new Vector3(-12f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f), _metalPadMat, _darkMetalMat, rStar.Accent);
            for (int k = 0; k < 4; k++)
            {
                float ka = k * 90f * Mathf.Deg2Rad;
                Vector3 bp = stPos + new Vector3(Mathf.Cos(ka) * 14f, -0.5f, Mathf.Sin(ka) * 14f);
                IdhHighFidelityMeshes.CreateSculptedBoulder(bp, new Vector3(3.8f, 3.2f, 3.8f), k * 70f, k % 4, _caveRockMat, true);
            }

            // 4. SOUTH PENTAGON CITADEL (-30, -104) — Aeon Citadel Fortified Stronghold (OPEN loop hub!)
            var rCit = IdhCanyonMapLayout.Rooms[IdhCanyonMapLayout.RoomSouthCitadel];
            Vector3 cPos = new Vector3(rCit.Center.x, rCit.FloorY, rCit.Center.y);
            var citadel = new GameObject("Room_SouthPentagonCitadel");
            citadel.transform.position = cPos;
            Material emeraldGlow = IdhProceduralPbr.CreateCrystalEnergyMaterial(rCit.Accent);
            for (int p = 0; p < 5; p++)
            {
                float pa = (p / 5f) * Mathf.PI * 2f - Mathf.PI * 0.5f;
                Vector3 pp = new Vector3(Mathf.Cos(pa) * 15.5f, 4.4f, Mathf.Sin(pa) * 15.5f);
                CreateSolidBlock(citadel.transform, "CitadelCol_" + p, pp, new Vector3(1.6f, 9.0f, 1.6f), new Vector3(0f, -pa * Mathf.Rad2Deg, 0f), _darkMetalMat);
                CreateSolidBlock(citadel.transform, "CitadelTrim_" + p, pp, new Vector3(1.8f, 5.5f, 0.25f), new Vector3(0f, -pa * Mathf.Rad2Deg, 0f), emeraldGlow);
            }
            AddInteriorLight(citadel.transform, new Vector3(0f, 8.5f, 0f), rCit.Accent, 46f, 4.0f);
            SpawnPerkPedestal(cPos + new Vector3(-9.5f, 0.2f, -6.5f), PerkKind.ShieldMatrix, "REINFORCED SHIELD MATRIX", "1.5x Max Shield + Fast Regen", 420, false, rCit.Accent, -1);
            SpawnPerkPedestal(cPos + new Vector3( 9.5f, 0.2f, -6.5f), PerkKind.MedGel, "CITADEL MED-GEL", "+65% Hull HP", 120, true, new Color(0.2f, 1f, 0.5f), -1);
            SpawnPerkPedestal(cPos + new Vector3(-7.0f, 0.2f, -12.0f), PerkKind.AmmoSupply, "CITADEL AMMO DEPOT", "Refill Full Reserve Ammo", 60, true, new Color(0.18f, 0.88f, 1.0f), -1);
            SpawnPerkPedestal(cPos + new Vector3( 7.0f, 0.2f, -12.0f), PerkKind.WeaponOverclock, "WEAPON OVERCLOCK (MK+)", "Exponential Scaling: +34% Rifle & +28% Grenade DMG", 420, true, new Color(1.0f, 0.78f, 0.20f), -1);
            SpawnPerkPedestal(cPos + new Vector3( 0.0f, 0.2f, -14.0f), PerkKind.CompanionDrone, "CITADEL WINGMAN DRONE", "Autonomous Orbiting Companion (Max 2)", 750, true, new Color(0.18f, 0.96f, 0.86f), -1);

            // 5. SE HEXAGONAL SANCTUM VAULT (+68, -46) — Dead-End Vault behind Sliding Armored Blast Door (160 Shards)!
            var rHex = IdhCanyonMapLayout.Rooms[IdhCanyonMapLayout.RoomSeHexVault];
            Vector3 hPos = new Vector3(rHex.Center.x, rHex.FloorY, rHex.Center.y);
            var sanctum = new GameObject("Room_SeHexSanctum");
            sanctum.transform.position = hPos;
            Material violetGlow = IdhProceduralPbr.CreateCrystalEnergyMaterial(rHex.Accent);
            for (int p = 0; p < 6; p++)
            {
                float pa = (p / 6f) * Mathf.PI * 2f;
                Vector3 pp = new Vector3(Mathf.Cos(pa) * 11.2f, 4.2f, Mathf.Sin(pa) * 11.2f);
                CreateSolidBlock(sanctum.transform, "HexPillar_" + p, pp, new Vector3(1.3f, 8.6f, 1.3f), new Vector3(0f, 45f, 0f), _darkMetalMat);
                CreateSolidBlock(sanctum.transform, "HexGlow_" + p, pp, new Vector3(1.5f, 5.4f, 0.22f), new Vector3(0f, 45f, 0f), violetGlow);
            }
            AddInteriorLight(sanctum.transform, new Vector3(0f, 7.6f, 0f), rHex.Accent, 38f, 4.0f);
            // Sliding Armored Blast Door cleanly perpendicular across Corridor 7 ((36,-64)->(68,-46), yaw = +60.6 deg!)
            Vector3 hexDoorPos = new Vector3(50f, IdhProceduralPbr.SampleTerrainHeight(50f, -56f, _sectorPositions) + 4.4f, -56f);
            CreateWingUnlockGate(2, rHex.DisplayName, 550, hexDoorPos, new Vector3(14.8f, 9.4f, 0.8f), 60.6f);
            SpawnPerkPedestal(hPos + new Vector3(4.5f, 0.2f, 4.5f), PerkKind.WeaponOverclock, "SANCTUM OVERCLOCK (MK+)", "Exponential Scaling: +34% Rifle & +28% Grenade DMG", 420, true, new Color(1.0f, 0.78f, 0.20f), 2);
            SpawnPerkPedestal(hPos + new Vector3(4.5f, 0.2f, -4.5f), PerkKind.MedGel, "SANCTUM MED-GEL", "+65% Hull HP", 120, true, new Color(0.2f, 1f, 0.5f), 2);

            // 6. NE DIAMOND OUTPOST (+76, +62) — Forward Recon Platform (OPEN via East S-Curve Canyon!)
            var rOut = IdhCanyonMapLayout.Rooms[IdhCanyonMapLayout.RoomNeOutpost];
            Vector3 oPos = new Vector3(rOut.Center.x, rOut.FloorY, rOut.Center.y);
            IdhHighFidelityMeshes.CreateSatelliteRelayTower(oPos + new Vector3(-9.5f, 0f, 8.5f), Quaternion.Euler(0f, -135f, 0f), _metalPadMat, _darkMetalMat, rOut.Accent);
            SpawnPerkPedestal(oPos + new Vector3( 8.5f, 0.2f, -6.5f), PerkKind.AmmoSupply, "OUTPOST AMMO CACHE", "Refill Full Reserve Ammo", 60, true, new Color(0.18f, 0.88f, 1.0f), -1);

            // 7. FAR-NE HORIZON SPIRE (+110, +98) — High-Value Overlook Vault behind Sliding Armored Blast Door (650 Shards)!
            var rSpire = IdhCanyonMapLayout.Rooms[IdhCanyonMapLayout.RoomNeSpire];
            Vector3 spPos = new Vector3(rSpire.Center.x, rSpire.FloorY, rSpire.Center.y);
            var spire = new GameObject("Room_NeHorizonSpire");
            spire.transform.position = spPos;
            AddInteriorLight(spire.transform, new Vector3(0f, 7.2f, 0f), rSpire.Accent, 36f, 4.0f);
            // Sliding Armored Blast Door cleanly perpendicular across Corridor 9 ((76,62)->(110,98), yaw = +43.4 deg!)
            Vector3 spireDoorPos = new Vector3(94f, IdhProceduralPbr.SampleTerrainHeight(94f, 81f, _sectorPositions) + 4.4f, 81f);
            CreateWingUnlockGate(3, rSpire.DisplayName, 650, spireDoorPos, new Vector3(14.8f, 9.4f, 0.8f), 43.4f);
            SpawnPerkPedestal(spPos + new Vector3(3.5f, 0.2f, 3.5f), PerkKind.ApexDamageRelic, "APEX OVERCLOCK RELIC", "Gold Overclock Fins + 2x Damage", 680, false, new Color(1f, 0.65f, 0.16f), 3);
        }

        private void CreateWingUnlockGate(int wingIndex, string wingName, int cost, Vector3 pos, Vector3 scale, float yRotOverride = -999f)
        {
            bool facesX = scale.z > scale.x;
            float width = facesX ? scale.z : scale.x;
            float height = scale.y;
            float yRot = yRotOverride > -900f ? yRotOverride : (facesX ? 90f : 0f);

            var doorGo = IdhHighFidelityMeshes.CreateArmoredBlastDoor(
                pos, yRot, width, height, _metalPadMat, _darkMetalMat, _caveRockMat,
                out Transform leftLeaf, out Transform rightLeaf, out Renderer[] lockBars);
            doorGo.name = "BlastDoor_" + wingName;

            var gateComp = doorGo.AddComponent<IdhWingGate>();
            gateComp.WingIndex = wingIndex;
            gateComp.WingName = wingName;
            gateComp.UnlockCost = cost;
            gateComp.BarrierVisual = doorGo;
            gateComp.LeftLeaf = leftLeaf;
            gateComp.RightLeaf = rightLeaf;
            gateComp.LeftClosedLocal = leftLeaf.localPosition;
            gateComp.RightClosedLocal = rightLeaf.localPosition;
            gateComp.SlideDistance = width * 0.46f;
            gateComp.LockBars = lockBars;
            _wingGates.Add(gateComp);
        }

        private void AddInteriorLight(Transform parent, Vector3 localPos, Color color, float range, float intensity)
        {
            var lgo = new GameObject("InteriorLight");
            lgo.transform.SetParent(parent, false);
            lgo.transform.localPosition = localPos;
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
        }

        private void AddWingLandmarkBeam(Vector3 pos, Color color)
        {
            // Sleek compact roof beacon crystal (NO giant 50m vertical cylinder poking into the sky!)
            var beacon = new GameObject("WingRoofBeacon");
            beacon.transform.position = pos;
            beacon.transform.localScale = new Vector3(1.1f, 2.2f, 1.1f);
            beacon.AddComponent<MeshFilter>().sharedMesh = IdhHighFidelityMeshes.GetFacetedCrystalMesh();
            beacon.AddComponent<MeshRenderer>().sharedMaterial = IdhProceduralPbr.CreateCrystalEnergyMaterial(color);
        }

        private void SpawnPerkPedestal(Vector3 pos, PerkKind perk, string title, string desc, int cost, bool repeatable, Color color, int wingIndex)
        {
            var root = new GameObject("PerkPedestal_" + perk);
            root.transform.position = pos;
            var visual = IdhHighFidelityMeshes.CreatePerkPedestalVisual(perk, color, _metalPadMat, _darkMetalMat, out GameObject holo);
            visual.transform.SetParent(root.transform, false);

            var ped = root.AddComponent<IdhPerkPedestal>();
            ped.Perk = perk;
            ped.Title = title;
            ped.Description = desc;
            ped.Cost = cost;
            ped.Repeatable = repeatable;
            ped.HoloVisual = holo;
            ped.WingIndex = wingIndex;
            _pedestals.Add(ped);
        }

        private GameObject CreateSanctuaryDomeVisual(Vector3 center, float radius, out Renderer domeRenderer)
        {
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DestroyImmediate(dome.GetComponent<Collider>());
            dome.name = "SafeHouseSanctuaryDome";
            dome.transform.position = center;
            dome.transform.localScale = Vector3.one * (radius * 2f);
            var mr = dome.GetComponent<MeshRenderer>();
            mr.sharedMaterial = _sanctuaryDomeMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            domeRenderer = mr;
            return dome;
        }

        private static bool TooCloseToAnyWing(float x, float z)
        {
            for (int w = 0; w < IdhProceduralPbr.WingPositions.Length; w++)
            {
                float dx = x - IdhProceduralPbr.WingPositions[w].x;
                float dz = z - IdhProceduralPbr.WingPositions[w].z;
                if (dx * dx + dz * dz < 28f * 28f) return true;
            }
            return false;
        }

        private void BuildFirstPersonRig()
        {
            var rig = new GameObject("PlayerFPS");
            float hubY = IdhProceduralPbr.SampleTerrainHeight(0f, 0f, _sectorPositions);
            rig.transform.position = new Vector3(0f, hubY + 1.15f, 0f);
            _playerRoot = rig.transform;

            _cc = rig.AddComponent<CharacterController>();
            _cc.height = 1.8f;
            _cc.radius = 0.45f;
            _cc.center = Vector3.zero;
            _cc.stepOffset = 0.70f;
            _cc.slopeLimit = 55f;

            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }
            cam.transform.SetParent(_playerRoot, false);
            cam.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            cam.fieldOfView = _baseFov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 2200f;
            _fpsCamera = cam;

            _gunHipPos = new Vector3(0.24f, -0.22f, 0.44f);
            // Places the hollow see-through scope ring (Z=+0.10m) squarely at 0.28m straight ahead of your eye (X=0, Y=0)!
            _gunAdsPos = new Vector3(0.00f, -IdhSciFiRifleRig.SightCenterLocalY, 0.18f);

            _rifle = IdhSciFiRifleRig.Build(cam.transform, _metalPadMat, _darkMetalMat);
            _rifle.transform.localPosition = _gunHipPos;
        }

        // ==================== ENEMIES, GROUND BOSS & IMPACT BOMBS ====================

        private void SpawnEnemyUnit(EnemyKind kind, Vector3 anchor, SwarmPersonality personality)
        {
            // Multiple simultaneous bosses allowed on high waves!
            Color accent = personality == SwarmPersonality.BlinkyPursuer ? new Color(0.98f, 0.22f, 0.22f)
                : (personality == SwarmPersonality.PinkyAmbusher ? new Color(0.98f, 0.36f, 0.84f)
                : (personality == SwarmPersonality.InkyFlanker ? new Color(0.14f, 0.88f, 0.98f)
                : new Color(0.98f, 0.68f, 0.16f)));
            if (kind == EnemyKind.SectorBoss) accent = new Color(1.0f, 0.16f, 0.42f);
            if (kind == EnemyKind.GroundBossColossus) accent = new Color(1.0f, 0.42f, 0.10f);
            if (kind == EnemyKind.GroundJuggernaut) accent = new Color(1.0f, 0.54f, 0.12f);

            float waveHpMult = 1f + (_waveNumber - 1) * 0.26f;
            // Economy-calibrated Boss HP Checkpoint Scaling:
            //  Wave 5 Ground Goliath (~2,100 cum Shards -> MK2 + Rapid/Shockwave ~18-26 DPS, vs unupgraded MK1 ~4.5 DPS!)
            //    => 520 HP: lethal wall if unupgraded (~115s = obliterated!), tense 22-35s fight if properly geared!
            //  Wave 8 Aerial Sovereign => 520 * 1.17^3 = 833 HP (~28-40s aerial duel!)
            //  Wave 10+ Bosses compound 1.17x per wave into endless late-game!
            float bossWaveScale = Mathf.Pow(1.17f, Mathf.Max(0, _waveNumber - 5));
            float hitRadius;
            float hitCenterY;
            int baseHp;

            switch (kind)
            {
                case EnemyKind.GroundScout: hitRadius = 1.15f; hitCenterY = 0.95f; baseHp = Mathf.RoundToInt(3 * waveHpMult); break;
                case EnemyKind.GroundRobot: hitRadius = 1.45f; hitCenterY = 1.35f; baseHp = Mathf.RoundToInt(5 * waveHpMult); break;
                case EnemyKind.GroundJuggernaut: hitRadius = 1.32f; hitCenterY = 1.95f; baseHp = Mathf.RoundToInt((_waveNumber < 6 ? 9 : 13) * waveHpMult); break;
                case EnemyKind.MiniBossGunship: hitRadius = 2.4f; hitCenterY = 0f; baseHp = Mathf.RoundToInt(15 * waveHpMult); break;
                case EnemyKind.SectorBoss: hitRadius = 4.2f; hitCenterY = 0f; baseHp = Mathf.RoundToInt(520f * bossWaveScale); break;
                case EnemyKind.GroundBossColossus: hitRadius = 4.0f; hitCenterY = 4.0f; baseHp = Mathf.RoundToInt(520f * bossWaveScale); break;
                default: hitRadius = 1.35f; hitCenterY = 0f; baseHp = Mathf.RoundToInt(3 * waveHpMult); break;
            }

            var go = IdhHighFidelityMeshes.BuildHighFidelityEnemy(kind, accent, _metalPadMat, _darkMetalMat, out Transform partA, out Transform partB);
            go.name = "Enemy_" + kind + "_" + personality;

            // Wave 4 introduces Unshielded Armored Heavies; Wave 6+ deploys Energy Riot Shields!
            if (kind == EnemyKind.GroundJuggernaut && _waveNumber < 6)
            {
                var shieldComp = go.GetComponentInChildren<IdhEnemyShieldCollider>();
                if (shieldComp != null) shieldComp.gameObject.SetActive(false);
            }

            var col = go.AddComponent<SphereCollider>();
            col.radius = hitRadius;
            col.center = new Vector3(0f, hitCenterY, 0f);

            var unit = go.AddComponent<IdhEnemyUnit>();
            unit.Kind = kind;
            unit.Personality = personality;
            unit.BossMode = BossAttackMode.HunterSniper;
            unit.AnchorPos = anchor;
            unit.AnimPartA = partA;
            unit.AnimPartB = partB;
            unit.FlankSign = UnityEngine.Random.value > 0.5f ? 1f : -1f;
            unit.OrbitRadius = anchor == Vector3.zero ? UnityEngine.Random.Range(24f, 40f) : UnityEngine.Random.Range(14f, 20f);
            unit.OrbitSpeed = UnityEngine.Random.Range(0.45f, 0.85f) * unit.FlankSign;
            unit.Phase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            unit.HoverHeight = kind == EnemyKind.SectorBoss ? 14.5f : (kind == EnemyKind.MiniBossGunship ? 10.5f : UnityEngine.Random.Range(6.0f, 10.2f));
            unit.NextDiveTime = Time.time + UnityEngine.Random.Range(5.5f, 10.5f);
            unit.MaxHp = baseHp;
            unit.Hp = baseHp;
            unit.NextFireTime = Time.time + UnityEngine.Random.Range(1.6f, 3.2f);
            unit.NextTeleportTime = Time.time + 5f;
            unit.NextVocalTime = Time.time + UnityEngine.Random.Range(3f, 9f);
            unit.LastProgressCheckAt = Time.time + 4.0f;

            if (kind == EnemyKind.SectorBoss)
            {
                var sightGo = new GameObject("BossLaserSight");
                sightGo.transform.SetParent(go.transform, false);
                var lr = sightGo.AddComponent<LineRenderer>();
                lr.positionCount = 2;
                lr.startWidth = 0.14f;
                lr.endWidth = 0.06f;
                lr.material = new Material(Shader.Find("Sprites/Default"));
                lr.startColor = new Color(1f, 0.15f, 0.25f, 0.85f);
                lr.endColor = new Color(1f, 0.5f, 0.15f, 0.85f);
                lr.enabled = false;
                unit.SniperSightLine = lr;
            }

            Vector3 spawnPos = new Vector3(anchor.x + Mathf.Cos(unit.Phase) * unit.OrbitRadius, 0f, anchor.z + Mathf.Sin(unit.Phase) * unit.OrbitRadius);
            if (anchor == Vector3.zero)
            {
                // Spawn ONLY in Central Hub + unlocked rooms (never trapped behind collapsed rubble gates or locked blast doors!)
                var unlockedRooms = new List<int>();
                for (int r = 0; r < IdhCanyonMapLayout.Rooms.Length; r++)
                    if (IsRoomUnlocked(r)) unlockedRooms.Add(r);
                int pickIdx = unlockedRooms[UnityEngine.Random.Range(0, unlockedRooms.Count)];
                var rm = IdhCanyonMapLayout.Rooms[pickIdx];
                Vector2 jitter = UnityEngine.Random.insideUnitCircle * Mathf.Max(6f, rm.Radius * 0.65f);
                Vector2 p2 = IdhCanyonMapLayout.ClampToWalkableNetwork(rm.Center + jitter);
                spawnPos = new Vector3(p2.x, 0f, p2.y);
            }
            else
            {
                Vector2 p2 = IdhCanyonMapLayout.ClampToWalkableNetwork(new Vector2(spawnPos.x, spawnPos.z));
                spawnPos = new Vector3(p2.x, 0f, p2.y);
            }
            spawnPos = EnforceSafeHouseRepulsion(spawnPos);
            spawnPos.y = unit.IsGroundUnit()
                ? IdhProceduralPbr.SampleTerrainHeight(spawnPos.x, spawnPos.z, _sectorPositions)
                : unit.HoverHeight;
            go.transform.position = spawnPos;
            unit.LastProgressPos = spawnPos;

            if (!unit.IsGroundUnit())
                _fx.AttachDroneTurbineLoop(go, unit.IsBoss() || kind == EnemyKind.MiniBossGunship);
            if (unit.IsBoss())
                _fx.PlayBossArrivalMusic();

            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                unit.Renderers.Add(r);
                unit.OriginalColors.Add(r.material.color);
            }
            _enemies.Add(unit);
        }

        private IdhEnemyUnit GetActiveBoss(out int totalBosses)
        {
            totalBosses = 0;
            IdhEnemyUnit closest = null;
            float bestDist = float.MaxValue;
            foreach (var e in _enemies)
            {
                if (e != null && e.IsBoss())
                {
                    totalBosses++;
                    float d = _playerRoot != null ? Vector3.Distance(_playerRoot.position, e.transform.position) : 0f;
                    if (d < bestDist) { bestDist = d; closest = e; }
                }
            }
            return closest;
        }

        private void SpawnAmmoDrop(Vector3 worldPos, int amount)
        {
            float groundY = IdhProceduralPbr.SampleTerrainHeight(worldPos.x, worldPos.z, _sectorPositions) + 0.65f;
            Vector3 dropPos = new Vector3(worldPos.x, groundY, worldPos.z);

            var root = IdhHighFidelityMeshes.CreateAmmoCanisterPickupVisual(_darkMetalMat, new Color(0.18f, 0.92f, 1.0f));
            root.transform.position = dropPos;
            _fx.AttachPickupHumLoop(root, 1.0f);

            _ammoDrops.Add(new AmmoDropPickup
            {
                Go = root,
                Position = dropPos,
                Amount = amount,
                ExpireAt = Time.time + 45f
            });
        }

        private void SpawnSyphonOrb(Vector3 worldPos)
        {
            float groundY = IdhProceduralPbr.SampleTerrainHeight(worldPos.x, worldPos.z, _sectorPositions) + 0.85f;
            Vector3 orbPos = new Vector3(worldPos.x, groundY, worldPos.z);
            var go = IdhHighFidelityMeshes.CreateSyphonHealthOrbVisual(new Color(0.20f, 0.96f, 0.58f));
            go.transform.position = orbPos;
            _fx.AttachPickupHumLoop(go, 1.25f);
            _syphonOrbs.Add(new SyphonOrbPickup { Go = go, Position = orbPos, ExpireAt = Time.time + 32f });
        }

        private void UpdateSyphonOrbs()
        {
            float t = Time.time;
            float dt = Time.deltaTime;
            for (int i = _syphonOrbs.Count - 1; i >= 0; i--)
            {
                var o = _syphonOrbs[i];
                if (o.Go == null || t >= o.ExpireAt)
                {
                    if (o.Go != null) Destroy(o.Go);
                    _syphonOrbs.RemoveAt(i);
                    continue;
                }
                Vector3 toPlayer = (_playerRoot.position + Vector3.up * 0.4f) - o.Position;
                float dist = toPlayer.magnitude;
                if (dist < 8.5f)
                    o.Position += toPlayer.normalized * (16f * dt);

                o.Go.transform.Rotate(Vector3.up, 150f * dt, Space.World);
                o.Go.transform.position = o.Position + Vector3.up * (Mathf.Sin(t * 4.5f + i) * 0.14f);

                if (dist < 2.6f)
                {
                    _shieldHp = Mathf.Min(MaxShield(), _shieldHp + 30f);
                    _hullHp = Mathf.Min(MaxHull(), _hullHp + 18f);
                    _fx.PlayPowerup();
                    _fx.SpawnShatterBurst(o.Position, new Color(0.20f, 0.96f, 0.58f), 6);
                    Destroy(o.Go);
                    _syphonOrbs.RemoveAt(i);
                }
            }
        }

        private void SpawnScrapPartDrop(Vector3 worldPos, int amount)
        {
            float groundY = IdhProceduralPbr.SampleTerrainHeight(worldPos.x, worldPos.z, _sectorPositions) + 0.72f;
            Vector3 dropPos = new Vector3(worldPos.x, groundY, worldPos.z);
            var go = IdhHighFidelityMeshes.CreateScrapPartPickupVisual(_metalPadMat, new Color(1.0f, 0.62f, 0.16f));
            go.transform.position = dropPos;
            _fx.AttachPickupHumLoop(go, 0.85f);
            _scrapPartDrops.Add(new ScrapPartPickup { Go = go, Position = dropPos, Amount = amount, ExpireAt = Time.time + 50f });
        }

        private void UpdateScrapPartDrops()
        {
            float t = Time.time;
            float dt = Time.deltaTime;
            for (int i = _scrapPartDrops.Count - 1; i >= 0; i--)
            {
                var sp = _scrapPartDrops[i];
                if (sp.Go == null || t >= sp.ExpireAt)
                {
                    if (sp.Go != null) Destroy(sp.Go);
                    _scrapPartDrops.RemoveAt(i);
                    continue;
                }
                Vector3 toPlayer = (_playerRoot.position + Vector3.up * 0.4f) - sp.Position;
                float dist = toPlayer.magnitude;
                if (dist < 7.5f) sp.Position += toPlayer.normalized * (15f * dt);

                sp.Go.transform.Rotate(Vector3.up, 125f * dt, Space.World);
                sp.Go.transform.position = sp.Position + Vector3.up * (Mathf.Sin(t * 3.8f + i) * 0.15f);

                if (dist < 2.6f)
                {
                    _scrapParts += sp.Amount;
                    _fx.PlayPowerup();
                    _fx.SpawnShatterBurst(sp.Position, new Color(1.0f, 0.62f, 0.16f), 6);
                    PushFeed("+" + sp.Amount + " SCRAP PARTS (Total " + _scrapParts + " · Repair/Rebuild Turrets)");
                    Destroy(sp.Go);
                    _scrapPartDrops.RemoveAt(i);
                }
            }
        }

        private void UpdateAmmoDrops()
        {
            float t = Time.time;
            for (int i = _ammoDrops.Count - 1; i >= 0; i--)
            {
                var d = _ammoDrops[i];
                if (d.Go == null || t >= d.ExpireAt)
                {
                    if (d.Go != null) Destroy(d.Go);
                    _ammoDrops.RemoveAt(i);
                    continue;
                }

                d.Go.transform.Rotate(Vector3.up, 110f * Time.deltaTime, Space.World);
                d.Go.transform.position = d.Position + Vector3.up * (Mathf.Sin(t * 3.5f + i) * 0.16f);

                float dist = Vector3.Distance(_playerRoot.position, d.Position);
                if (dist < 3.4f && _reserveAmmo < MaxReserveAmmo())
                {
                    int added = Mathf.Min(d.Amount, MaxReserveAmmo() - _reserveAmmo);
                    _reserveAmmo += added;
                    _fx.PlayPowerup();
                    _fx.SpawnShatterBurst(d.Position, new Color(0.18f, 0.92f, 1.0f), 6);
                    PushFeed("+" + added + " AMMO");
                    Destroy(d.Go);
                    _ammoDrops.RemoveAt(i);
                }
            }
        }

        private bool TryConsumeEnemyFireToken(float now)
        {
            while (_enemyFireTokens.Count > 0 && now - _enemyFireTokens.Peek() > 0.55f)
                _enemyFireTokens.Dequeue();
            // Attack Token Limiter (Halo / DOOM Eternal pattern): keeps 24-enemy waves readable & dodgeable!
            int maxSimultaneousShooters = 3 + Mathf.Min(3, _waveNumber / 4);
            if (_enemyFireTokens.Count >= maxSimultaneousShooters) return false;
            _enemyFireTokens.Enqueue(now);
            return true;
        }

        private void UpdateEnemiesAndProjectiles()
        {
            float t = Time.time;
            float dt = Time.deltaTime;
            bool playerSafe = IsPlayerInSafeHouse();

            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                var u = _enemies[i];
                if (u == null) { _enemies.RemoveAt(i); continue; }

                // COD-Zombies Distance / Stuck Relocation Leash:
                // Keeps the EXACT same enemy (same Kind, HP, Phase) near the action if you outrun them across the map!
                float distToPlayer = Vector3.Distance(u.transform.position, _playerRoot.position);
                bool tooFar = distToPlayer > (u.IsBoss() ? 92f : 72f);
                bool stuckFar = false;
                if (t >= u.LastProgressCheckAt)
                {
                    if (distToPlayer > 38f && Vector3.Distance(u.transform.position, u.LastProgressPos) < 2.2f)
                        stuckFar = true;
                    u.LastProgressPos = u.transform.position;
                    u.LastProgressCheckAt = t + 4.5f;
                }
                if (tooFar || stuckFar)
                {
                    Vector2 pXZ = new Vector2(_playerRoot.position.x, _playerRoot.position.z);
                    Vector2 fXZ = new Vector2(_playerRoot.forward.x, _playerRoot.forward.z).normalized;
                    Vector2 reloc = IdhCanyonMapLayout.FindSmartRelocationSpot(pXZ, fXZ);
                    Vector3 newP = new Vector3(reloc.x, 0f, reloc.y);
                    // Never relocate an enemy behind a still-sealed rubble arch or locked vault door!
                    if (!IsPositionInUnlockedZone(newP))
                    {
                        Vector2 behind = pXZ - fXZ * 22f + UnityEngine.Random.insideUnitCircle * 6f;
                        Vector2 clamped = IdhCanyonMapLayout.ClampToWalkableNetwork(behind);
                        newP = new Vector3(clamped.x, 0f, clamped.y);
                    }
                    newP = EnforceSafeHouseRepulsion(newP);
                    newP.y = u.IsGroundUnit()
                        ? IdhProceduralPbr.SampleTerrainHeight(newP.x, newP.z, _sectorPositions)
                        : u.HoverHeight;
                    u.transform.position = newP;
                    u.LastProgressPos = newP;
                }

                // Periodic boss siren & close spaceship flyby WHOOSHES!
                if (t >= u.NextVocalTime)
                {
                    u.NextVocalTime = t + UnityEngine.Random.Range(u.IsBoss() ? 7.5f : 5.5f, 13.0f);
                    if (u.IsBoss() && distToPlayer < 75f)
                        _fx.PlayEnemyVocalAt(u.transform.position, true);
                    else if (!u.IsGroundUnit() && distToPlayer < 24f)
                        _fx.PlaySpaceshipFlybyAt(u.transform.position);
                }

                if (u.Kind == EnemyKind.SectorBoss)
                {
                    UpdateAerialBossBehavior(u, t, playerSafe);
                    if (u.AnimPartA != null) u.AnimPartA.Rotate(Vector3.up, (50f + u.BossPhase * 35f) * dt, Space.Self);
                }
                else if (u.Kind == EnemyKind.GroundBossColossus)
                {
                    UpdateGroundBossBehavior(u, t, playerSafe);
                }
                else
                {
                    Vector3 goalXZ = IdhEnemyBehavior.ComputeSwarmGoal(u, _playerRoot.position, _velocity, _sectorPositions);
                    float baseSpd = u.Kind == EnemyKind.GroundScout ? 10.2f
                        : (u.Kind == EnemyKind.GroundJuggernaut ? 4.4f
                        : (u.Kind == EnemyKind.GroundRobot ? 6.5f
                        : (u.Kind == EnemyKind.MiniBossGunship ? 9.5f : 11.5f)));
                    float speed = baseSpd * (1f + (_waveNumber - 1) * 0.08f);

                    Vector3 cur = u.transform.position;
                    Vector3 nextPos;

                    // Aerial Drone Dive-Bomb Run (telegraphed fast swoop when within 14..28m!)
                    if (u.Kind == EnemyKind.AirStriker && u.IsDiving)
                    {
                        Vector3 toDive = u.DiveTarget - cur;
                        nextPos = cur + (toDive.sqrMagnitude > 0.04f ? toDive.normalized * (24f * dt) : Vector3.zero);
                        if (toDive.magnitude < 2.2f || t >= u.DiveEndsAt)
                        {
                            u.IsDiving = false;
                            u.NextDiveTime = t + UnityEngine.Random.Range(8.5f, 13.5f);
                            _fx.SpawnShockwave(cur, new Color(1.0f, 0.45f, 0.12f), 5.5f);
                            _fx.SpawnShatterBurst(cur, new Color(1.0f, 0.55f, 0.18f), 14);
                            if (!playerSafe && Vector3.Distance(cur, _playerRoot.position) < 5.2f)
                            {
                                DamagePlayer(16);
                                _cameraShake = Mathf.Max(_cameraShake, 0.42f);
                            }
                        }
                    }
                    else
                    {
                        float targetY = u.IsGroundUnit()
                            ? IdhProceduralPbr.SampleTerrainHeight(goalXZ.x, goalXZ.z, _sectorPositions)
                            : u.HoverHeight + Mathf.Sin(t * 2.5f + u.Phase) * 1.4f;

                        Vector3 desired = new Vector3(goalXZ.x, targetY, goalXZ.z);
                        Vector3 delta = desired - cur;
                        nextPos = delta.magnitude > 0.5f
                            ? cur + delta.normalized * Mathf.Min(delta.magnitude, speed * dt)
                            : cur;
                    }

                    nextPos = EnforceSafeHouseRepulsion(nextPos);
                    if (u.IsGroundUnit())
                    {
                        // Smooth millimeter SDF wall-sliding (NEVER teleports enemies back 5ft!)
                        Vector2 e2 = new Vector2(nextPos.x, nextPos.z);
                        IdhCanyonMapLayout.SmoothSlideInsideCanyon(ref e2, 1.4f, out _, out _);
                        nextPos.x = e2.x;
                        nextPos.z = e2.y;
                        nextPos.y = IdhProceduralPbr.SampleTerrainHeight(nextPos.x, nextPos.z, _sectorPositions);
                        float strideFreq = u.Kind == EnemyKind.GroundScout ? 14f : (u.Kind == EnemyKind.GroundJuggernaut ? 5.5f : 8.5f);
                        float walkCycle = Mathf.Sin(t * strideFreq + u.Phase) * (u.Kind == EnemyKind.GroundScout ? 18f : 24f);
                        if (u.AnimPartA != null) u.AnimPartA.localRotation = Quaternion.Euler(walkCycle, 0f, 0f);
                        if (u.AnimPartB != null) u.AnimPartB.localRotation = Quaternion.Euler(-walkCycle, 0f, 0f);
                    }
                    else if (u.Kind == EnemyKind.MiniBossGunship && u.AnimPartA != null)
                    {
                        u.AnimPartA.Rotate(Vector3.up, 220f * dt, Space.Self);
                    }

                    u.transform.position = nextPos;

                    Vector3 look = (u.IsDiving ? u.DiveTarget : _playerRoot.position) - u.transform.position;
                    if (u.IsGroundUnit()) look.y = 0f;
                    if (look.sqrMagnitude > 0.01f)
                        u.transform.rotation = Quaternion.Slerp(u.transform.rotation, Quaternion.LookRotation(look.normalized), 8f * dt);

                    float dist = Vector3.Distance(u.transform.position, _playerRoot.position);
                    // 1. Close-Range Ground Robot / Stalker / Juggernaut MELEE Attack!
                    float meleeReach = u.Kind == EnemyKind.GroundJuggernaut ? 4.8f : 3.9f;
                    if (!playerSafe && u.IsGroundUnit() && dist < meleeReach && t >= u.NextMeleeTime)
                    {
                        u.NextMeleeTime = t + (u.Kind == EnemyKind.GroundScout ? 1.25f : 1.65f);
                        u.NextFireTime = Mathf.Max(u.NextFireTime, t + 0.75f);
                        int meleeDmg = u.Kind == EnemyKind.GroundJuggernaut ? 24 : (u.Kind == EnemyKind.GroundRobot ? 16 : 13);
                        Vector3 strikePt = Vector3.Lerp(u.transform.position + Vector3.up * 1.2f, _playerRoot.position, 0.55f);
                        _fx.PlayEnemyMeleeAt(strikePt);
                        _fx.SpawnShatterBurst(strikePt, new Color(1.0f, 0.36f, 0.14f), 12);
                        DamagePlayer(meleeDmg);
                        Vector3 knockDir = (_playerRoot.position - u.transform.position);
                        knockDir.y = 0f;
                        if (knockDir.sqrMagnitude > 0.01f) _velocity += knockDir.normalized * 7.5f;
                    }
                    // 2. Aerial Drone Close/Mid-Range DIVE-BOMB Initiation!
                    else if (!playerSafe && u.Kind == EnemyKind.AirStriker && !u.IsDiving && dist > 13f && dist < 29f && t >= u.NextDiveTime)
                    {
                        u.IsDiving = true;
                        u.DiveTarget = _playerRoot.position + new Vector3(0f, 0.6f, 0f);
                        u.DiveEndsAt = t + 1.45f;
                        u.FlashUntil = t + 0.45f;
                        foreach (var r in u.Renderers) if (r != null) r.material.color = new Color(1.0f, 0.42f, 0.10f);
                        _fx.PlayDroneDiveScreamAt(u.transform.position);
                    }
                    // 3. Ranged Laser / Mortar Attack
                    else if (!playerSafe && !u.IsDiving && dist < 58f && t >= u.NextFireTime)
                    {
                        if (TryConsumeEnemyFireToken(t))
                        {
                            float baseCd = u.Kind == EnemyKind.GroundScout ? 1.85f
                                : (u.Kind == EnemyKind.MiniBossGunship ? 2.2f
                                : (u.Kind == EnemyKind.GroundJuggernaut ? 2.9f : 2.6f));
                            u.NextFireTime = t + Mathf.Max(0.85f, baseCd / (1f + (_waveNumber - 1) * 0.08f)) + UnityEngine.Random.Range(0f, 0.5f);
                            FireSwarmAttack(u);
                        }
                        else
                        {
                            u.NextFireTime = t + 0.28f; // Wait briefly for an open Attack Token
                        }
                    }
                }

                if (u.IsBoss())
                    u.transform.position = EnforceSafeHouseRepulsion(u.transform.position);

                if (t < u.InvulnerableUntil)
                {
                    foreach (var r in u.Renderers) if (r != null) r.material.color = new Color(1f, 0.85f, 0.2f);
                }
                else if (u.FlashUntil > 0f && t >= u.FlashUntil)
                {
                    u.FlashUntil = 0f;
                    for (int rIdx = 0; rIdx < u.Renderers.Count; rIdx++)
                        if (u.Renderers[rIdx] != null) u.Renderers[rIdx].material.color = u.OriginalColors[rIdx];
                }
            }

            // Advance enemy plasma bolts & impact-exploding carpet bombs / mortar shells!
            for (int i = _enemyProjectiles.Count - 1; i >= 0; i--)
            {
                var p = _enemyProjectiles[i];
                if (t >= p.ExpireAt || p.Go == null)
                {
                    if (p.Go != null) Destroy(p.Go);
                    _enemyProjectiles.RemoveAt(i);
                    continue;
                }

                Vector3 prevPos = p.Go.transform.position;
                if (p.IsImpactBomb)
                {
                    p.Velocity += Vector3.down * 18.5f * dt;
                    if (p.Velocity.sqrMagnitude > 0.2f)
                        p.Go.transform.rotation = Quaternion.LookRotation(p.Velocity.normalized) * Quaternion.Euler(-90f, 0f, 0f);
                    if (t >= p.NextTrailSparkAt)
                    {
                        p.NextTrailSparkAt = t + 0.07f;
                        _fx.SpawnShatterBurst(prevPos, new Color(1f, 0.45f, 0.12f), 2);
                    }
                }

                Vector3 nextPos = prevPos + p.Velocity * dt;

                if (IsPointInsideAnySafeHouse(nextPos))
                {
                    _fx.SpawnShatterBurst(nextPos, new Color(0.18f, 0.92f, 1f), 6);
                    Destroy(p.Go);
                    _enemyProjectiles.RemoveAt(i);
                    continue;
                }

                bool impacted = false;
                Vector3 impactPt = nextPos;

                if (p.IsImpactBomb)
                {
                    float floorY = IdhProceduralPbr.SampleTerrainHeight(nextPos.x, nextPos.z, _sectorPositions) + 0.35f;
                    if (nextPos.y <= floorY)
                    {
                        impacted = true;
                        impactPt = new Vector3(nextPos.x, floorY, nextPos.z);
                    }
                }

                if (!impacted && Physics.Linecast(prevPos, nextPos, out RaycastHit coverHit))
                {
                    if (coverHit.collider.GetComponentInParent<IdhEnemyUnit>() == null)
                    {
                        impacted = true;
                        impactPt = coverHit.point;
                    }
                }

                float playerDist = Vector3.Distance(nextPos, _playerRoot.position + Vector3.up * 0.35f);
                if (!impacted && playerDist < 1.35f)
                {
                    impacted = true;
                    impactPt = nextPos;
                }

                // Enemy bolts & mortar shells also hit and damage active Auto-Sentry Turrets!
                TurretHardpoint hitTurret = null;
                if (!impacted)
                {
                    for (int th = 0; th < _turretHardpoints.Count; th++)
                    {
                        var hp = _turretHardpoints[th];
                        if (hp.Level <= 0 || hp.IsWrecked) continue;
                        if (Vector3.Distance(nextPos, hp.Position + Vector3.up * 1.6f) < 2.2f)
                        {
                            impacted = true;
                            impactPt = nextPos;
                            hitTurret = hp;
                            break;
                        }
                    }
                }

                if (impacted)
                {
                    if (p.IsImpactBomb)
                    {
                        // FULL MULTI-LAYER EXPLOSION ON IMPACT + REAL AoE BLAST DAMAGE TO PLAYER & TURRETS!
                        _fx.SpawnRealExplosion(impactPt, new Color(1.0f, 0.44f, 0.10f), p.BlastRadius, true);
                        float dToPlayer = Vector3.Distance(impactPt, _playerRoot.position);
                        if (dToPlayer <= p.BlastRadius && !IsPlayerInSafeHouse())
                        {
                            float falloff = Mathf.Lerp(1.0f, 0.35f, dToPlayer / p.BlastRadius);
                            DamagePlayer(Mathf.RoundToInt(p.Damage * falloff));
                            Vector3 push = (_playerRoot.position - impactPt).normalized;
                            _velocity += (push * 11f + Vector3.up * 6f);
                        }
                        for (int th = 0; th < _turretHardpoints.Count; th++)
                        {
                            var hp = _turretHardpoints[th];
                            if (hp.Level <= 0 || hp.IsWrecked) continue;
                            float dtTurret = Vector3.Distance(impactPt, hp.Position);
                            if (dtTurret <= p.BlastRadius + 2.0f)
                                DamageTurret(hp, p.Damage, hp.Position + Vector3.up * 1.5f);
                        }
                        if (dToPlayer < 26f) _cameraShake = Mathf.Max(_cameraShake, 0.42f);
                    }
                    else
                    {
                        if (hitTurret != null) DamageTurret(hitTurret, p.Damage, impactPt);
                        else if (playerDist < 1.5f) DamagePlayer(p.Damage);
                        _fx.SpawnShatterBurst(impactPt, new Color(1f, 0.35f, 0.12f), 5);
                    }
                    Destroy(p.Go);
                    _enemyProjectiles.RemoveAt(i);
                    continue;
                }

                p.Go.transform.position = nextPos;
            }
        }

        private void UpdateGroundBossBehavior(IdhEnemyUnit boss, float t, bool playerSafe)
        {
            Vector3 toPlayer = _playerRoot.position - boss.transform.position;
            Vector3 flatToPlayer = new Vector3(toPlayer.x, 0f, toPlayer.z);
            float dist = flatToPlayer.magnitude;

            if (flatToPlayer.sqrMagnitude > 0.01f)
                boss.transform.rotation = Quaternion.Slerp(boss.transform.rotation, Quaternion.LookRotation(flatToPlayer.normalized), 3.5f * Time.deltaTime);

            float moveSpeed = boss.BossPhase == 2 ? 7.8f : (boss.BossPhase == 3 ? 6.5f : 4.8f);
            float desiredDist = boss.BossPhase == 2 ? 12f : 24f;
            Vector3 cur = boss.transform.position;
            if (dist > desiredDist)
            {
                Vector3 next = cur + flatToPlayer.normalized * (moveSpeed * Time.deltaTime);
                next = EnforceSafeHouseRepulsion(next);
                next.y = IdhProceduralPbr.SampleTerrainHeight(next.x, next.z, _sectorPositions);
                boss.transform.position = next;

                // Heavy stomping titan leg animation + seismic 3D footstep stomp SFX!
                float prevCycle = Mathf.Sin((t - Time.deltaTime) * 4.5f);
                float curCycle = Mathf.Sin(t * 4.5f);
                if (boss.AnimPartA != null) boss.AnimPartA.localRotation = Quaternion.Euler(curCycle * 14f, 0f, 0f);
                if (boss.AnimPartB != null) boss.AnimPartB.localRotation = Quaternion.Euler(-curCycle * 14f, 0f, 0f);
                if ((prevCycle < 0f && curCycle >= 0f) || (prevCycle > 0f && curCycle <= 0f))
                {
                    _fx.PlayBossStompAt(boss.transform.position);
                    if (dist < 26f) _cameraShake = Mathf.Max(_cameraShake, 0.14f * (1f - dist / 26f));
                }
            }

            if (playerSafe || t < boss.NextFireTime) return;

            if (boss.BossPhase == 1)
            {
                // Phase 1: Lob 2 Arced Explosive Mortar Shells + 3-bolt Heavy Plasma Burst so standing still is fatal!
                boss.NextFireTime = t + 2.35f;
                _fx.PlayEnemyFireAt(boss.transform.position, true);
                Vector3 mortarMuzzle = boss.transform.position + Vector3.up * 8.2f;
                for (int m = 0; m < 2; m++)
                {
                    Vector3 target = _playerRoot.position + new Vector3(UnityEngine.Random.Range(-5f, 5f), 0f, UnityEngine.Random.Range(-5f, 5f));
                    Vector3 vel = ComputeBallisticVelocity(mortarMuzzle, target, 1.35f, 18.5f);
                    SpawnDropBomb(mortarMuzzle, vel, 28, 8.2f);
                }
                Vector3 aim1 = (_playerRoot.position + Vector3.up * 0.4f - (boss.transform.position + Vector3.up * 4.4f)).normalized;
                for (int b = -1; b <= 1; b++)
                {
                    Vector3 spread = Quaternion.Euler(0f, b * 7f, 0f) * aim1;
                    SpawnBolt(boss.transform.position + Vector3.up * 4.4f, spread * 28f, 18, new Color(1f, 0.46f, 0.14f), 0.70f);
                }
            }
            else if (boss.BossPhase == 2)
            {
                // Phase 2: Lethal Seismic Ground Shockwave Stomp + Twin Heavy Plasma Cannon Salvo!
                boss.NextFireTime = t + 2.05f;
                _fx.PlayBossStompAt(boss.transform.position);
                _fx.PlayEnemyFireAt(boss.transform.position, true);
                _fx.SpawnShockwave(boss.transform.position, new Color(1f, 0.45f, 0.12f), 25f);
                if (dist < 23f)
                {
                    DamagePlayer(24);
                    _cameraShake = Mathf.Max(_cameraShake, 0.56f);
                }
                Vector3 aim = (_playerRoot.position + Vector3.up * 0.4f - (boss.transform.position + Vector3.up * 4.4f)).normalized;
                SpawnBolt(boss.transform.position + Vector3.up * 4.4f + boss.transform.right * 2.5f, aim * 30f, 20, new Color(1f, 0.35f, 0.12f), 0.76f);
                SpawnBolt(boss.transform.position + Vector3.up * 4.4f - boss.transform.right * 2.5f, aim * 30f, 20, new Color(1f, 0.35f, 0.12f), 0.76f);
            }
            else
            {
                // Phase 3: Overdrive Siege — 3 Cluster Mortars + 5-Bolt Crimson Plasma Fan!
                boss.NextFireTime = t + 1.85f;
                _fx.PlayEnemyFireAt(boss.transform.position, true);
                Vector3 mortarMuzzle = boss.transform.position + Vector3.up * 8.2f;
                for (int m = 0; m < 3; m++)
                {
                    Vector3 target = _playerRoot.position + new Vector3(UnityEngine.Random.Range(-8f, 8f), 0f, UnityEngine.Random.Range(-8f, 8f));
                    SpawnDropBomb(mortarMuzzle, ComputeBallisticVelocity(mortarMuzzle, target, 1.25f, 18.5f), 28, 8.0f);
                }
                Vector3 aim = (_playerRoot.position + Vector3.up * 0.4f - (boss.transform.position + Vector3.up * 4.4f)).normalized;
                for (int b = -2; b <= 2; b++)
                {
                    Vector3 spread = Quaternion.Euler(0f, b * 8f, 0f) * aim;
                    SpawnBolt(boss.transform.position + Vector3.up * 4.4f, spread * 31f, 20, new Color(1f, 0.14f, 0.24f), 0.78f);
                }
            }
        }

        private static Vector3 ComputeBallisticVelocity(Vector3 start, Vector3 end, float flightTime, float gravity)
        {
            Vector3 diff = end - start;
            float vx = diff.x / flightTime;
            float vz = diff.z / flightTime;
            float vy = (diff.y + 0.5f * gravity * flightTime * flightTime) / flightTime;
            return new Vector3(vx, vy, vz);
        }

        private void UpdateAerialBossBehavior(IdhEnemyUnit boss, float t, bool playerSafe)
        {
            Vector3 toPlayer = _playerRoot.position - boss.transform.position;
            if (toPlayer.sqrMagnitude > 0.01f)
                boss.transform.rotation = Quaternion.Slerp(boss.transform.rotation, Quaternion.LookRotation(toPlayer.normalized), 5f * Time.deltaTime);

            float speedScale = 1f + (_waveNumber - 1) * 0.08f;

            if (boss.BossMode == BossAttackMode.HunterSniper)
            {
                Vector3 perch = _playerRoot.position - new Vector3(toPlayer.x, 0f, toPlayer.z).normalized * 26f + Vector3.up * 15f;
                perch += Vector3.Cross(Vector3.up, toPlayer.normalized) * (Mathf.Sin(t * 0.9f) * 12f);
                boss.transform.position = Vector3.Lerp(boss.transform.position, perch, 2.2f * Time.deltaTime);

                if (boss.SniperSightLine != null)
                {
                    bool locking = !playerSafe && t < boss.LockSightUntil;
                    boss.SniperSightLine.enabled = locking;
                    if (locking)
                    {
                        boss.SniperSightLine.SetPosition(0, boss.transform.position);
                        boss.SniperSightLine.SetPosition(1, _playerRoot.position + Vector3.up * 0.35f);
                    }
                }

                if (!playerSafe && t >= boss.NextFireTime)
                {
                    if (boss.LockSightUntil <= t - 0.1f && boss.LockSightUntil < boss.NextFireTime)
                    {
                        boss.LockSightUntil = t + 0.75f;
                        boss.NextFireTime = t + 0.75f;
                        _fx.PlayEnemyVocalAt(boss.transform.position, true);
                    }
                    else
                    {
                        _fx.PlayEnemyFireAt(boss.transform.position, true);
                        Vector3 aim = (_playerRoot.position + Vector3.up * 0.35f - boss.transform.position).normalized;
                        for (int k = -1; k <= 1; k++)
                            SpawnBolt(boss.transform.position, (Quaternion.AngleAxis(k * 3.5f, Vector3.up) * aim) * 31f * speedScale, 20, new Color(1f, 0.12f, 0.32f), 0.75f);
                        boss.NextFireTime = t + 2.6f;
                    }
                }
            }
            else if (boss.BossMode == BossAttackMode.DivebombCarrier)
            {
                if (boss.SniperSightLine != null) boss.SniperSightLine.enabled = false;
                if (!boss.IsDiving && !playerSafe && t >= boss.NextFireTime)
                {
                    boss.IsDiving = true;
                    Vector3 flatDir = new Vector3(toPlayer.x, 0f, toPlayer.z).normalized;
                    boss.DiveTarget = _playerRoot.position + flatDir * 24f + Vector3.up * 8.5f;
                    boss.DiveEndsAt = t + 2.1f;
                    boss.NextFireTime = t + 4.4f;
                    _fx.PlayEnemyVocalAt(boss.transform.position, true);
                }

                if (boss.IsDiving)
                {
                    boss.transform.position = Vector3.MoveTowards(boss.transform.position, boss.DiveTarget, 30f * Time.deltaTime);
                    if (t >= boss.NextMineDropTime)
                    {
                        // Drop sleek impact-exploding Carpet Bombs that detonate in huge fireballs on ground hit!
                        boss.NextMineDropTime = t + 0.34f;
                        Vector3 dropVel = boss.transform.forward * 6f + Vector3.down * 3f;
                        SpawnDropBomb(boss.transform.position + Vector3.down * 1.2f, dropVel, 26, 7.5f);
                    }
                    if (t >= boss.DiveEndsAt || Vector3.Distance(boss.transform.position, boss.DiveTarget) < 2.5f)
                        boss.IsDiving = false;
                }
                else
                {
                    Vector3 climb = boss.transform.position;
                    climb.y = Mathf.Lerp(climb.y, 15f, 3f * Time.deltaTime);
                    boss.transform.position = climb;
                }
            }
            else
            {
                if (boss.SniperSightLine != null) boss.SniperSightLine.enabled = false;
                if (!playerSafe && t >= boss.NextTeleportTime)
                {
                    boss.NextTeleportTime = t + 4.0f;
                    float randAngle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                    Vector3 blinkPos = EnforceSafeHouseRepulsion(_playerRoot.position + new Vector3(Mathf.Cos(randAngle) * 24f, 11f, Mathf.Sin(randAngle) * 24f));
                    _fx.SpawnShatterBurst(boss.transform.position, new Color(0.85f, 0.2f, 1f), 14);
                    boss.transform.position = blinkPos;
                    _fx.SpawnShockwave(blinkPos, new Color(1f, 0.15f, 0.45f), 16f);
                    _fx.PlayBossTeleportAt(blinkPos);
                }

                if (!playerSafe && t >= boss.NextFireTime)
                {
                    boss.NextFireTime = t + 1.75f;
                    _fx.PlayEnemyFireAt(boss.transform.position, true);
                    Vector3 aim = (_playerRoot.position + Vector3.up * 0.35f - boss.transform.position).normalized;
                    SpawnBolt(boss.transform.position, aim * 27f * speedScale, 22, new Color(1f, 0.08f, 0.25f), 0.85f);
                    for (int r = 0; r < 10; r++)
                    {
                        float ang = (r / 10f) * Mathf.PI * 2f + t;
                        Vector3 rDir = new Vector3(Mathf.Cos(ang), -0.20f, Mathf.Sin(ang)).normalized;
                        SpawnBolt(boss.transform.position, rDir * 21f * speedScale, 15, new Color(0.95f, 0.22f, 0.85f), 0.62f);
                    }
                }
            }
        }

        private void FireSwarmAttack(IdhEnemyUnit unit)
        {
            Vector3 origin = unit.transform.position + (unit.IsGroundUnit() ? Vector3.up * 1.8f : Vector3.zero);
            // Enemies actively target nearby Auto-Sentry Turrets to destroy player defenses!
            Vector3 targetPos = _playerRoot.position + Vector3.up * 0.4f;
            var nearTurret = FindNearestActiveTurret(origin, 32f);
            if (nearTurret != null)
            {
                float dTurret = Vector3.Distance(origin, nearTurret.Position);
                float dPlayer = Vector3.Distance(origin, _playerRoot.position);
                if (dTurret < dPlayer || UnityEngine.Random.value < 0.42f)
                    targetPos = nearTurret.Position + Vector3.up * 1.6f;
            }
            Vector3 aim = (targetPos - origin).normalized;
            float speedScale = 1f + (_waveNumber - 1) * 0.08f;

            _fx.PlayEnemyFireAt(origin, unit.Kind == EnemyKind.MiniBossGunship || unit.Kind == EnemyKind.GroundJuggernaut);

            if (unit.Kind == EnemyKind.MiniBossGunship)
            {
                for (int k = -1; k <= 1; k++)
                    SpawnBolt(origin, (Quaternion.AngleAxis(k * 8f, Vector3.up) * aim) * 23f * speedScale, 15, new Color(1f, 0.35f, 0.12f), 0.65f);
            }
            else if (unit.Kind == EnemyKind.GroundJuggernaut)
            {
                SpawnDropBomb(origin + Vector3.up * 0.8f, ComputeBallisticVelocity(origin + Vector3.up * 0.8f, targetPos, 1.15f, 18.5f), 18, 5.2f);
            }
            else if (unit.Kind == EnemyKind.GroundRobot)
            {
                SpawnBolt(origin + unit.transform.right * 0.7f, aim * 22f * speedScale, 12, new Color(1f, 0.55f, 0.10f), 0.48f);
                SpawnBolt(origin - unit.transform.right * 0.7f, aim * 22f * speedScale, 12, new Color(1f, 0.55f, 0.10f), 0.48f);
            }
            else if (unit.Kind == EnemyKind.GroundScout)
            {
                SpawnBolt(origin, aim * 26f * speedScale, 9, new Color(0.98f, 0.28f, 0.85f), 0.42f);
            }
            else
            {
                SpawnBolt(origin, aim * 21f * speedScale, 11, new Color(1f, 0.25f, 0.15f), 0.50f);
            }
        }

        private void SpawnBolt(Vector3 pos, Vector3 vel, int damage, Color color, float size)
        {
            // Fast, sleek, elongated glowing sci-fi laser bolt (NOT a tiny dot!):
            // white-hot inner plasma spear + colored outer glow sheath + crisp TrailRenderer streak!
            Vector3 fastVel = vel * 1.38f;
            var root = new GameObject("EnemyLaserBolt");
            root.transform.position = pos;
            if (fastVel.sqrMagnitude > 0.01f)
                root.transform.rotation = Quaternion.LookRotation(fastVel.normalized);

            // Inner white-hot laser core
            var core = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            DestroyImmediate(core.GetComponent<Collider>());
            core.transform.SetParent(root.transform, false);
            core.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            core.transform.localScale = new Vector3(size * 0.16f, size * 2.15f, size * 0.16f);
            SetMaterialColor(core, Color.Lerp(color, Color.white, 0.72f), true);

            // Outer translucent colored plasma glow aura
            var aura = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            DestroyImmediate(aura.GetComponent<Collider>());
            aura.transform.SetParent(root.transform, false);
            aura.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            aura.transform.localScale = new Vector3(size * 0.34f, size * 2.55f, size * 0.34f);
            aura.GetComponent<MeshRenderer>().sharedMaterial = IdhProceduralPbr.CreateTranslucentEnergyMaterial(color, 0.45f);

            // Sleek luminous laser streak trail
            var trail = root.AddComponent<TrailRenderer>();
            trail.time = 0.11f;
            trail.startWidth = size * 0.28f;
            trail.endWidth = 0.02f;
            trail.material = new Material(Shader.Find("Sprites/Default"));
            trail.startColor = new Color(color.r, color.g, color.b, 0.85f);
            trail.endColor = new Color(color.r, color.g, color.b, 0f);

            _enemyProjectiles.Add(new EnemyProjectile
            {
                Go = root,
                Velocity = fastVel,
                ExpireAt = Time.time + 3.6f,
                Damage = damage,
                IsImpactBomb = false
            });
        }

        private void SpawnDropBomb(Vector3 pos, Vector3 vel, int damage, float blastRadius)
        {
            var go = IdhHighFidelityMeshes.CreateDropBombVisual(_darkMetalMat, new Color(1.0f, 0.24f, 0.12f));
            go.transform.position = pos;
            _enemyProjectiles.Add(new EnemyProjectile
            {
                Go = go,
                Velocity = vel,
                ExpireAt = Time.time + 6.5f,
                Damage = damage,
                IsImpactBomb = true,
                BlastRadius = blastRadius
            });
        }

        private void UpdateDamagePopups()
        {
            float t = Time.time;
            float dt = Time.deltaTime;
            for (int i = _damagePopups.Count - 1; i >= 0; i--)
            {
                var p = _damagePopups[i];
                if (t - p.BornAt >= p.Duration) { _damagePopups.RemoveAt(i); continue; }
                p.WorldPos += Vector3.up * (p.IsCrit ? 2.6f : 1.9f) * dt;
            }
        }

        private bool IsCriticalWeakpointHit(IdhEnemyUnit unit, Vector3 hitPoint)
        {
            float dy = hitPoint.y - unit.transform.position.y;
            switch (unit.Kind)
            {
                case EnemyKind.GroundScout: return dy >= 0.92f;
                case EnemyKind.GroundRobot: return dy >= 2.05f;
                case EnemyKind.GroundJuggernaut: return dy >= 2.55f;
                case EnemyKind.GroundBossColossus: return dy >= 5.20f;
                case EnemyKind.SectorBoss:
                    return Vector3.Distance(hitPoint, unit.transform.position + Vector3.down * 0.4f) < 1.9f;
                case EnemyKind.MiniBossGunship:
                    return Vector3.Distance(hitPoint, unit.transform.position + unit.transform.forward * 1.1f) < 1.25f;
                default: // AirStriker central optical eye
                    return Vector3.Distance(hitPoint, unit.transform.position) < 0.72f;
            }
        }

        private void DamageEnemy(IdhEnemyUnit unit, int damage, Vector3 hitPoint, bool explosiveBypassShield)
        {
            if (Time.time < unit.InvulnerableUntil)
            {
                _fx.SpawnShatterBurst(hitPoint, Color.yellow, 4);
                return;
            }

            bool isCrit = !explosiveBypassShield && IsCriticalWeakpointHit(unit, hitPoint);
            if (isCrit)
            {
                _runCrits++;
                damage = Mathf.Max(damage + 1, Mathf.RoundToInt(damage * 2.5f));
                _fx.SpawnShatterBurst(hitPoint, new Color(1f, 0.88f, 0.20f), 12);
                _fx.PlayCritHit();
            }

            unit.Hp -= damage;
            unit.FlashUntil = Time.time + 0.11f;
            foreach (var r in unit.Renderers) if (r != null) r.material.color = Color.white;
            if (!isCrit) _fx.SpawnShatterBurst(hitPoint, unit.IsBoss() ? new Color(1f, 0.86f, 0.36f) : new Color(1f, 0.78f, 0.2f), unit.IsBoss() ? 11 : 6);

            // Spawn rising `-Damage` / `-XX CRIT!` floating subtraction popup!
            _damagePopups.Add(new FloatingDamagePopup
            {
                WorldPos = hitPoint + Vector3.up * 0.45f + UnityEngine.Random.insideUnitSphere * 0.25f,
                Text = isCrit ? ("-" + damage + " CRIT!") : ("-" + damage),
                Color = isCrit ? new Color(1f, 0.85f, 0.20f) : Color.white,
                BornAt = Time.time,
                Duration = isCrit ? 1.05f : 0.75f,
                IsCrit = isCrit
            });

            if (unit.IsBoss() && unit.Hp > 0)
            {
                float ratio = unit.Hp / (float)unit.MaxHp;
                if (unit.BossPhase == 1 && ratio <= 0.66f)
                {
                    unit.BossPhase = 2;
                    unit.BossMode = BossAttackMode.DivebombCarrier;
                    unit.InvulnerableUntil = Time.time + 1.8f;
                    _fx.PlayBossPhaseAt(unit.transform.position);
                    _fx.SpawnShockwave(unit.transform.position, new Color(1f, 0.65f, 0.14f), 28f);
                    if (unit.Kind == EnemyKind.GroundBossColossus)
                    {
                        SpawnEnemyUnit(EnemyKind.GroundScout, unit.transform.position, SwarmPersonality.BlinkyPursuer);
                        SpawnEnemyUnit(EnemyKind.GroundScout, unit.transform.position, SwarmPersonality.PinkyAmbusher);
                        SpawnEnemyUnit(EnemyKind.GroundRobot, unit.transform.position, SwarmPersonality.InkyFlanker);
                        PushFeed("🔥 GOLIATH PHASE 2: SEISMIC SHOCKWAVE + REINFORCEMENT WAVE!");
                    }
                    else
                    {
                        SpawnEnemyUnit(EnemyKind.AirStriker, unit.transform.position, SwarmPersonality.BlinkyPursuer);
                        SpawnEnemyUnit(EnemyKind.AirStriker, unit.transform.position, SwarmPersonality.InkyFlanker);
                        PushFeed("🔥 SOVEREIGN PHASE 2: IMPACT CARPET BOMBING + INTERCEPTOR WING!");
                    }
                }
                else if (unit.BossPhase == 2 && ratio <= 0.33f)
                {
                    unit.BossPhase = 3;
                    unit.BossMode = BossAttackMode.SiegeTeleporter;
                    unit.InvulnerableUntil = Time.time + 1.5f;
                    unit.NextTeleportTime = Time.time + 1.5f;
                    _fx.PlayBossPhaseAt(unit.transform.position);
                    _fx.SpawnShockwave(unit.transform.position, new Color(1f, 0.12f, 0.32f), 32f);
                    if (unit.Kind == EnemyKind.GroundBossColossus)
                    {
                        SpawnEnemyUnit(EnemyKind.GroundScout, unit.transform.position, SwarmPersonality.BlinkyPursuer);
                        SpawnEnemyUnit(EnemyKind.GroundRobot, unit.transform.position, SwarmPersonality.ClydeSkirmisher);
                        PushFeed("☠ GOLIATH PHASE 3: CLUSTER MORTAR SIEGE + FINAL GUARD!");
                    }
                    else
                    {
                        SpawnEnemyUnit(EnemyKind.AirStriker, unit.transform.position, SwarmPersonality.PinkyAmbusher);
                        SpawnEnemyUnit(EnemyKind.AirStriker, unit.transform.position, SwarmPersonality.BlinkyPursuer);
                        PushFeed("☠ SOVEREIGN PHASE 3: BLINK SIEGE BARRAGE + ESCORT DRONES!");
                    }
                }
            }

            if (unit.Hp <= 0) DestroyEnemyNow(unit, isCrit);
            else if (!isCrit) _fx.PlayArmorHit(hitPoint, unit.IsBoss() || unit.Kind == EnemyKind.GroundJuggernaut || unit.Kind == EnemyKind.MiniBossGunship);
        }

        private void DestroyEnemyNow(IdhEnemyUnit unit, bool killedByCrit)
        {
            Vector3 pos = unit.transform.position + (unit.IsGroundUnit() ? Vector3.up * 1.5f : Vector3.zero);
            EnemyKind kind = unit.Kind;
            _enemies.Remove(unit);
            Destroy(unit.gameObject);
            _runKills++;
            _cameraShake = Mathf.Max(_cameraShake, unit.IsBoss() ? 0.88f : 0.35f);
            _fx.PlayKillConfirm(unit.IsBoss());

            if (unit.IsBoss())
            {
                _fx.SpawnRealExplosion(pos, new Color(1f, 0.32f, 0.14f), 16f, false);
                _fx.PlayBossCataclysmAt(pos);
                _fx.PlayBossDefeatedMusic();
                _hullHp = MaxHull();
                _shieldHp = MaxShield();
                SpawnAmmoDrop(pos, 56);
                SpawnSyphonOrb(pos + Vector3.right * 1.5f);
                SpawnScrapPartDrop(pos - Vector3.right * 1.5f, 3);
                RegisterComboAndRewards(1600, 350);
                PushFeed("🏆 BOSS VANQUISHED! +350 Shards · +3 Scrap Parts · Full Restore");
            }
            else if (kind == EnemyKind.MiniBossGunship || kind == EnemyKind.GroundJuggernaut)
            {
                _fx.SpawnRealExplosion(pos, new Color(1f, 0.50f, 0.14f), 7.5f, true);
                if (UnityEngine.Random.value < 0.55f) SpawnAmmoDrop(pos, UnityEngine.Random.Range(22, 36));
                SpawnSyphonOrb(pos + Vector3.forward * 0.8f);
                SpawnScrapPartDrop(pos - Vector3.forward * 0.8f, 2);
                RegisterComboAndRewards(420, 85);
            }
            else
            {
                _fx.SpawnRealExplosion(pos, new Color(1f, 0.56f, 0.18f), 4.5f, true);
                // Randomized ammo drops (22% chance, NOT guaranteed every kill!)
                if (UnityEngine.Random.value < 0.22f) SpawnAmmoDrop(pos, UnityEngine.Random.Range(12, 26));
                // Scrap Parts drop for maintaining & rebuilding turrets!
                if (UnityEngine.Random.value < 0.42f) SpawnScrapPartDrop(pos + Vector3.right * 0.6f, 1);
                if (killedByCrit || (_hullHp < MaxHull() * 0.78f && UnityEngine.Random.value < 0.35f))
                    SpawnSyphonOrb(pos);
                RegisterComboAndRewards(140, killedByCrit ? 38 : 30);
            }
        }

        private void UpdateEncountersAndTracers()
        {
            float t = Time.time;
            foreach (var kv in _activeEncounters)
            {
                if (kv.Value.CoreVisual != null)
                    kv.Value.CoreVisual.transform.Rotate(Vector3.up, (24f + kv.Value.Data.severity * 60f) * Time.deltaTime, Space.World);
                foreach (var target in kv.Value.Targets)
                    if (target != null) target.transform.Rotate(Vector3.up, 48f * Time.deltaTime, Space.World);
            }

            for (int i = _tracers.Count - 1; i >= 0; i--)
            {
                if (t >= _tracers[i].ExpireAt)
                {
                    if (_tracers[i].Line != null) Destroy(_tracers[i].Line.gameObject);
                    _tracers.RemoveAt(i);
                }
            }
        }

        private void SpawnLaserTracer(Vector3 start, Vector3 end, Color col, float width)
        {
            var go = new GameObject("LaserTracer");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.SetPosition(0, start);
            lr.SetPosition(1, end);
            lr.startWidth = width;
            lr.endWidth = width * 0.35f;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = Color.white;
            lr.endColor = col;
            _tracers.Add(new LaserTracer { Line = lr, ExpireAt = Time.time + 0.075f });
        }

        // ==================== HIGH-SNR HUD v2 DISPATCH ====================

        private void OnGUI()
        {
            if (_hud == null || _playerRoot == null || _fpsCamera == null) return;

            _compassBuf.Clear();
            _worldTagBuf.Clear();
            _enemyBarBuf.Clear();
            _damageNumBuf.Clear();

            // Project graphical Enemy Health Bars (NO raw HP numbers!)
            foreach (var e in _enemies)
            {
                if (e == null) continue;
                bool show = e.Hp < e.MaxHp || e == _aimedEnemy || e.IsBoss();
                if (!show) continue;
                float headOffset = e.Kind == EnemyKind.GroundBossColossus ? 9.0f
                    : (e.Kind == EnemyKind.GroundJuggernaut ? 3.8f
                    : (e.Kind == EnemyKind.GroundRobot ? 3.1f
                    : (e.Kind == EnemyKind.GroundScout ? 2.0f
                    : (e.Kind == EnemyKind.SectorBoss ? 3.6f : 2.1f))));
                Vector3 sp = _fpsCamera.WorldToScreenPoint(e.transform.position + Vector3.up * headOffset);
                if (sp.z > 0f && sp.z < 75f)
                {
                    _enemyBarBuf.Add(new IdhGameHud.EnemyHealthBar
                    {
                        ScreenPos = new Vector2(sp.x, sp.y),
                        Fill01 = e.MaxHp > 0 ? Mathf.Clamp01(e.Hp / (float)e.MaxHp) : 0f,
                        Width = e.IsBoss() ? 110f : (e.Kind == EnemyKind.GroundJuggernaut || e.Kind == EnemyKind.MiniBossGunship ? 74f : 54f),
                        IsBoss = e.IsBoss()
                    });
                }
            }

            // Project rising `-Damage` / `CRIT!` subtraction popups
            float nowT = Time.time;
            foreach (var dp in _damagePopups)
            {
                Vector3 sp = _fpsCamera.WorldToScreenPoint(dp.WorldPos);
                if (sp.z > 0f && sp.z < 85f)
                {
                    float alpha = Mathf.Clamp01(1f - (nowT - dp.BornAt) / dp.Duration);
                    _damageNumBuf.Add(new IdhGameHud.DamageNumber
                    {
                        ScreenPos = new Vector2(sp.x, sp.y),
                        Text = dp.Text,
                        Color = dp.Color,
                        Alpha = alpha,
                        IsCrit = dp.IsCrit
                    });
                }
            }

            Vector3 fwd = _playerRoot.forward;
            fwd.y = 0f;
            Vector3 fwdNorm = fwd.sqrMagnitude > 0.001f ? fwd.normalized : Vector3.forward;

            // Project all 7 Outer Rooms on the top compass so you can navigate the entire canyon network!
            for (int r = 1; r < IdhCanyonMapLayout.Rooms.Length; r++)
            {
                var rm = IdhCanyonMapLayout.Rooms[r];
                Vector3 toW = new Vector3(rm.Center.x, 0f, rm.Center.y) - new Vector3(_playerRoot.position.x, 0f, _playerRoot.position.z);
                float ang = Vector3.SignedAngle(fwdNorm, toW.normalized, Vector3.up);
                if (Mathf.Abs(ang) <= 85f)
                {
                    _compassBuf.Add(new IdhGameHud.CompassBlip
                    {
                        Label = rm.ShortTag,
                        NormalizedX = ang / 90f,
                        Color = rm.Accent,
                        Highlight = false
                    });
                }
            }

            ActiveEncounter nearestEncounter = null;
            float nearestDist = 32f;
            foreach (var kv in _activeEncounters)
            {
                var enc = kv.Value;
                Vector3 sectorPos = _sectorPositions[enc.SectorIndex];
                float d = Vector3.Distance(_playerRoot.position, sectorPos);
                if (d < nearestDist) { nearestDist = d; nearestEncounter = enc; }

                Vector3 toS = sectorPos - _playerRoot.position;
                toS.y = 0f;
                float ang = Vector3.SignedAngle(fwdNorm, toS.normalized, Vector3.up);
                _compassBuf.Add(new IdhGameHud.CompassBlip
                {
                    Label = "S" + (enc.SectorIndex + 1).ToString("00"),
                    NormalizedX = Mathf.Clamp(ang / 90f, -1f, 1f),
                    Color = enc.Tier == DecisionTier.Critical ? new Color(1f, 0.24f, 0.34f) : ArchetypeColor(enc.Data.archetype),
                    Highlight = true
                });

                foreach (var target in enc.Targets)
                {
                    if (target == null) continue;
                    Vector3 tWorld = target.transform.position + Vector3.up * 2.2f;
                    Vector3 sp = _fpsCamera.WorldToScreenPoint(tWorld);
                    if (sp.z > 0f && sp.z < 46f && HasHudLineOfSight(tWorld))
                    {
                        bool focused = (_aimedTarget == target);
                        string sub = !string.IsNullOrEmpty(target.TradeoffSummary) ? target.TradeoffSummary : ("Cost " + target.Cost.ToString("0.#"));
                        _worldTagBuf.Add(new IdhGameHud.WorldTag
                        {
                            ScreenPos = new Vector2(sp.x, sp.y),
                            Title = (focused ? "► " : "") + target.Label,
                            Subtitle = sub,
                            Accent = !target.Reversible ? new Color(1f, 0.35f, 0.42f) : (focused ? new Color(0.22f, 0.95f, 0.58f) : new Color(0.24f, 0.86f, 1f)),
                            Focused = focused
                        });
                    }
                }
            }

            foreach (var ped in _pedestals)
            {
                if (ped.Claimed && !ped.Repeatable) continue;
                if (!IsPositionInUnlockedZone(ped.transform.position)) continue;
                Vector3 tagWorld = ped.transform.position + Vector3.up * 2.4f;
                Vector3 sp = _fpsCamera.WorldToScreenPoint(tagWorld);
                if (sp.z > 0f && sp.z < 24f && HasHudLineOfSight(tagWorld))
                {
                    bool near = (_nearbyPedestal == ped);
                    int shownCost = ped.Perk == PerkKind.WeaponOverclock ? WeaponOverclockCost() : ped.Cost;
                    string shownTitle = ped.Perk == PerkKind.WeaponOverclock ? ("OVERCLOCK TO MK " + (_weaponMkLevel + 1)) : ped.Title;
                    _worldTagBuf.Add(new IdhGameHud.WorldTag
                    {
                        ScreenPos = new Vector2(sp.x, sp.y),
                        Title = shownTitle + " · " + shownCost + " Shards",
                        Subtitle = ped.Description,
                        Accent = near ? new Color(0.22f, 0.95f, 0.58f) : new Color(0.95f, 0.80f, 0.30f),
                        Focused = near
                    });
                }
            }

            // Show ONLY visible collapsed Hub Rubble Gates & unlocked-corridor Blast Doors (ZERO wall bleed-through!)
            foreach (var ag in _archGates)
            {
                if (ag.Unlocked) continue;
                Vector3 tagWorld = ag.Center + Vector3.up * 4.8f;
                Vector3 sp = _fpsCamera.WorldToScreenPoint(tagWorld);
                if (sp.z > 2f && sp.z < 36f && HasHudLineOfSight(tagWorld))
                {
                    _worldTagBuf.Add(new IdhGameHud.WorldTag
                    {
                        ScreenPos = new Vector2(sp.x, sp.y),
                        Title = ag.Name + " · " + ag.Cost + " Shards",
                        Subtitle = "[E] Levitate Rubble -> " + ag.LeadsTo,
                        Accent = ag.Accent,
                        Focused = (_nearbyArchGate == ag)
                    });
                }
            }
            foreach (var gate in _wingGates)
            {
                if (gate.Unlocked) continue;
                // Only show inner blast door tooltip if its Hub branch is open AND it's in direct line-of-sight!
                bool branchOpen = (gate.WingIndex == 2 && _archUnlocked[2]) || (gate.WingIndex == 3 && _archUnlocked[3]);
                if (!branchOpen) continue;
                Vector3 tagWorld = gate.transform.position + Vector3.up * 3.8f;
                Vector3 sp = _fpsCamera.WorldToScreenPoint(tagWorld);
                if (sp.z > 3f && sp.z < 42f && HasHudLineOfSight(tagWorld))
                {
                    _worldTagBuf.Add(new IdhGameHud.WorldTag
                    {
                        ScreenPos = new Vector2(sp.x, sp.y),
                        Title = gate.WingName + " · BLAST DOOR",
                        Subtitle = "Approach & Press [E] to Open (" + gate.UnlockCost + " Shards)",
                        Accent = new Color(1.0f, 0.66f, 0.22f),
                        Focused = (_nearbyGate == gate)
                    });
                }
            }

            foreach (var hp in _turretHardpoints)
            {
                if (!IsPositionInUnlockedZone(hp.Position)) continue;
                // Project friendly cyan/gold armor bar above active Turrets!
                if (hp.Level > 0 && !hp.IsWrecked && hp.MaxHp > 0 && (hp.Hp < hp.MaxHp || _nearbyHardpoint == hp))
                {
                    Vector3 barWorld = hp.Position + Vector3.up * 3.2f;
                    Vector3 barSp = _fpsCamera.WorldToScreenPoint(barWorld);
                    if (barSp.z > 0f && barSp.z < 48f && HasHudLineOfSight(barWorld))
                    {
                        _enemyBarBuf.Add(new IdhGameHud.EnemyHealthBar
                        {
                            ScreenPos = new Vector2(barSp.x, barSp.y),
                            Fill01 = Mathf.Clamp01(hp.Hp / (float)hp.MaxHp),
                            Width = 68f,
                            IsBoss = false,
                            IsFriendly = true
                        });
                    }
                }

                Vector3 hpWorld = hp.Position + Vector3.up * 2.4f;
                Vector3 sp = _fpsCamera.WorldToScreenPoint(hpWorld);
                if (sp.z > 0f && sp.z < 26f && HasHudLineOfSight(hpWorld))
                {
                    bool near = (_nearbyHardpoint == hp);
                    string hpTitle;
                    string hpSub;
                    Color hpAccent;
                    if (hp.IsWrecked)
                    {
                        hpTitle = hp.Name + " SENTRY DESTROYED · 4 Parts";
                        hpSub = "Press [E] with 4 Scrap Parts to rebuild MK " + hp.Level;
                        hpAccent = new Color(1.0f, 0.34f, 0.24f);
                    }
                    else if (hp.Level > 0 && hp.Hp < hp.MaxHp)
                    {
                        hpTitle = hp.Name + " SENTRY (" + hp.Hp + "/" + hp.MaxHp + ") · 2 Parts";
                        hpSub = "Press [E] with 2 Scrap Parts to repair to 100%";
                        hpAccent = new Color(1.0f, 0.72f, 0.20f);
                    }
                    else if (hp.Level == 0)
                    {
                        hpTitle = "TURRET HARDPOINT · " + TurretActionCost(0) + " Shards";
                        hpSub = "Deploy automated choke-point sentry (escalating price)";
                        hpAccent = near ? new Color(0.22f, 0.96f, 0.58f) : new Color(0.18f, 0.92f, 1.0f);
                    }
                    else if (hp.Level < 3)
                    {
                        hpTitle = hp.Name + " SENTRY MK" + hp.Level + " -> MK" + (hp.Level + 1) + " · " + TurretActionCost(hp.Level);
                        hpSub = "Healthy (" + hp.Hp + "/" + hp.MaxHp + " Armor) · Upgrade firepower & armor";
                        hpAccent = near ? new Color(0.22f, 0.96f, 0.58f) : new Color(0.18f, 0.92f, 1.0f);
                    }
                    else
                    {
                        hpTitle = hp.Name + " SENTRY MK3 [MAX]";
                        hpSub = "Armor " + hp.Hp + "/" + hp.MaxHp;
                        hpAccent = new Color(1.0f, 0.80f, 0.24f);
                    }

                    _worldTagBuf.Add(new IdhGameHud.WorldTag
                    {
                        ScreenPos = new Vector2(sp.x, sp.y),
                        Title = hpTitle,
                        Subtitle = hpSub,
                        Accent = hpAccent,
                        Focused = near
                    });
                }
            }

            string promptTitle = null;
            string promptSub = null;
            Color promptAccent = new Color(0.16f, 0.90f, 1f);
            if (_nearbyArchGate != null)
            {
                promptTitle = "[E] CLEAR " + _nearbyArchGate.Name + " (" + _nearbyArchGate.Cost + " Shards)";
                promptSub = "Levitate boulders into a floating arch · Opens path to " + _nearbyArchGate.LeadsTo;
                promptAccent = _nearbyArchGate.Accent;
            }
            else if (_nearbyGate != null)
            {
                promptTitle = "[E] OPEN BLAST DOOR — " + _nearbyGate.WingName + " (" + _nearbyGate.UnlockCost + " Shards)";
                promptSub = "Heavy hydraulic security door · Unlocks room & exclusive upgrades";
                promptAccent = new Color(1f, 0.78f, 0.24f);
            }
            else if (_nearbyHardpoint != null && _aimedTarget == null)
            {
                if (_nearbyHardpoint.IsWrecked)
                {
                    promptTitle = "[E] REBUILD " + _nearbyHardpoint.Name + " SENTRY (4 Scrap Parts)";
                    promptSub = "Have " + _scrapParts + " Scrap Parts · Restores MK " + _nearbyHardpoint.Level;
                    promptAccent = new Color(1.0f, 0.42f, 0.22f);
                }
                else if (_nearbyHardpoint.Level > 0 && _nearbyHardpoint.Hp < _nearbyHardpoint.MaxHp)
                {
                    promptTitle = "[E] REPAIR " + _nearbyHardpoint.Name + " SENTRY (2 Scrap Parts)";
                    promptSub = "Armor " + _nearbyHardpoint.Hp + "/" + _nearbyHardpoint.MaxHp + " · Have " + _scrapParts + " Parts";
                    promptAccent = new Color(1.0f, 0.76f, 0.20f);
                }
                else
                {
                    int cost = TurretActionCost(_nearbyHardpoint.Level);
                    promptTitle = _nearbyHardpoint.Level == 0
                        ? ("[E] DEPLOY AUTO-SENTRY TURRET (" + cost + " Shards)")
                        : ("[E] UPGRADE SENTRY TO MK " + (_nearbyHardpoint.Level + 1) + " (" + cost + " Shards)");
                    promptSub = _nearbyHardpoint.Name + " Choke Point Automated Defense";
                    promptAccent = new Color(0.18f, 0.92f, 1.0f);
                }
            }
            else if (_nearbyPedestal != null && _aimedTarget == null)
            {
                int shownCost = _nearbyPedestal.Perk == PerkKind.WeaponOverclock ? WeaponOverclockCost() : _nearbyPedestal.Cost;
                string shownTitle = _nearbyPedestal.Perk == PerkKind.WeaponOverclock ? ("OVERCLOCK TO MK " + (_weaponMkLevel + 1)) : _nearbyPedestal.Title;
                promptTitle = "[E] " + shownTitle + " (" + shownCost + " Shards)";
                promptSub = _nearbyPedestal.Description;
                promptAccent = new Color(0.22f, 0.95f, 0.58f);
            }
            else if (_aimedTarget != null)
            {
                promptTitle = "COMMIT: " + _aimedTarget.Label;
                promptSub = _aimedTarget.TradeoffSummary;
                promptAccent = new Color(0.22f, 0.95f, 0.58f);
            }
            else if (_aimedEnemy != null)
            {
                promptTitle = _aimedEnemy.DisplayTag();
                promptAccent = new Color(1f, 0.28f, 0.36f);
            }

            var boss = GetActiveBoss(out int activeBossCount);
            float shCountdown = (_currentSafeHouse != null && _currentSafeHouse.CountdownEndsAt > Time.time &&
                                 (_currentSafeHouse.SectorIndex < 0 || !IsSectorOccupied(_currentSafeHouse.SectorIndex)))
                ? (_currentSafeHouse.CountdownEndsAt - Time.time) : 0f;

            var snap = new IdhGameHud.HudSnapshot
            {
                IsDead = _isDead,
                DeathSummary = _deathSummary,
                DamageFlashAlpha = Time.time < _damageFlashUntil ? ((_damageFlashUntil - Time.time) / 0.25f) * 0.32f : 0f,
                AdsBlend = _adsBlend,
                HitmarkerActive = Time.time < _hitmarkerUntil,
                AimedOnDecision = _aimedTarget != null,
                AimedOnEnemy = _aimedEnemy != null,

                WaveNumber = _waveNumber,
                BestWave = _bestWave,
                EnemiesAlive = _enemies.Count,
                EnemiesPendingSpawn = _waveSpawnQueue.Count,
                InIntermission = _inWaveIntermission,
                IntermissionSecondsLeft = Mathf.Max(0f, _intermissionEndsAt - Time.time),
                Score = _score,
                ComboMultiplier = _comboMultiplier,
                CarriedShards = _carriedShards,
                ScrapParts = _scrapParts,
                ActiveTurrets = ActiveTurretCount(),
                ActiveDrones = _companionDrones.Count,

                ShieldHp = _shieldHp,
                MaxShieldHp = MaxShield(),
                HullHp = _hullHp,
                MaxHullHp = MaxHull(),
                JetpackFuel = _jetpackFuel,

                AmmoInMag = _ammoInMag,
                MaxMag = MaxMagSize(),
                ReserveAmmo = _reserveAmmo,
                WeaponMkLevel = _weaponMkLevel,
                IsReloading = _isReloading,
                ReloadProgress01 = _isReloading ? Mathf.InverseLerp(_reloadStartedAt, _reloadFinishesAt, Time.time) : 0f,
                OverdriveActive = IsOverdriveActive(),
                GrenadeCooldownLeft = Mathf.Max(0f, _nextGrenadeTime - Time.time),
                GrenadeCooldownMax = GrenadeCooldownSeconds,
                GrappleCooldownLeft = Mathf.Max(0f, _nextGrappleTime - Time.time),
                GrappleCooldownMax = GrappleCooldownDuration(),
                DashCooldownLeft = Mathf.Max(0f, _nextDashTime - Time.time),
                DashCooldownMax = DashCooldownDuration(),

                HasRapidPlasma = _upgRapidPlasma,
                HasShockwave = _upgShockwaveRounds,
                HasTurboJet = _upgTurboJetpack,
                HasSpeedBoost = _upgSpeedBoosters,
                HasShieldMatrix = _upgShieldMatrix,
                HasApexRelic = _upgApexDamage,

                InSafeHouse = _currentSafeHouse != null,
                SafeHouseName = _currentSafeHouse != null ? _currentSafeHouse.Name : "",
                SafeHouseCountdownLeft = shCountdown,

                HasBoss = boss != null,
                ActiveBossCount = activeBossCount,
                BossTitle = boss != null ? boss.DisplayTag() : "",
                BossHp = boss != null ? boss.Hp : 0,
                BossMaxHp = boss != null ? boss.MaxHp : 1,
                BossPhase = boss != null ? boss.BossPhase : 1,

                HasNearestDecision = nearestEncounter != null,
                DecisionHeader = nearestEncounter != null ? ("S" + (nearestEncounter.SectorIndex + 1).ToString("00") + " · " + nearestEncounter.Tier.ToString().ToUpper() + " " + nearestEncounter.Data.archetype) : "",
                DecisionPrinciple = nearestEncounter != null ? nearestEncounter.Data.principle_tension : "",
                DecisionBrief = nearestEncounter != null ? nearestEncounter.Data.decision_brief : "",
                DecisionAccent = nearestEncounter != null ? (nearestEncounter.Tier == DecisionTier.Critical ? new Color(1f, 0.24f, 0.34f) : ArchetypeColor(nearestEncounter.Data.archetype)) : Color.cyan,

                InboxOpen = _inboxOpen,
                InboxItems = _inboxItems,
                SelectedInboxIndex = _selectedInboxIdx,

                CenterPromptTitle = promptTitle,
                CenterPromptSub = promptSub,
                CenterPromptAccent = promptAccent,
                FeedMessage = _hudFeed,
                FeedVisible = Time.time < _hudFeedUntil,
                QueuedRadarCount = _radarQueue.Count,

                CompassBlips = _compassBuf,
                WorldTags = _worldTagBuf,
                EnemyBars = _enemyBarBuf,
                DamageNumbers = _damageNumBuf
            };

            _hud.Draw(
                snap,
                RedeployAfterDeath,
                idx => _selectedInboxIdx = idx,
                ResolveInboxFromModal,
                () => SetInboxOpen(false)
            );
        }

        private static int ParseSectorIndex(string streamId)
        {
            if (!string.IsNullOrEmpty(streamId))
            {
                int underscore = streamId.LastIndexOf('_');
                if (underscore >= 0 && int.TryParse(streamId.Substring(underscore + 1), out int n))
                    return Mathf.Clamp((n - 1) % SectorCount, 0, SectorCount - 1);
            }
            return 0;
        }

        private static Color ArchetypeColor(string archetype)
        {
            switch (archetype)
            {
                case "JAM": return new Color(0.98f, 0.38f, 0.14f);
                case "RESOURCE_NODE": return new Color(0.10f, 0.86f, 1.0f);
                case "BET": return new Color(0.78f, 0.38f, 1.0f);
                default: return new Color(0.98f, 0.22f, 0.36f);
            }
        }

        private static void SetMaterialColor(GameObject go, Color color, bool emissive)
        {
            var rend = go.GetComponent<Renderer>();
            if (rend == null) return;
            rend.material.color = color;
            if (emissive)
            {
                rend.material.EnableKeyword("_EMISSION");
                rend.material.SetColor("_EmissionColor", color * 0.65f);
            }
        }
    }
}
