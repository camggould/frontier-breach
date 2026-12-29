using System.Collections.Generic;
using UnityEngine;

namespace IdhHarness
{
    /// <summary>
    /// AAA Cinema Audio, Single-Channel Queued Dynamic Music Director & Dense 2-Layer Interactive Fog Engine
    /// (Frontier Breach v18).
    ///
    /// - Dynamic Intensity Music Director: smooth crossfades between Calm (Neptune/Saturn),
    ///   Combat (Uranus/Jupiter), and Boss Battle (Mars) orchestral underscores with auto-ducking.
    /// - Strictly Single-Channel Queued Stingers: ZERO overlap! Boss defeat outro finishes and breathes
    ///   before Wave Clear or Next Round cues play.
    /// - Punchy Sub-Bass Cinema SFX: mastered pulse carbine rifles, 2-layer close+distant canyon explosions,
    ///   addictive pitch-escalating hitmarkers & kill confirms, visceral shield/hull player damage,
    ///   Doppler starfighter spaceship engines + flyby whooshes, dedicated Boss audio suite, and living
    ///   industrial reactor generators + distant canyon atmosphere.
    /// - Dense 2-Layer Physics-Reactive HD Swirling Ground Fog that parts and curls around movement & blasts.
    /// </summary>
    public class IdhAudioAndVfx : MonoBehaviour
    {
        public enum MusicIntensity
        {
            Calm,
            Combat,
            BossGround,
            BossAerial,
            BossMulti
        }

        private class DroneAudioEntry
        {
            public AudioSource Source;
            public Transform Tr;
            public bool IsBossEngine;
            public float BaseVol;
        }

        private struct QueuedMusicCue
        {
            public AudioClip Clip;
            public float Volume;
            public string Tag;
        }

        private class ExpandingRing
        {
            public LineRenderer Line;
            public Vector3 Center;
            public float BornAt;
            public float Duration;
            public float MaxRadius;
            public Color BaseColor;
        }

        private class FlashLight
        {
            public Light Light;
            public float BornAt;
            public float Duration;
            public float StartIntensity;
        }

        private AudioSource _sfx;
        private AudioSource _hitSfx;
        private AudioSource _musicDeckA;
        private AudioSource _musicDeckB;
        private AudioSource _musicStingerSource;
        private AudioSource _ambientSource;
        private AudioSource _jetpackSource;

        private bool _deckAActive = true;
        private MusicIntensity _currentIntensity = MusicIntensity.Calm;
        private float _deckBlend = 1f; // 1 = DeckA full, 0 = DeckB full
        private float _musicDuckGain = 1f;
        private float _stingerCooldownUntil;
        private float _lastBossArrivalCueAt = -30f;
        private float _lastFlybyWhooshAt = -10f;
        private float _lastExplosionAudioAt = -10f;
        private float _lastHitTime = -10f;
        private int _hitStreak;
        private int _waveStartVariant;
        private float _nextCanyonGroanAt = 9f;
        private string _currentStingerTag = "";
        private readonly Queue<QueuedMusicCue> _stingerQueue = new Queue<QueuedMusicCue>();
        private readonly List<DroneAudioEntry> _droneAudioEntries = new List<DroneAudioEntry>();

        private AudioClip _clipRepeater;
        private AudioClip _clipJump;
        private AudioClip _clipLand;
        private AudioClip _clipUpgrade;

        // Mastered Cinema SFX & Foley
        private AudioClip[] _clipFootsteps;
        private int _lastFootstepIdx = -1;
        private AudioClip[] _clipRifleShots;
        private AudioClip[] _clipRifleRapidShots;
        private int _lastShotIdx = -1;
        private AudioClip[] _clipExplosionsClose;
        private AudioClip _clipExplosionDistant;
        private AudioClip _clipHitmarkerBody;
        private AudioClip _clipHitmarkerCrit;
        private AudioClip _clipHitmarkerKill;
        private AudioClip _clipHitMetalLight;
        private AudioClip _clipHitMetalBoss;
        private AudioClip _clipShieldDeflect;
        private AudioClip _clipPlayerShieldHit;
        private AudioClip _clipPlayerShieldBreak;
        private AudioClip _clipPlayerHullHit;
        private AudioClip _clipNoGrapple;
        private AudioClip _clipTurretRepair;
        private AudioClip _clipDoorSlide;
        private AudioClip _clipRockTumble;
        private AudioClip _clipReloadEject;
        private AudioClip _clipReloadInsert;
        private AudioClip _clipReloadRack;
        private AudioClip _clipEnemyMelee;
        private AudioClip _clipDroneDiveScream;
        private AudioClip _clipDashWhoosh;
        private AudioClip _clipGrenadeThrow;
        private AudioClip _clipGrenadeBounce;

        // Bespoke Dark Sci-Fi Mystery & Battle Score
        private AudioClip _clipOpeningArrivalMusic;
        private AudioClip _clipMusicBedCalm;
        private AudioClip _clipMusicBedCombat;
        private AudioClip _clipMusicBossGround;
        private AudioClip _clipMusicBossAerial;
        private AudioClip _clipMusicBossMulti;
        private AudioClip[] _clipRoomRevealThemes;
        private AudioClip[] _clipWaveStartStingers;
        private AudioClip _clipWaveClearStinger;
        private AudioClip _clipDoorRevealStinger;
        private AudioClip _clipBossArriveStinger;
        private AudioClip _clipBossDefeatStinger;
        private bool _underscoreArmed;

        // Spaceships, Boss Suite & World Ambience
        private AudioClip _clipEnemyLaser;
        private AudioClip _clipEnemyHeavyCannon;
        private AudioClip _clipSpaceshipEngineLoop;
        private AudioClip _clipBossDreadnoughtLoop;
        private AudioClip _clipSpaceshipFlybyWhoosh;
        private AudioClip _clipBossStomp;
        private AudioClip _clipBossPhaseRoar;
        private AudioClip _clipBossTeleport;
        private AudioClip _clipBossCataclysm;
        private AudioClip _clipBossSiren;
        private AudioClip _clipGeneratorHumLoop;
        private AudioClip _clipPickupHumLoop;
        private AudioClip[] _clipCanyonGroans;
        private AudioClip _clipJetpackLoop;
        private AudioClip _clipAmbientWindLoop;

        private Material _softGlowMat;
        private Material _smokeMat;
        private Material _hdFogCloudMat;
        private ParticleSystem _interactiveFogPs;
        private ParticleSystem.Particle[] _fogParticles;
        private ParticleSystem _kneeMistPs;
        private ParticleSystem.Particle[] _kneeMistParticles;
        private Transform _trackedPlayerRoot;
        private readonly List<ExpandingRing> _rings = new List<ExpandingRing>();
        private readonly List<FlashLight> _flashes = new List<FlashLight>();

        private void Awake()
        {
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _sfx.spatialBlend = 0f;
            _sfx.volume = 0.80f;
            _sfx.priority = 48;

            _hitSfx = gameObject.AddComponent<AudioSource>();
            _hitSfx.playOnAwake = false;
            _hitSfx.spatialBlend = 0f;
            _hitSfx.volume = 0.86f;
            _hitSfx.priority = 24;

            _musicDeckA = gameObject.AddComponent<AudioSource>();
            _musicDeckA.playOnAwake = false;
            _musicDeckA.loop = true;
            _musicDeckA.spatialBlend = 0f;
            _musicDeckA.volume = 0f;
            _musicDeckA.priority = 16;

            _musicDeckB = gameObject.AddComponent<AudioSource>();
            _musicDeckB.playOnAwake = false;
            _musicDeckB.loop = true;
            _musicDeckB.spatialBlend = 0f;
            _musicDeckB.volume = 0f;
            _musicDeckB.priority = 16;

            _musicStingerSource = gameObject.AddComponent<AudioSource>();
            _musicStingerSource.playOnAwake = false;
            _musicStingerSource.loop = false;
            _musicStingerSource.spatialBlend = 0f;
            _musicStingerSource.volume = 0.54f;
            _musicStingerSource.priority = 12;

            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.loop = true;
            _ambientSource.spatialBlend = 0f;
            _ambientSource.volume = 0.11f;

            _jetpackSource = gameObject.AddComponent<AudioSource>();
            _jetpackSource.loop = true;
            _jetpackSource.spatialBlend = 0f;
            _jetpackSource.volume = 0f;

            _clipRepeater = LoadOrSynth("Kenney/Sounds/blaster_repeater", 920f, 340f, 0.09f, 0.24f);
            _clipJump = LoadOrSynth("Kenney/Sounds/jump_a", 240f, 540f, 0.14f, 0.20f);
            _clipLand = LoadOrSynth("Kenney/Sounds/land", 140f, 70f, 0.09f, 0.20f);
            _clipUpgrade = LoadOrSynth("Kenney/Sounds/weapon_change", 440f, 880f, 0.22f, 0.25f);

            // 6 non-repeating real gravel footsteps
            _clipFootsteps = new AudioClip[6];
            for (int i = 0; i < 6; i++)
                _clipFootsteps[i] = LoadRes("RealSfx/step_gravel_" + (i + 1)) ?? SynthFootstep(105f + i * 7f, 0.92f + i * 0.03f);

            // 6 cinema-mastered sub-bass Pulse Carbine rifle shots (3 standard + 3 rapid)
            _clipRifleShots = new AudioClip[3];
            _clipRifleRapidShots = new AudioClip[3];
            for (int i = 0; i < 3; i++)
            {
                _clipRifleShots[i] = LoadRes("RealSfx/rifle_punch_" + (i + 1)) ?? SynthPunchyPulseCarbine(i, false);
                _clipRifleRapidShots[i] = LoadRes("RealSfx/rifle_rapid_" + (i + 1)) ?? SynthPunchyPulseCarbine(i, true);
            }

            // 3 earth-shaking close explosions + distant canyon thunder rumble
            _clipExplosionsClose = new AudioClip[3];
            for (int i = 0; i < 3; i++)
                _clipExplosionsClose[i] = LoadRes("RealSfx/explosion_close_" + (i + 1))
                    ?? LoadRes("RealSfx/explosion_boom")
                    ?? SynthLayeredExplosion();
            _clipExplosionDistant = LoadRes("RealSfx/explosion_distant_rumble") ?? _clipExplosionsClose[0];

            // Addictive punchy hitmarkers + shield/hull player damage
            _clipHitmarkerBody = LoadRes("RealSfx/hitmarker_body") ?? SynthTactileHitmarker();
            _clipHitmarkerCrit = LoadRes("RealSfx/hitmarker_crit") ?? SynthCritShatter();
            _clipHitmarkerKill = LoadRes("RealSfx/hitmarker_kill") ?? _clipHitmarkerCrit;
            _clipHitMetalLight = SynthDampedArmorImpact(false);
            _clipHitMetalBoss = SynthDampedArmorImpact(true);
            _clipShieldDeflect = SynthShieldRicochet();

            _clipPlayerShieldHit = LoadRes("RealSfx/player_shield_hit") ?? SynthShieldRicochet();
            _clipPlayerShieldBreak = LoadRes("RealSfx/player_shield_break") ?? SynthCritShatter();
            _clipPlayerHullHit = LoadRes("RealSfx/player_hull_hit") ?? SynthDampedArmorImpact(true);

            _clipNoGrapple = SynthGrappleWhiff();
            _clipTurretRepair = SynthTurretWrench();
            _clipDoorSlide = SynthHydraulicDoorSlide();
            _clipRockTumble = LoadRes("RealSfx/arch_rock_tumble") ?? _clipDoorSlide;
            _clipReloadEject = LoadRes("RealSfx/reload_eject") ?? _clipUpgrade;
            _clipReloadInsert = LoadRes("RealSfx/reload_insert") ?? _clipUpgrade;
            _clipReloadRack = LoadRes("RealSfx/reload_rack") ?? _clipUpgrade;
            _clipEnemyMelee = LoadRes("RealSfx/enemy_melee_strike") ?? _clipPlayerHullHit;
            _clipDroneDiveScream = LoadRes("RealSfx/drone_dive_scream") ?? _clipSpaceshipFlybyWhoosh;
            _clipDashWhoosh = SynthDashWhoosh();
            _clipGrenadeThrow = SynthSweep(360f, 180f, 0.14f, 0.28f);
            _clipGrenadeBounce = SynthSweep(920f, 640f, 0.06f, 0.26f);

            // Bespoke Dark Sci-Fi Mystery & Battle Score (Interstellar / Destiny / Dune vibe!)
            _clipOpeningArrivalMusic = LoadRes("RealSfx/music_opening_arrival");
            _clipMusicBedCalm = LoadRes("RealSfx/music_bed_calm");
            _clipMusicBedCombat = LoadRes("RealSfx/music_bed_combat");
            AudioClip fallbackBoss = LoadRes("RealSfx/music_bed_boss");
            _clipMusicBossGround = LoadRes("RealSfx/music_boss_ground") ?? fallbackBoss;
            _clipMusicBossAerial = LoadRes("RealSfx/music_boss_aerial") ?? fallbackBoss;
            _clipMusicBossMulti = LoadRes("RealSfx/music_boss_multi") ?? fallbackBoss;

            // Far-Edge Environmental Storytelling Themes (Sanctum & Horizon Spire — zero nearby collisions!)
            AudioClip defaultDoor = LoadRes("RealSfx/music_room_sanctum") ?? LoadRes("RealSfx/music_door_reveal") ?? SynthCinematicStinger(true, true);
            AudioClip spireTheme = LoadRes("RealSfx/music_room_spire") ?? defaultDoor;
            _clipDoorRevealStinger = defaultDoor;
            _clipRoomRevealThemes = new[] { defaultDoor, spireTheme };

            // Modern Dark Sci-Fi Transition Cues
            AudioClip ws1 = LoadRes("RealSfx/music_wave_start_1") ?? LoadRes("RealSfx/music_wave_start") ?? SynthCinematicStinger(false, false);
            AudioClip ws2 = LoadRes("RealSfx/music_wave_start_2") ?? ws1;
            _clipWaveStartStingers = new[] { ws1, ws2 };
            _clipWaveClearStinger = LoadRes("RealSfx/music_wave_clear") ?? SynthCinematicStinger(true, false);
            _clipBossArriveStinger = LoadRes("RealSfx/music_boss_arrive") ?? SynthBossBrassHorn();
            _clipBossDefeatStinger = LoadRes("RealSfx/music_boss_defeat") ?? _clipWaveClearStinger;

            // Spaceship Engines, Flyby Whooshes & Dedicated Boss Sound Suite
            _clipEnemyLaser = SynthEnemyLaser(520f, 150f, 0.16f);
            _clipEnemyHeavyCannon = SynthEnemyHeavyCannon();
            _clipSpaceshipEngineLoop = LoadRes("RealSfx/spaceship_engine_loop") ?? LoadRes("RealSfx/drone_turbine_loop") ?? SynthDroneTurbineWhir();
            _clipBossDreadnoughtLoop = LoadRes("RealSfx/boss_dreadnought_loop") ?? _clipSpaceshipEngineLoop;
            _clipSpaceshipFlybyWhoosh = LoadRes("RealSfx/spaceship_flyby_whoosh") ?? _clipDashWhoosh;
            _clipBossStomp = LoadRes("RealSfx/boss_stomp") ?? SynthDampedArmorImpact(true);
            _clipBossPhaseRoar = LoadRes("RealSfx/boss_phase_roar") ?? SynthBossBrassHorn();
            _clipBossTeleport = LoadRes("RealSfx/boss_teleport") ?? _clipDashWhoosh;
            _clipBossCataclysm = LoadRes("RealSfx/boss_cataclysm") ?? _clipExplosionsClose[0];
            _clipBossSiren = SynthBossDiveSiren();

            // Rich Living World Ambience
            _clipGeneratorHumLoop = LoadRes("RealSfx/generator_reactor_loop") ?? SynthFieldGeneratorHum();
            _clipPickupHumLoop = LoadRes("RealSfx/pickup_crystal_loop") ?? SynthCrystallinePickupHum();
            AudioClip cg1 = LoadRes("RealSfx/ambient_canyon_groan_1");
            AudioClip cg2 = LoadRes("RealSfx/ambient_canyon_groan_2");
            _clipCanyonGroans = (cg1 != null && cg2 != null) ? new[] { cg1, cg2 } : (cg1 != null ? new[] { cg1 } : new AudioClip[0]);

            _clipJetpackLoop = LoadRes("RealSfx/jetpack_thrust_loop") ?? SynthNoiseLoop(2.0f, 0.45f, true);
            _clipAmbientWindLoop = LoadRes("RealSfx/mars_wind_loop") ?? SynthNoiseLoop(4.0f, 0.22f, false);

            _ambientSource.clip = _clipAmbientWindLoop;
            _ambientSource.Play();

            _jetpackSource.clip = _clipJetpackLoop;
            _jetpackSource.Play();

            // Underscore stays silent until the Opening Arrival sequence finishes (ZERO startup audio churn!)
            _underscoreArmed = false;

            BuildParticleMaterials();
        }

        private static AudioClip LoadRes(string path)
        {
            return Resources.Load<AudioClip>(path);
        }

        private void BuildParticleMaterials()
        {
            Texture2D softDisc = CreateRadialSoftTexture(64);
            Shader addShader = Shader.Find("Legacy Shaders/Particles/Additive");
            if (addShader == null) addShader = Shader.Find("Particles/Standard Unlit");
            if (addShader == null) addShader = Shader.Find("Sprites/Default");
            _softGlowMat = new Material(addShader);
            _softGlowMat.mainTexture = softDisc;

            Shader alphaShader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
            if (alphaShader == null) alphaShader = Shader.Find("Sprites/Default");
            _smokeMat = new Material(alphaShader);
            _smokeMat.mainTexture = softDisc;

            // High-Definition multi-octave wispy FBM cloud sprite for dense interactive ground fog!
            _hdFogCloudMat = new Material(alphaShader);
            _hdFogCloudMat.mainTexture = CreateHdCloudFogTexture(256);
        }

        private void Update()
        {
            float now = Time.time;
            float dt = Time.deltaTime;

            UpdateMusicDirector(now, dt);
            UpdateDroneAudioBudget(dt);
            UpdateAmbientCanyonGroans(now);

            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                var r = _rings[i];
                float age = now - r.BornAt;
                if (age >= r.Duration || r.Line == null)
                {
                    if (r.Line != null) Destroy(r.Line.gameObject);
                    _rings.RemoveAt(i);
                    continue;
                }
                float t = age / r.Duration;
                float eased = 1f - (1f - t) * (1f - t);
                float rad = Mathf.Lerp(0.8f, r.MaxRadius, eased);
                float width = Mathf.Lerp(0.65f, 0.04f, t);
                r.Line.startWidth = width;
                r.Line.endWidth = width;

                Color c = new Color(r.BaseColor.r, r.BaseColor.g, r.BaseColor.b, 1f - t);
                r.Line.startColor = c;
                r.Line.endColor = c;

                int segs = r.Line.positionCount;
                for (int s = 0; s < segs; s++)
                {
                    float a = (s / (float)(segs - 1)) * Mathf.PI * 2f;
                    r.Line.SetPosition(s, r.Center + new Vector3(Mathf.Cos(a) * rad, 0.35f, Mathf.Sin(a) * rad));
                }
            }

            for (int i = _flashes.Count - 1; i >= 0; i--)
            {
                var f = _flashes[i];
                float age = now - f.BornAt;
                if (age >= f.Duration || f.Light == null)
                {
                    if (f.Light != null) Destroy(f.Light.gameObject);
                    _flashes.RemoveAt(i);
                    continue;
                }
                float t = 1f - (age / f.Duration);
                f.Light.intensity = f.StartIntensity * t * t;
            }
        }

        // ==================== DYNAMIC MUSIC DIRECTOR & SINGLE-CHANNEL QUEUE ====================

        public void PlayOpeningArrivalMusic()
        {
            // Clean reset: ONLY the single 13s Opening Arrival piece plays — zero underscore churn!
            _stingerQueue.Clear();
            _currentStingerTag = "opening_arrival";
            _underscoreArmed = false;
            if (_musicDeckA != null) { _musicDeckA.Stop(); _musicDeckA.volume = 0f; }
            if (_musicDeckB != null) { _musicDeckB.Stop(); _musicDeckB.volume = 0f; }
            if (_musicStingerSource != null && _clipOpeningArrivalMusic != null)
            {
                _musicStingerSource.Stop();
                _musicStingerSource.clip = _clipOpeningArrivalMusic;
                _musicStingerSource.volume = 0.58f;
                _musicStingerSource.Play();
                _stingerCooldownUntil = Time.time + _clipOpeningArrivalMusic.length + 0.5f;
            }
        }

        public void SetCombatMusicState(bool inCombat, int groundBossCount, int aerialBossCount, bool inIntermission)
        {
            // Wait until opening arrival finishes (or combat explicitly begins after opening) before raising underscore!
            if (!_underscoreArmed)
            {
                if (!inCombat && _musicStingerSource != null && _musicStingerSource.isPlaying && _currentStingerTag == "opening_arrival")
                    return;
                _underscoreArmed = true;
                _currentIntensity = MusicIntensity.Calm;
                AudioClip startBed = GetBedClipForIntensity(inCombat ? MusicIntensity.Combat : MusicIntensity.Calm);
                _currentIntensity = inCombat ? MusicIntensity.Combat : MusicIntensity.Calm;
                if (startBed != null && _musicDeckA != null)
                {
                    _musicDeckA.clip = startBed;
                    _musicDeckA.volume = 0f;
                    _musicDeckA.Play();
                    _deckAActive = true;
                    _deckBlend = 1f;
                }
                return;
            }

            int totalBosses = groundBossCount + aerialBossCount;
            MusicIntensity target;
            if (totalBosses >= 2) target = MusicIntensity.BossMulti;
            else if (groundBossCount >= 1) target = MusicIntensity.BossGround;
            else if (aerialBossCount >= 1) target = MusicIntensity.BossAerial;
            else if (inCombat && !inIntermission) target = MusicIntensity.Combat;
            else target = MusicIntensity.Calm;

            if (target == _currentIntensity) return;

            _currentIntensity = target;
            AudioClip nextClip = GetBedClipForIntensity(target);
            if (nextClip == null) return;

            AudioSource incoming = _deckAActive ? _musicDeckB : _musicDeckA;
            if (incoming.clip != nextClip)
            {
                incoming.clip = nextClip;
                incoming.time = 0f;
            }
            if (!incoming.isPlaying) incoming.Play();
            _deckAActive = !_deckAActive;
        }

        private AudioClip GetBedClipForIntensity(MusicIntensity m)
        {
            if (m == MusicIntensity.BossMulti) return _clipMusicBossMulti ?? _clipMusicBossGround ?? _clipMusicBedCombat;
            if (m == MusicIntensity.BossGround) return _clipMusicBossGround ?? _clipMusicBedCombat;
            if (m == MusicIntensity.BossAerial) return _clipMusicBossAerial ?? _clipMusicBedCombat;
            if (m == MusicIntensity.Combat) return _clipMusicBedCombat ?? _clipMusicBedCalm;
            return _clipMusicBedCalm;
        }

        private float GetTargetBedVolume(MusicIntensity m)
        {
            if (m == MusicIntensity.BossMulti) return 0.44f;
            if (m == MusicIntensity.BossGround || m == MusicIntensity.BossAerial) return 0.40f;
            if (m == MusicIntensity.Combat) return 0.28f;
            return 0.20f;
        }

        /// <summary>
        /// Strict voice-capped drone engine mixer: at most the 2 closest small drones are audible at once
        /// (with gentle 1/sqrt(n) scaling) so 6 stacked overhead drones NEVER overpower the mix!
        /// </summary>
        private void UpdateDroneAudioBudget(float dt)
        {
            if (_droneAudioEntries.Count == 0 || _trackedPlayerRoot == null) return;
            Vector3 pPos = _trackedPlayerRoot.position;

            // Prune destroyed drones
            for (int i = _droneAudioEntries.Count - 1; i >= 0; i--)
            {
                if (_droneAudioEntries[i].Source == null || _droneAudioEntries[i].Tr == null)
                    _droneAudioEntries.RemoveAt(i);
            }

            // Rank non-boss flyers by distance so only the 2 nearest produce engine hum
            var smallFlyers = new List<DroneAudioEntry>();
            for (int i = 0; i < _droneAudioEntries.Count; i++)
            {
                var d = _droneAudioEntries[i];
                if (d.IsBossEngine)
                {
                    d.Source.volume = Mathf.MoveTowards(d.Source.volume, d.BaseVol, 1.5f * dt);
                }
                else
                {
                    smallFlyers.Add(d);
                }
            }

            smallFlyers.Sort((a, b) =>
                (a.Tr.position - pPos).sqrMagnitude.CompareTo((b.Tr.position - pPos).sqrMagnitude));

            int maxAudible = Mathf.Min(2, smallFlyers.Count);
            float stackDiv = maxAudible > 1 ? 0.72f : 1.0f;
            for (int i = 0; i < smallFlyers.Count; i++)
            {
                float targetVol = (i < maxAudible) ? (smallFlyers[i].BaseVol * stackDiv) : 0f;
                smallFlyers[i].Source.volume = Mathf.MoveTowards(smallFlyers[i].Source.volume, targetVol, 2.2f * dt);
            }
        }

        private void UpdateMusicDirector(float now, float dt)
        {
            // 1. Strictly single-voice queued stinger playback with 0.70s natural musical breath gap!
            if (_musicStingerSource != null)
            {
                if (!_musicStingerSource.isPlaying)
                {
                    if (_stingerQueue.Count > 0 && now >= _stingerCooldownUntil)
                    {
                        QueuedMusicCue cue = _stingerQueue.Dequeue();
                        if (cue.Clip != null)
                        {
                            _currentStingerTag = cue.Tag;
                            _musicStingerSource.clip = cue.Clip;
                            _musicStingerSource.volume = cue.Volume;
                            _musicStingerSource.Play();
                            // Reserve 0.75s breathing silence after this cue ends before next cue starts!
                            _stingerCooldownUntil = now + cue.Clip.length + 0.75f;
                        }
                    }
                    else if (now >= _stingerCooldownUntil)
                    {
                        _currentStingerTag = "";
                    }
                }
            }

            // 2. Smoothly duck underscore decks while a transition stinger is breathing
            bool stingerActive = (_musicStingerSource != null && _musicStingerSource.isPlaying);
            float targetDuck = stingerActive ? 0.30f : 1.0f;
            _musicDuckGain = Mathf.MoveTowards(_musicDuckGain, targetDuck, (stingerActive ? 2.4f : 0.85f) * dt);

            // 3. Smooth 2.8-second orchestral crossfade between Deck A and Deck B
            float targetBlend = _deckAActive ? 1f : 0f;
            _deckBlend = Mathf.MoveTowards(_deckBlend, targetBlend, 0.36f * dt);

            float masterBedVol = _underscoreArmed ? (GetTargetBedVolume(_currentIntensity) * _musicDuckGain) : 0f;
            if (_musicDeckA != null)
            {
                _musicDeckA.volume = masterBedVol * _deckBlend;
                if (_deckBlend <= 0.005f && _musicDeckA.isPlaying) _musicDeckA.Pause();
            }
            if (_musicDeckB != null)
            {
                _musicDeckB.volume = masterBedVol * (1f - _deckBlend);
                if (_deckBlend >= 0.995f && _musicDeckB.isPlaying) _musicDeckB.Pause();
            }
        }

        private void EnqueueMusicStinger(AudioClip clip, float volume, string tag, bool allowDuplicate = false)
        {
            if (clip == null) return;
            if (!allowDuplicate)
            {
                if (_currentStingerTag == tag) return;
                foreach (var existing in _stingerQueue)
                    if (existing.Tag == tag) return;
            }
            if (_stingerQueue.Count >= 3) return;
            _stingerQueue.Enqueue(new QueuedMusicCue { Clip = clip, Volume = volume, Tag = tag });
        }

        private void UpdateAmbientCanyonGroans(float now)
        {
            if (_trackedPlayerRoot == null || _clipCanyonGroans == null || _clipCanyonGroans.Length == 0) return;
            if (now < _nextCanyonGroanAt) return;
            _nextCanyonGroanAt = now + UnityEngine.Random.Range(12f, 22f);

            AudioClip clip = _clipCanyonGroans[UnityEngine.Random.Range(0, _clipCanyonGroans.Length)];
            if (clip == null) return;
            float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float dist = UnityEngine.Random.Range(26f, 52f);
            Vector3 pos = _trackedPlayerRoot.position + new Vector3(Mathf.Cos(ang) * dist, UnityEngine.Random.Range(2f, 9f), Mathf.Sin(ang) * dist);
            PlaySpatial3D(clip, pos, 0.18f, 18f, 90f, 0.85f, 1.05f, 0.3f);
        }

        // ==================== AUDIO API ====================

        public void SetJetpackThrusting(bool active, float dt)
        {
            if (_jetpackSource == null) return;
            float targetVol = active ? 0.46f : 0f;
            _jetpackSource.volume = Mathf.MoveTowards(_jetpackSource.volume, targetVol, 3.2f * dt);
            _jetpackSource.pitch = active ? Mathf.Lerp(_jetpackSource.pitch, 1.18f, 5f * dt) : 0.85f;
        }

        public void PlayFootstep(bool sprinting)
        {
            if (_clipFootsteps == null || _clipFootsteps.Length == 0) return;
            int pick = UnityEngine.Random.Range(0, _clipFootsteps.Length);
            if (pick == _lastFootstepIdx) pick = (pick + 1 + UnityEngine.Random.Range(0, 3)) % _clipFootsteps.Length;
            _lastFootstepIdx = pick;
            var clip = _clipFootsteps[pick];
            if (clip != null)
            {
                _sfx.pitch = UnityEngine.Random.Range(0.88f, 1.14f);
                float vol = (sprinting ? 0.56f : 0.36f) * UnityEngine.Random.Range(0.86f, 1.12f);
                _sfx.PlayOneShot(clip, vol);
                _sfx.pitch = 1f;
            }
        }

        public void PlayBlaster(bool rapid)
        {
            var bank = rapid ? _clipRifleRapidShots : _clipRifleShots;
            if (bank == null || bank.Length == 0) return;
            int idx = UnityEngine.Random.Range(0, bank.Length);
            if (idx == _lastShotIdx) idx = (idx + 1) % bank.Length;
            _lastShotIdx = idx;
            _sfx.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
            _sfx.PlayOneShot(bank[idx], rapid ? 0.68f : 0.78f);
            _sfx.pitch = 1f;
        }

        public void PlayTurretFireAt(Vector3 pos)
        {
            var clip = (_clipRifleRapidShots != null && _clipRifleRapidShots.Length > 0)
                ? _clipRifleRapidShots[UnityEngine.Random.Range(0, _clipRifleRapidShots.Length)]
                : _clipRepeater;
            if (clip != null) PlaySpatial3D(clip, pos, 0.38f, 8f, 62f, 0.94f, 1.08f, 0.25f);
        }

        public void AttachDroneTurbineLoop(GameObject droneGo, bool isHeavy)
        {
            if (droneGo == null) return;
            AudioClip clip = isHeavy ? _clipBossDreadnoughtLoop : _clipSpaceshipEngineLoop;
            if (clip == null) return;
            var src = droneGo.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.spatialBlend = 1.0f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.dopplerLevel = isHeavy ? 1.4f : 2.1f;
            src.minDistance = isHeavy ? 10f : 4.2f;
            src.maxDistance = isHeavy ? 68f : 28f;
            float baseVol = isHeavy ? 0.26f : 0.11f;
            src.volume = isHeavy ? baseVol : 0f; // Managed dynamically by UpdateDroneAudioBudget!
            src.pitch = (isHeavy ? 0.94f : 1.05f) * UnityEngine.Random.Range(0.92f, 1.10f);
            src.Play();

            _droneAudioEntries.Add(new DroneAudioEntry
            {
                Source = src,
                Tr = droneGo.transform,
                IsBossEngine = isHeavy,
                BaseVol = baseVol
            });
        }

        public void PlaySpaceshipFlybyAt(Vector3 pos)
        {
            if (_clipSpaceshipFlybyWhoosh == null || Time.time - _lastFlybyWhooshAt < 2.2f) return;
            _lastFlybyWhooshAt = Time.time;
            PlaySpatial3D(_clipSpaceshipFlybyWhoosh, pos, 0.44f, 8f, 48f, 0.90f, 1.14f, 1.6f);
        }

        public void AttachGeneratorHumLoop(GameObject genGo)
        {
            if (genGo == null || _clipGeneratorHumLoop == null) return;
            var src = genGo.AddComponent<AudioSource>();
            src.clip = _clipGeneratorHumLoop;
            src.loop = true;
            src.spatialBlend = 1.0f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = 3.5f;
            src.maxDistance = 20f;
            src.volume = 0.18f;
            src.pitch = UnityEngine.Random.Range(0.94f, 1.06f);
            src.Play();
        }

        public void AttachPickupHumLoop(GameObject pickupGo, float pitch = 1.0f)
        {
            if (pickupGo == null || _clipPickupHumLoop == null) return;
            var src = pickupGo.AddComponent<AudioSource>();
            src.clip = _clipPickupHumLoop;
            src.loop = true;
            src.spatialBlend = 1.0f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = 1.6f;
            src.maxDistance = 10f;
            src.volume = 0.12f;
            src.pitch = pitch;
            src.Play();
        }

        public void PlayEnemyHurt() { if (_clipHitmarkerBody != null) _hitSfx.PlayOneShot(_clipHitmarkerBody, 0.78f); }

        public void PlayArmorHit(Vector3 pos, bool heavyOrBoss)
        {
            // 1. Addictive punchy COD/Apex hitmarker with rapid-hit pitch streak escalation!
            if (Time.time - _lastHitTime < 0.45f) _hitStreak = Mathf.Min(10, _hitStreak + 1);
            else _hitStreak = 0;
            _lastHitTime = Time.time;

            if (_clipHitmarkerBody != null)
            {
                _hitSfx.pitch = Mathf.Clamp(0.97f + _hitStreak * 0.018f + UnityEngine.Random.Range(-0.02f, 0.02f), 0.94f, 1.18f);
                _hitSfx.PlayOneShot(_clipHitmarkerBody, heavyOrBoss ? 0.94f : 0.84f);
                _hitSfx.pitch = 1f;
            }
            // 2. True 3D distance-attenuated armor plate impact right at the hit point!
            var clip = heavyOrBoss ? _clipHitMetalBoss : _clipHitMetalLight;
            if (clip != null) PlaySpatial3D(clip, pos, heavyOrBoss ? 0.96f : 0.74f, 9f, 82f, 0.92f, 1.08f, 0.2f);
        }

        public void PlayCritHit()
        {
            _lastHitTime = Time.time;
            if (_clipHitmarkerCrit != null)
            {
                _hitSfx.pitch = UnityEngine.Random.Range(0.98f, 1.06f);
                _hitSfx.PlayOneShot(_clipHitmarkerCrit, 0.98f);
                _hitSfx.pitch = 1f;
            }
        }

        public void PlayKillConfirm(bool isBoss)
        {
            if (_clipHitmarkerKill != null)
            {
                _hitSfx.pitch = isBoss ? 0.84f : UnityEngine.Random.Range(0.96f, 1.06f);
                _hitSfx.PlayOneShot(_clipHitmarkerKill, isBoss ? 1.0f : 0.88f);
                _hitSfx.pitch = 1f;
            }
        }

        public void PlayShieldBlockedAt(Vector3 pos)
        {
            if (_clipShieldDeflect != null)
            {
                if (_clipHitmarkerBody != null) _hitSfx.PlayOneShot(_clipHitmarkerBody, 0.34f);
                PlaySpatial3D(_clipShieldDeflect, pos, 0.92f, 8f, 68f, 0.94f, 1.08f, 0.25f);
            }
        }

        public void PlayPlayerDamage(bool shieldHit, bool shieldBroke, bool hullHit)
        {
            if (shieldBroke && _clipPlayerShieldBreak != null)
            {
                _sfx.pitch = 1f;
                _sfx.PlayOneShot(_clipPlayerShieldBreak, 0.96f);
            }
            else if (shieldHit && _clipPlayerShieldHit != null)
            {
                _sfx.pitch = UnityEngine.Random.Range(0.94f, 1.06f);
                _sfx.PlayOneShot(_clipPlayerShieldHit, 0.88f);
                _sfx.pitch = 1f;
            }

            if (hullHit && _clipPlayerHullHit != null)
            {
                _sfx.pitch = UnityEngine.Random.Range(0.90f, 1.04f);
                _sfx.PlayOneShot(_clipPlayerHullHit, 0.98f);
                _sfx.pitch = 1f;
            }
        }

        public void PlayPlayerHit() { PlayPlayerDamage(false, false, true); }
        public void PlayNoGrappleClick() { if (_clipNoGrapple != null) _sfx.PlayOneShot(_clipNoGrapple, 0.72f); }
        public void PlayTurretRepair() { if (_clipTurretRepair != null) _sfx.PlayOneShot(_clipTurretRepair, 0.90f); }
        public void PlayDoorSlideOpenAt(Vector3 pos) { if (_clipDoorSlide != null) PlaySpatial3D(_clipDoorSlide, pos, 0.96f, 12f, 70f, 0.95f, 1.05f, 0.2f); }
        public void PlayRockTumbleAt(Vector3 pos) { if (_clipRockTumble != null) PlaySpatial3D(_clipRockTumble, pos, 0.95f, 12f, 80f, 0.92f, 1.06f, 0.2f); }

        private void PlaySpatial3D(
            AudioClip clip,
            Vector3 pos,
            float volume,
            float minDist,
            float maxDist,
            float pitchMin = 0.92f,
            float pitchMax = 1.08f,
            float doppler = 0.35f,
            float spatialBlend = 1.0f,
            float delaySec = 0f)
        {
            if (clip == null) return;
            var go = new GameObject("SpatialSfx3D");
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = volume;
            src.pitch = UnityEngine.Random.Range(pitchMin, pitchMax);
            src.spatialBlend = spatialBlend;
            src.dopplerLevel = doppler;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = minDist;
            src.maxDistance = maxDist;
            if (delaySec > 0.005f) src.PlayDelayed(delaySec);
            else src.Play();
            Destroy(go, clip.length + delaySec + 0.20f);
        }

        public void PlayExplosion()
        {
            if (_clipExplosionsClose != null && _clipExplosionsClose.Length > 0)
                _sfx.PlayOneShot(_clipExplosionsClose[UnityEngine.Random.Range(0, _clipExplosionsClose.Length)], 0.98f);
        }

        /// <summary>
        /// 2-Layer Cinema Explosion: earth-shaking close/mid shockwave crack + deep canyon-wide rolling rumble
        /// audible across the entire 220m map with natural distance depth!
        /// </summary>
        public void PlayBigExplosionAt(Vector3 pos, float power = 0.95f)
        {
            // Rate-limit overlapping multi-kill explosions so bass never stacks into clipping mud!
            if (Time.time - _lastExplosionAudioAt < 0.18f) return;
            _lastExplosionAudioAt = Time.time;

            AudioClip closeClip = (_clipExplosionsClose != null && _clipExplosionsClose.Length > 0)
                ? _clipExplosionsClose[UnityEngine.Random.Range(0, _clipExplosionsClose.Length)]
                : null;
            float p = Mathf.Clamp(power * 0.80f, 0.44f, 0.82f);
            float dist = _trackedPlayerRoot != null ? Vector3.Distance(_trackedPlayerRoot.position, pos) : 15f;

            // Layer 1: Punchy close/mid detonation crack + controlled sub-punch
            if (closeClip != null)
            {
                float blend = dist < 10f ? 0.72f : 0.96f;
                PlaySpatial3D(closeClip, pos, p, 12f, 120f, 0.92f, 1.08f, 0.2f, blend, 0f);
            }

            // Layer 2: Subtle distant canyon thunder & echo (carries across entire map without overwhelming nearby combat!)
            if (_clipExplosionDistant != null && dist > 18f)
            {
                float speedDelay = Mathf.Clamp(dist / 260f, 0.04f, 0.35f);
                float rumbleVol = Mathf.Clamp(p * 0.62f, 0.28f, 0.56f);
                PlaySpatial3D(_clipExplosionDistant, pos, rumbleVol, 32f, 240f, 0.88f, 1.04f, 0.1f, 0.72f, speedDelay);
            }
        }

        public void PlayEnemyFireAt(Vector3 pos, bool heavy)
        {
            var clip = heavy ? _clipEnemyHeavyCannon : _clipEnemyLaser;
            if (clip != null) PlaySpatial3D(clip, pos, heavy ? 0.84f : 0.56f, 10f, 82f, 0.92f, 1.10f, 0.35f);
        }

        public void PlayEnemyVocalAt(Vector3 pos, bool isBoss)
        {
            if (isBoss && _clipBossSiren != null) PlaySpatial3D(_clipBossSiren, pos, 0.82f, 14f, 95f, 0.90f, 1.06f, 0.4f);
        }

        // Dedicated Boss Sound Suite (NEVER overlaps or spams the music channel!)
        public void PlayBossStompAt(Vector3 pos)
        {
            if (_clipBossStomp != null) PlaySpatial3D(_clipBossStomp, pos, 0.94f, 14f, 95f, 0.88f, 1.05f, 0.15f);
        }

        public void PlayBossTeleportAt(Vector3 pos)
        {
            if (_clipBossTeleport != null) PlaySpatial3D(_clipBossTeleport, pos, 0.92f, 14f, 95f, 0.92f, 1.10f, 0.4f);
        }

        public void PlayBossPhaseAt(Vector3 pos)
        {
            if (_clipBossPhaseRoar != null) PlaySpatial3D(_clipBossPhaseRoar, pos, 0.96f, 22f, 140f, 0.94f, 1.04f, 0.2f, 0.65f);
        }

        public void PlayBossPhase()
        {
            if (_clipBossPhaseRoar != null) _sfx.PlayOneShot(_clipBossPhaseRoar, 0.92f);
        }

        public void PlayBossCataclysmAt(Vector3 pos)
        {
            if (_clipBossCataclysm != null)
                PlaySpatial3D(_clipBossCataclysm, pos, 1.0f, 28f, 220f, 0.95f, 1.03f, 0.15f, 0.42f);
            if (_clipExplosionDistant != null)
                PlaySpatial3D(_clipExplosionDistant, pos, 0.95f, 45f, 280f, 0.82f, 0.94f, 0.1f, 0.50f, 0.18f);
        }

        // Single-Channel Queued Music Transitions (ZERO Overlap!)
        public void PlayWaveStartMusic()
        {
            if (_clipWaveStartStingers == null || _clipWaveStartStingers.Length == 0) return;
            AudioClip clip = _clipWaveStartStingers[_waveStartVariant % _clipWaveStartStingers.Length];
            _waveStartVariant++;
            EnqueueMusicStinger(clip, 0.64f, "wave_start");
        }

        public void PlayWaveClearMusic()
        {
            // If Boss Defeated outro is already playing or queued, let it serve as the round outro cleanly!
            if (_currentStingerTag == "boss_defeat") return;
            foreach (var existing in _stingerQueue)
                if (existing.Tag == "boss_defeat") return;
            EnqueueMusicStinger(_clipWaveClearStinger, 0.66f, "wave_clear");
        }

        public void PlayDoorRevealMusic()
        {
            EnqueueMusicStinger(_clipDoorRevealStinger, 0.56f, "door_reveal", true);
        }

        /// <summary>
        /// Plays a unique 17-25s phrase-aligned environmental storytelling orchestral theme for each unlocked wing/room!
        /// </summary>
        public void PlayRoomRevealMusic(int roomThemeIndex)
        {
            if (_clipRoomRevealThemes == null || _clipRoomRevealThemes.Length == 0)
            {
                PlayDoorRevealMusic();
                return;
            }
            // Never stack a second room reveal while another storytelling track is already breathing!
            if (_currentStingerTag.StartsWith("room_reveal_")) return;
            int idx = Mathf.Abs(roomThemeIndex) % _clipRoomRevealThemes.Length;
            EnqueueMusicStinger(_clipRoomRevealThemes[idx], 0.56f, "room_reveal_" + idx, false);
        }

        public void PlayBossArrivalMusic()
        {
            if (Time.time - _lastBossArrivalCueAt < 18f) return;
            _lastBossArrivalCueAt = Time.time;
            EnqueueMusicStinger(_clipBossArriveStinger, 0.72f, "boss_arrive");
        }

        public void PlayBossDefeatedMusic()
        {
            EnqueueMusicStinger(_clipBossDefeatStinger, 0.72f, "boss_defeat");
        }

        public void PlayJump() { if (_clipJump != null) _sfx.PlayOneShot(_clipJump, 0.45f); }
        public void PlayLand() { if (_clipLand != null) _sfx.PlayOneShot(_clipLand, 0.42f); }
        public void PlayPowerup() { if (_clipUpgrade != null) _sfx.PlayOneShot(_clipUpgrade, 0.82f); }
        public void PlayGrapple() { if (_clipJump != null) _sfx.PlayOneShot(_clipJump, 0.64f); }
        public void PlayDash() { if (_clipDashWhoosh != null) _sfx.PlayOneShot(_clipDashWhoosh, 0.86f); }
        public void PlayReload() { PlayReloadStage(0); }
        public void PlayReloadStage(int stage)
        {
            AudioClip c = stage == 0 ? _clipReloadEject : (stage == 1 ? _clipReloadInsert : _clipReloadRack);
            if (c != null) _sfx.PlayOneShot(c, 0.72f);
        }
        public void PlayEnemyMeleeAt(Vector3 pos)
        {
            if (_clipEnemyMelee != null) PlaySpatial3D(_clipEnemyMelee, pos, 0.88f, 6f, 42f, 0.90f, 1.12f, 0.15f);
        }
        public void PlayDroneDiveScreamAt(Vector3 pos)
        {
            if (_clipDroneDiveScream != null) PlaySpatial3D(_clipDroneDiveScream, pos, 0.72f, 10f, 65f, 0.92f, 1.12f, 1.8f);
        }
        public void PlayBank() { if (_clipUpgrade != null) _sfx.PlayOneShot(_clipUpgrade, 0.88f); }
        public void PlayDeath() { PlayExplosion(); }
        public void PlayGrenadeThrow() { if (_clipGrenadeThrow != null) _sfx.PlayOneShot(_clipGrenadeThrow, 0.72f); }
        public void PlayGrenadeBounceAt(Vector3 pos) { if (_clipGrenadeBounce != null) PlaySpatial3D(_clipGrenadeBounce, pos, 0.68f, 6f, 45f); }

        // ==================== HIGH-FIDELITY PARTICLE VFX ====================

        public void SpawnRealExplosion(Vector3 pos, Color coreColor, float radius = 8f, bool playSound = true)
        {
            if (playSound) PlayBigExplosionAt(pos, Mathf.Clamp(radius / 9f, 0.68f, 1.0f));

            SpawnParticleBurst(pos, "ExplosionFireball", 28, 0.42f, 0.76f, radius * 0.45f, radius * 1.18f,
                radius * 0.28f, radius * 0.60f, 0f,
                Color.white, coreColor, new Color(coreColor.r * 0.6f, coreColor.g * 0.15f, 0.02f, 0f), true);

            SpawnParticleBurst(pos, "ExplosionSparks", 36, 0.45f, 0.95f, radius * 1.1f, radius * 2.5f,
                0.14f, 0.34f, 1.4f,
                new Color(1f, 0.95f, 0.72f), coreColor, new Color(coreColor.r, coreColor.g * 0.3f, 0f, 0f), true);

            SpawnParticleBurst(pos + Vector3.up * 0.5f, "ExplosionSmoke", 18, 0.90f, 1.65f, radius * 0.22f, radius * 0.60f,
                radius * 0.38f, radius * 0.80f, -0.35f,
                new Color(0.28f, 0.24f, 0.22f, 0.80f), new Color(0.14f, 0.13f, 0.14f, 0.46f), new Color(0.08f, 0.08f, 0.09f, 0f), false);

            SpawnShockwave(pos, coreColor, radius * 1.40f);
            ImpulseGroundFogBlast(pos, radius * 2.8f, 15.5f);
            SpawnFlashLight(pos + Vector3.up * 1.0f, coreColor, radius * 2.8f, 9.5f, 0.42f);
        }

        public void SpawnShatterBurst(Vector3 origin, Color color, int count = 14)
        {
            SpawnParticleBurst(origin, "PlasmaSparks", count, 0.25f, 0.55f, 4.5f, 12.5f,
                0.14f, 0.34f, 0.9f,
                Color.white, color, new Color(color.r, color.g, color.b, 0f), true);
            SpawnFlashLight(origin, color, 8f, 3.2f, 0.15f);
        }

        public void SpawnShockwave(Vector3 center, Color color, float maxRadius = 20f)
        {
            var go = new GameObject("EnergyShockwaveRing");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 40;
            lr.useWorldSpace = true;
            lr.material = _softGlowMat != null ? _softGlowMat : new Material(Shader.Find("Sprites/Default"));
            lr.startWidth = 0.65f;
            lr.endWidth = 0.65f;
            lr.startColor = color;
            lr.endColor = color;

            _rings.Add(new ExpandingRing
            {
                Line = lr,
                Center = center,
                BornAt = Time.time,
                Duration = 0.48f,
                MaxRadius = maxRadius,
                BaseColor = color
            });
        }

        public void SpawnJetpackExhaustPuff(Vector3 footPos)
        {
            SpawnParticleBurst(footPos, "JetpackPlume", 4, 0.14f, 0.26f, 2.2f, 4.8f,
                0.28f, 0.55f, 0.25f,
                new Color(0.8f, 0.96f, 1f, 0.9f), new Color(0.18f, 0.78f, 1f, 0.65f), new Color(1f, 0.55f, 0.15f, 0f), true);
        }

        private void SpawnFlashLight(Vector3 pos, Color color, float range, float intensity, float duration)
        {
            var go = new GameObject("BlastLightFlash");
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            _flashes.Add(new FlashLight
            {
                Light = l,
                BornAt = Time.time,
                Duration = duration,
                StartIntensity = intensity
            });
        }

        private void SpawnParticleBurst(
            Vector3 pos,
            string name,
            int count,
            float lifeMin,
            float lifeMax,
            float speedMin,
            float speedMax,
            float sizeMin,
            float sizeMax,
            float gravityMod,
            Color cStart,
            Color cMid,
            Color cEnd,
            bool additive)
        {
            var go = new GameObject(name);
            go.transform.position = pos;

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.15f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.gravityModifier = gravityMod;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count + 4;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(cStart, 0f), new GradientColorKey(cMid, 0.35f), new GradientColorKey(cEnd, 1f) },
                new[] { new GradientAlphaKey(cStart.a, 0f), new GradientAlphaKey(cMid.a, 0.45f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = grad;

            var sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            var curve = new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.25f, 1.0f), new Keyframe(1f, additive ? 0.05f : 1.75f));
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = additive ? _softGlowMat : _smokeMat;

            ps.Play();
            Destroy(go, lifeMax + 0.25f);
        }

        private static Texture2D CreateRadialSoftTexture(int sz)
        {
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            float half = sz * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half + 0.5f) / half;
                    float dy = (y - half + 0.5f) / half;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    float a = d * d * (3f - 2f * d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        // ==================== DENSE 2-LAYER PHYSICS-REACTIVE HD GROUND FOG ====================

        public void AttachCanyonDustAtmosphere(Transform playerRoot)
        {
            if (playerRoot == null) return;
            _trackedPlayerRoot = playerRoot;

            var dustGo = new GameObject("CanyonAtmosphericDust");
            dustGo.transform.SetParent(playerRoot, false);
            dustGo.transform.localPosition = new Vector3(0f, 3.2f, 6f);
            var ps = dustGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 8.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.24f);
            main.startColor = new Color(0.74f, 0.64f, 0.68f, 0.42f);
            main.maxParticles = 280;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 44f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(54f, 11f, 54f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.25f, 0.35f);
            vel.z = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.76f, 0.62f, 0.56f), 0f), new GradientColorKey(new Color(0.48f, 0.58f, 0.82f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.45f, 0.25f), new GradientAlphaKey(0.38f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = _softGlowMat;
            ps.Play();

            // Layer 1: Light, Readable Rolling Canyon Ground Fog (hugs floor below eye-level — clear sightlines!)
            var mistGo = new GameObject("HDInteractiveGroundFog");
            mistGo.transform.SetParent(playerRoot, false);
            mistGo.transform.localPosition = new Vector3(0f, -0.80f, 5f);
            _interactiveFogPs = mistGo.AddComponent<ParticleSystem>();
            _interactiveFogPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var mmain = _interactiveFogPs.main;
            mmain.playOnAwake = false;
            mmain.loop = true;
            mmain.duration = 8f;
            mmain.startLifetime = new ParticleSystem.MinMaxCurve(5.5f, 9.0f);
            mmain.startSpeed = new ParticleSystem.MinMaxCurve(0.30f, 0.85f);
            mmain.startSize = new ParticleSystem.MinMaxCurve(6.5f, 12.5f);
            mmain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            mmain.startColor = new Color(0.78f, 0.86f, 0.96f, 0.54f);
            mmain.maxParticles = 340;
            mmain.simulationSpace = ParticleSystemSimulationSpace.World;
            var mem = _interactiveFogPs.emission;
            mem.rateOverTime = 56.0f;
            var mshape = _interactiveFogPs.shape;
            mshape.shapeType = ParticleSystemShapeType.Box;
            mshape.scale = new Vector3(52f, 2.0f, 52f);
            var mrot = _interactiveFogPs.rotationOverLifetime;
            mrot.enabled = true;
            mrot.z = new ParticleSystem.MinMaxCurve(-0.32f, 0.32f);
            var mcol = _interactiveFogPs.colorOverLifetime;
            mcol.enabled = true;
            var mgrad = new Gradient();
            mgrad.SetKeys(
                new[] { new GradientColorKey(new Color(0.80f, 0.87f, 0.97f), 0f), new GradientColorKey(new Color(0.64f, 0.74f, 0.90f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.42f, 0.22f), new GradientAlphaKey(0.34f, 0.76f), new GradientAlphaKey(0f, 1f) });
            mcol.color = mgrad;
            var mrend = _interactiveFogPs.GetComponent<ParticleSystemRenderer>();
            mrend.sharedMaterial = _hdFogCloudMat;
            mrend.sortMode = ParticleSystemSortMode.Distance;
            _fogParticles = new ParticleSystem.Particle[360];
            _interactiveFogPs.Play();

            // Layer 2: Low Ankle/Knee-High Swirling Vapor (responsive physics wakes underfoot without blocking view!)
            var kneeGo = new GameObject("HDKneeSwirlMist");
            kneeGo.transform.SetParent(playerRoot, false);
            kneeGo.transform.localPosition = new Vector3(0f, -1.25f, 3f);
            _kneeMistPs = kneeGo.AddComponent<ParticleSystem>();
            _kneeMistPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var kmain = _kneeMistPs.main;
            kmain.playOnAwake = false;
            kmain.loop = true;
            kmain.duration = 6f;
            kmain.startLifetime = new ParticleSystem.MinMaxCurve(4.0f, 6.5f);
            kmain.startSpeed = new ParticleSystem.MinMaxCurve(0.22f, 0.65f);
            kmain.startSize = new ParticleSystem.MinMaxCurve(4.2f, 8.2f);
            kmain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            kmain.startColor = new Color(0.82f, 0.89f, 0.98f, 0.58f);
            kmain.maxParticles = 160;
            kmain.simulationSpace = ParticleSystemSimulationSpace.World;
            var kem = _kneeMistPs.emission;
            kem.rateOverTime = 32.0f;
            var kshape = _kneeMistPs.shape;
            kshape.shapeType = ParticleSystemShapeType.Box;
            kshape.scale = new Vector3(28f, 0.85f, 28f);
            var krot = _kneeMistPs.rotationOverLifetime;
            krot.enabled = true;
            krot.z = new ParticleSystem.MinMaxCurve(-0.42f, 0.42f);
            var kcol = _kneeMistPs.colorOverLifetime;
            kcol.enabled = true;
            var kgrad = new Gradient();
            kgrad.SetKeys(
                new[] { new GradientColorKey(new Color(0.84f, 0.90f, 0.98f), 0f), new GradientColorKey(new Color(0.66f, 0.76f, 0.90f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.44f, 0.20f), new GradientAlphaKey(0.36f, 0.76f), new GradientAlphaKey(0f, 1f) });
            kcol.color = kgrad;
            var krend = _kneeMistPs.GetComponent<ParticleSystemRenderer>();
            krend.sharedMaterial = _hdFogCloudMat;
            krend.sortMode = ParticleSystemSortMode.Distance;
            _kneeMistParticles = new ParticleSystem.Particle[180];
            _kneeMistPs.Play();
        }

        public void UpdateInteractiveGroundFog(Vector3 playerPos, Vector3 playerVel, float dt)
        {
            ApplyInteractiveFogLayer(_interactiveFogPs, _fogParticles, playerPos, playerVel, dt, 8.5f, 1.0f);
            ApplyInteractiveFogLayer(_kneeMistPs, _kneeMistParticles, playerPos, playerVel, dt, 6.5f, 1.45f);
        }

        private static void ApplyInteractiveFogLayer(
            ParticleSystem ps,
            ParticleSystem.Particle[] buf,
            Vector3 playerPos,
            Vector3 playerVel,
            float dt,
            float wakeRadius,
            float wakeBoost)
        {
            if (ps == null || buf == null) return;
            int count = ps.GetParticles(buf);
            if (count <= 0) return;

            float speed = new Vector2(playerVel.x, playerVel.z).magnitude;
            Vector3 moveDir = speed > 0.3f ? new Vector3(playerVel.x, 0f, playerVel.z).normalized : Vector3.zero;
            float t = Time.time;

            for (int i = 0; i < count; i++)
            {
                Vector3 p = buf[i].position;
                Vector3 v = buf[i].velocity;

                float windX = Mathf.Sin(p.z * 0.09f + t * 0.55f) * 1.15f + 0.85f;
                float windZ = Mathf.Cos(p.x * 0.09f + t * 0.45f) * 1.15f;
                v.x = Mathf.Lerp(v.x, windX, 1.4f * dt);
                v.z = Mathf.Lerp(v.z, windZ, 1.4f * dt);
                v.y = Mathf.Lerp(v.y, Mathf.Sin(t * 0.9f + i) * 0.14f, 2.0f * dt);

                Vector3 delta = p - playerPos;
                delta.y *= 0.45f;
                float distSq = delta.sqrMagnitude;
                if (distSq < wakeRadius * wakeRadius && distSq > 0.01f)
                {
                    float dist = Mathf.Sqrt(distSq);
                    float falloff = 1f - (dist / wakeRadius);
                    Vector3 radial = new Vector3(delta.x, 0f, delta.z).normalized;
                    Vector3 tangent = new Vector3(-radial.z, 0f, radial.x) * (Vector3.Dot(radial, moveDir) >= 0f ? 1f : -1f);
                    float pushStrength = (3.4f + speed * 1.15f) * falloff * falloff * wakeBoost;
                    v += (radial * pushStrength + tangent * (speed * 0.58f * falloff * wakeBoost) + Vector3.up * (0.85f * falloff)) * dt * 6.5f;
                    buf[i].angularVelocity = Mathf.Clamp(buf[i].angularVelocity + (speed * 5.8f * falloff * wakeBoost) * dt, -85f, 85f);
                }

                buf[i].velocity = v;
            }
            ps.SetParticles(buf, count);
        }

        public void ImpulseGroundFogBlast(Vector3 center, float radius, float strength)
        {
            ApplyBlastToFogLayer(_interactiveFogPs, _fogParticles, center, radius, strength);
            ApplyBlastToFogLayer(_kneeMistPs, _kneeMistParticles, center, radius * 1.1f, strength * 1.25f);
        }

        private static void ApplyBlastToFogLayer(ParticleSystem ps, ParticleSystem.Particle[] buf, Vector3 center, float radius, float strength)
        {
            if (ps == null || buf == null) return;
            int count = ps.GetParticles(buf);
            for (int i = 0; i < count; i++)
            {
                Vector3 delta = buf[i].position - center;
                float d = delta.magnitude;
                if (d < radius && d > 0.05f)
                {
                    float f = 1f - (d / radius);
                    buf[i].velocity += (delta / d) * (strength * f) + Vector3.up * (strength * 0.30f * f);
                }
            }
            ps.SetParticles(buf, count);
        }

        private static Texture2D CreateHdCloudFogTexture(int sz)
        {
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, true);
            Color[] px = new Color[sz * sz];
            float half = sz * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half + 0.5f) / half;
                    float dy = (y - half + 0.5f) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float mask = Mathf.Clamp01(1f - r);
                    mask = mask * mask * (3f - 2f * mask);

                    float u = x / (float)sz;
                    float v = y / (float)sz;
                    float fbm = Mathf.PerlinNoise(u * 4.2f + 2.1f, v * 4.2f + 7.3f) * 0.50f
                              + Mathf.PerlinNoise(u * 8.6f + 13.4f, v * 8.6f + 4.9f) * 0.28f
                              + Mathf.PerlinNoise(u * 17.2f + 29.1f, v * 17.2f + 11.7f) * 0.14f
                              + Mathf.PerlinNoise(u * 34.0f + 5.5f, v * 34.0f + 19.2f) * 0.08f;
                    // Rich sculpted cloud contrast so swirling mist billows clearly read in HDR!
                    float cloud = Mathf.SmoothStep(0.18f, 0.72f, fbm) * mask;
                    float shade = Mathf.Lerp(0.86f, 1.00f, fbm);
                    px[y * sz + x] = new Color(shade, shade, shade, cloud);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // ==================== FALLBACK SYNTHESIZERS ====================

        private static AudioClip SynthPunchyPulseCarbine(int variant, bool rapid)
        {
            const int sr = 44100;
            float dur = rapid ? 0.18f : 0.26f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            var rng = new System.Random(1200 + variant * 73 + (rapid ? 17 : 0));
            float lp = 0f;
            float pitchShift = 0.95f + variant * 0.05f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.26f;
                float crack = (white - lp) * Mathf.Exp(-t * 120f) * 0.95f;
                float kickFreq = Mathf.Lerp(160f * pitchShift, 42f, Mathf.Pow(Mathf.Clamp01(t / 0.08f), 0.6f));
                float kick = Mathf.Sin(2f * Mathf.PI * kickFreq * t) * Mathf.Exp(-t * 24f) * 0.95f;
                float body = lp * Mathf.Exp(-t * (rapid ? 22f : 15f)) * 0.65f;
                data[i] = (float)System.Math.Tanh((crack + kick + body) * 1.45f) * 0.95f;
            }
            var c = AudioClip.Create("PulseCarbine_" + variant, n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthDroneTurbineWhir()
        {
            const int sr = 44100;
            int n = Mathf.RoundToInt(sr * 2.0f);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float hum = Mathf.Sin(2f * Mathf.PI * 160f * t) * 0.40f + Mathf.Sin(2f * Mathf.PI * 320f * t) * 0.25f;
                data[i] = Mathf.Clamp(hum, -0.9f, 0.9f);
            }
            var c = AudioClip.Create("DroneTurbineWhir", n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthFieldGeneratorHum()
        {
            const int sr = 44100;
            int n = Mathf.RoundToInt(sr * 2.0f);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float hum = Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.50f + Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.28f;
                data[i] = Mathf.Clamp(hum, -0.9f, 0.9f);
            }
            var c = AudioClip.Create("FieldGeneratorHum", n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthCrystallinePickupHum()
        {
            const int sr = 44100;
            int n = Mathf.RoundToInt(sr * 2.0f);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float tone = Mathf.Sin(2f * Mathf.PI * 440f * t) * 0.30f + Mathf.Sin(2f * Mathf.PI * 659.25f * t) * 0.22f;
                data[i] = Mathf.Clamp(tone, -0.9f, 0.9f);
            }
            var c = AudioClip.Create("CrystallinePickupHum", n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthCinematicStinger(bool uplifting, bool doorReveal)
        {
            const int sr = 44100;
            float dur = doorReveal ? 3.5f : 4.2f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            float[] chord = doorReveal
                ? new[] { 110f, 164.81f, 220f, 277.18f, 329.63f }
                : (uplifting
                    ? new[] { 130.81f, 196.00f, 261.63f, 329.63f, 392f }
                    : new[] { 98.00f, 146.83f, 196.00f, 233.08f, 293.66f });
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float swell = Mathf.Clamp01(t / 0.35f) * Mathf.Pow(1f - Mathf.Clamp01((t - 0.8f) / (dur - 0.8f)), 1.6f);
                float boom = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(78f, 38f, Mathf.Clamp01(t / 0.6f)) * t) * Mathf.Exp(-t * 2.8f) * 0.55f;
                float pad = 0f;
                for (int k = 0; k < chord.Length; k++)
                    pad += Mathf.Sin(2f * Mathf.PI * chord[k] * t) * (0.24f / (k * 0.2f + 1f));
                data[i] = (float)System.Math.Tanh((boom + pad * swell) * 1.1f) * 0.80f;
            }
            var c = AudioClip.Create("CinematicStinger", n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthTactileHitmarker()
        {
            const int sr = 44100;
            int n = Mathf.RoundToInt(sr * 0.055f);
            float[] data = new float[n];
            var rng = new System.Random(512);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (raw - lp) * 0.35f;
                float tick = lp * Mathf.Exp(-t * 110f) * 0.65f;
                float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(260f, 100f, t / 0.055f) * t) * Mathf.Exp(-t * 72f) * 0.78f;
                data[i] = Mathf.Clamp(tick + thud, -0.96f, 0.96f);
            }
            var c = AudioClip.Create("TactileHitmarker", n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthDampedArmorImpact(bool heavyBoss)
        {
            const int sr = 44100;
            float dur = heavyBoss ? 0.20f : 0.12f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            var rng = new System.Random(heavyBoss ? 881 : 882);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (noise - lp) * (heavyBoss ? 0.18f : 0.28f);
                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(heavyBoss ? 145f : 220f, 48f, t / dur) * t)
                            * Mathf.Exp(-t * (heavyBoss ? 20f : 34f)) * 0.85f;
                float crunch = lp * Mathf.Exp(-t * (heavyBoss ? 24f : 42f)) * 0.58f;
                float dampSteel = Mathf.Sin(2f * Mathf.PI * (heavyBoss ? 520f : 840f) * t)
                                * Mathf.Exp(-t * (heavyBoss ? 48f : 72f)) * 0.22f;
                data[i] = Mathf.Clamp((sub + crunch + dampSteel) * (heavyBoss ? 0.95f : 0.76f), -0.96f, 0.96f);
            }
            var c = AudioClip.Create(heavyBoss ? "ArmorImpactHeavy" : "ArmorImpactLight", n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthGrappleWhiff()
        {
            const int sr = 44100;
            int n = Mathf.RoundToInt(sr * 0.24f);
            float[] data = new float[n];
            var rng = new System.Random(733);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (raw - lp) * 0.22f;
                float zip = lp * Mathf.Exp(-t * 18f) * 0.45f;
                float failTone = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(420f, 150f, t / 0.24f) * t) * Mathf.Exp(-t * 15f) * 0.45f;
                float clunk = (t > 0.14f && t < 0.19f) ? Mathf.Sin(2f * Mathf.PI * 190f * (t - 0.14f)) * Mathf.Exp(-(t - 0.14f) * 55f) * 0.55f : 0f;
                data[i] = Mathf.Clamp(zip + failTone + clunk, -0.95f, 0.95f);
            }
            var c = AudioClip.Create("GrappleWhiff", n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthHydraulicDoorSlide()
        {
            const int sr = 44100;
            int n = Mathf.RoundToInt(sr * 0.85f);
            float[] data = new float[n];
            var rng = new System.Random(419);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Sin(Mathf.Clamp01(t / 0.85f) * Mathf.PI);
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (raw - lp) * 0.14f;
                float hiss = (raw - lp) * Mathf.Exp(-t * 6.5f) * 0.42f;
                float rumble = (Mathf.Sin(2f * Mathf.PI * 74f * t) * 0.45f + lp * 0.55f) * env;
                data[i] = Mathf.Clamp((hiss + rumble) * 0.85f, -0.95f, 0.95f);
            }
            var c = AudioClip.Create("HydraulicDoorSlide", n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthCritShatter()
        {
            const int sr = 44100;
            int n = Mathf.RoundToInt(sr * 0.24f);
            float[] data = new float[n];
            var rng = new System.Random(909);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float snap = (t < 0.015f) ? ((float)(rng.NextDouble() * 2.0 - 1.0) * (1f - t / 0.015f) * 0.7f) : 0f;
                float chime = (Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.45f
                             + Mathf.Sin(2f * Mathf.PI * 2637f * t) * 0.35f
                             + Mathf.Sin(2f * Mathf.PI * 3520f * t) * 0.25f) * Mathf.Exp(-t * 18f);
                float punch = Mathf.Sin(2f * Mathf.PI * 320f * t) * Mathf.Exp(-t * 35f) * 0.4f;
                data[i] = Mathf.Clamp((snap + chime + punch) * 0.88f, -0.98f, 0.98f);
            }
            var c = AudioClip.Create("HitCritShatter", n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthShieldRicochet()
        {
            const int sr = 44100;
            int n = Mathf.RoundToInt(sr * 0.26f);
            float[] data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float p = t / 0.26f;
                float freq = Mathf.Lerp(2650f, 680f, Mathf.Pow(p, 0.65f));
                phase += 2f * Mathf.PI * freq / sr;
                float env = Mathf.Exp(-t * 13f);
                float buzz = Mathf.Sin(2f * Mathf.PI * 180f * t) * 0.25f * Mathf.Exp(-t * 20f);
                data[i] = Mathf.Clamp((Mathf.Sin(phase) * 0.55f + Mathf.Sin(phase * 1.48f) * 0.30f + buzz) * env, -0.95f, 0.95f);
            }
            var c = AudioClip.Create("ShieldDeflect", n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthTurretWrench()
        {
            const int sr = 44100;
            int n = Mathf.RoundToInt(sr * 0.32f);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float pulse = (t < 0.08f || (t > 0.12f && t < 0.20f)) ? 1f : 0f;
                float clack = Mathf.Sin(2f * Mathf.PI * (t > 0.12f ? 1480f : 1120f) * t) * pulse * Mathf.Exp(-((t % 0.12f) * 32f));
                float servo = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(320f, 640f, t / 0.32f) * t) * 0.25f * Mathf.Sin(t / 0.32f * Mathf.PI);
                data[i] = Mathf.Clamp((clack * 0.65f + servo) * 0.85f, -0.95f, 0.95f);
            }
            var c = AudioClip.Create("TurretRepair", n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private AudioClip LoadOrSynth(string resourcePath, float startHz, float endHz, float seconds, float gain)
        {
            AudioClip loaded = Resources.Load<AudioClip>(resourcePath);
            return loaded != null ? loaded : SynthSweep(startHz, endHz, seconds, gain);
        }

        private static AudioClip SynthSweep(float startHz, float endHz, float seconds, float gain)
        {
            const int sr = 22050;
            int len = Mathf.Max(64, Mathf.RoundToInt(sr * seconds));
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float freq = Mathf.Lerp(startHz, endHz, t);
                phase += (2f * Mathf.PI * freq) / sr;
                data[i] = Mathf.Sin(phase) * (1f - t) * (1f - t) * gain;
            }
            var clip = AudioClip.Create("Sweep", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthFootstep(float baseHz, float pitchScale)
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * 0.09f);
            float[] data = new float[len];
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float env = Mathf.Pow(1f - t, 2.4f);
                float noise = (Random.value * 2f - 1f) * 0.7f;
                lp = Mathf.Lerp(lp, noise, 0.25f);
                float thump = Mathf.Sin(2f * Mathf.PI * baseHz * pitchScale * t * (1f - t * 0.4f));
                data[i] = (lp * 0.65f + thump * 0.45f) * env * 0.45f;
            }
            var clip = AudioClip.Create("Footstep", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthDashWhoosh()
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * 0.30f);
            float[] data = new float[len];
            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float env = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.35f);
                float noise = Random.value * 2f - 1f;
                lp = Mathf.Lerp(lp, noise, Mathf.Lerp(0.45f, 0.08f, t));
                float subHz = Mathf.Lerp(175f, 52f, t);
                phase += (2f * Mathf.PI * subHz) / sr;
                data[i] = (lp * 0.55f + Mathf.Sin(phase) * 0.50f) * env * 0.65f;
            }
            var clip = AudioClip.Create("DashWhoosh", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthLayeredExplosion()
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * 0.95f);
            float[] data = new float[len];
            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float punchEnv = Mathf.Pow(1f - t, 3.8f);
                float rumbleEnv = Mathf.Pow(1f - t, 1.7f);
                float noise = Random.value * 2f - 1f;
                lp = Mathf.Lerp(lp, noise, Mathf.Lerp(0.55f, 0.06f, t));
                float subFreq = Mathf.Lerp(95f, 26f, Mathf.Sqrt(t));
                phase += (2f * Mathf.PI * subFreq) / sr;
                float crackle = (Random.value > 0.94f ? (Random.value * 2f - 1f) : 0f) * rumbleEnv * 0.35f;
                float sample = Mathf.Sin(phase) * punchEnv * 0.85f + lp * rumbleEnv * 0.72f + crackle;
                data[i] = Mathf.Clamp(sample * 0.88f, -1f, 1f);
            }
            var clip = AudioClip.Create("LayeredExplosion", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthBossBrassHorn()
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * 1.9f);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float time = i / (float)sr;
                float env = Mathf.Min(1f, time / 0.18f) * Mathf.Pow(1f - t, 1.3f);
                float hz = Mathf.Lerp(73.4f, 65.4f, t);
                float raw = Mathf.Sin(2f * Mathf.PI * hz * time)
                          + 0.65f * Mathf.Sin(2f * Mathf.PI * hz * 2f * time)
                          + 0.42f * Mathf.Sin(2f * Mathf.PI * hz * 3f * time)
                          + 0.25f * Mathf.Sin(2f * Mathf.PI * (hz * 1.015f) * time);
                data[i] = (float)System.Math.Tanh(raw * 0.9f) * env * 0.62f;
            }
            var clip = AudioClip.Create("BossHorn", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthEnemyLaser(float f0, float f1, float seconds)
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * seconds);
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float hz = Mathf.Lerp(f0, f1, t * t);
                phase += (2f * Mathf.PI * hz) / sr;
                float sq = Mathf.Sign(Mathf.Sin(phase)) * 0.35f + Mathf.Sin(phase) * 0.65f;
                data[i] = sq * (1f - t) * 0.44f;
            }
            var clip = AudioClip.Create("EnemyLaser", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthEnemyHeavyCannon()
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * 0.34f);
            float[] data = new float[len];
            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float hz = Mathf.Lerp(180f, 44f, Mathf.Sqrt(t));
                phase += (2f * Mathf.PI * hz) / sr;
                lp = Mathf.Lerp(lp, Random.value * 2f - 1f, 0.28f);
                data[i] = (Mathf.Sin(phase) * 0.7f + lp * 0.5f) * Mathf.Pow(1f - t, 2.0f) * 0.65f;
            }
            var clip = AudioClip.Create("HeavyCannon", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthBossDiveSiren()
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * 0.65f);
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float hz = Mathf.Lerp(480f, 190f, t);
                phase += (2f * Mathf.PI * hz) / sr;
                data[i] = (Mathf.Sin(phase) + 0.35f * Mathf.Sin(phase * 2f)) * Mathf.Sin(t * Mathf.PI) * 0.42f;
            }
            var clip = AudioClip.Create("BossSiren", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthNoiseLoop(float seconds, float gain, bool thruster)
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * seconds);
            float[] data = new float[len];
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float noise = Random.value * 2f - 1f;
                lp = Mathf.Lerp(lp, noise, thruster ? 0.18f : 0.03f);
                float mod = thruster ? (0.85f + 0.15f * Mathf.Sin(t * Mathf.PI * 24f)) : (0.65f + 0.35f * Mathf.Sin(t * Mathf.PI * 2f));
                data[i] = lp * mod * gain;
            }
            var clip = AudioClip.Create(thruster ? "JetpackLoop" : "WindLoop", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
