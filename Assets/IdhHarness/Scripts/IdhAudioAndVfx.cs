using System.Collections.Generic;
using UnityEngine;

namespace IdhHarness
{
    /// <summary>
    /// High-Fidelity Audio, Music & Real ParticleSystem VFX Engine (Frontier Breach v8).
    ///
    /// Audio:
    /// - Synthesized Round-Start Fanfare, Wave-Clear Victory Chords, Boss Arrival Horn
    /// - Continuous subtle alien canyon wind bed + pitch-modulated Jetpack Thruster loop
    /// - Dynamic canyon footsteps (walk/sprint cadence), resonant sci-fi Dash whoosh,
    ///   Grenade throw/bounce/massive layered explosion, 3D spatialized enemy gunfire & mech/boss sounds!
    ///
    /// VFX (Real Unity ParticleSystems + Additive Glow Shaders — NO blocky primitive placeholders!):
    /// - Multi-layer `SpawnRealExplosion`: white-hot fireball -> orange/crimson flame -> smoke plume
    ///   + high-velocity gravity sparks + expanding glowing shockwave ring + dynamic PointLight flash!
    /// - Jetpack downward plasma plume particles
    /// - Animated crackling energy grapple tether + 3D grapple anchor ring
    /// </summary>
    public class IdhAudioAndVfx : MonoBehaviour
    {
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
        private AudioSource _musicSource;
        private AudioSource _ambientSource;
        private AudioSource _jetpackSource;

        private AudioClip _clipBlaster;
        private AudioClip _clipRepeater;
        private AudioClip _clipEnemyHurt;
        private AudioClip _clipEnemyDestroy;
        private AudioClip _clipJump;
        private AudioClip _clipLand;
        private AudioClip _clipUpgrade;

        // Real-world recorded CC0/NASA foley + cinematic music stingers + tactile spatial loops
        private AudioClip[] _clipFootsteps;
        private int _lastFootstepIdx = -1;
        private AudioClip[] _clipRifleShots;
        private AudioClip[] _clipRifleRapidShots;
        private int _lastShotIdx = -1;
        private AudioClip _clipHitmarkerTick;
        private AudioClip _clipHitMetalLight;
        private AudioClip _clipHitMetalBoss;
        private AudioClip _clipHitCritShatter;
        private AudioClip _clipShieldDeflect;
        private AudioClip _clipNoGrapple;
        private AudioClip _clipTurretRepair;
        private AudioClip _clipDoorSlide;
        private AudioClip _clipDashWhoosh;
        private AudioClip _clipBigExplosion;
        private AudioClip _clipGrenadeThrow;
        private AudioClip _clipGrenadeBounce;
        private AudioClip _clipWaveStartMusic;
        private AudioClip _clipWaveClearMusic;
        private AudioClip _clipDoorRevealMusic;
        private AudioClip _clipBossHorn;
        private AudioClip _clipEnemyLaser;
        private AudioClip _clipEnemyHeavyCannon;
        private AudioClip _clipDroneTurbineLoop;
        private AudioClip _clipGeneratorHumLoop;
        private AudioClip _clipPickupHumLoop;
        private AudioClip _clipBossSiren;
        private AudioClip _clipJetpackLoop;
        private AudioClip _clipAmbientWindLoop;

        private Material _softGlowMat;
        private Material _smokeMat;
        private Material _hdFogCloudMat;
        private ParticleSystem _interactiveFogPs;
        private ParticleSystem.Particle[] _fogParticles;
        private readonly List<ExpandingRing> _rings = new List<ExpandingRing>();
        private readonly List<FlashLight> _flashes = new List<FlashLight>();

        private void Awake()
        {
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _sfx.spatialBlend = 0f;
            _sfx.volume = 0.72f;

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.spatialBlend = 0f;
            _musicSource.volume = 0.42f;

            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.loop = true;
            _ambientSource.spatialBlend = 0f;
            _ambientSource.volume = 0.14f;

            _jetpackSource = gameObject.AddComponent<AudioSource>();
            _jetpackSource.loop = true;
            _jetpackSource.spatialBlend = 0f;
            _jetpackSource.volume = 0f;

            // Load real-world recorded CC0 / NASA Perseverance foley + 6 non-repeating gravel footsteps!
            _clipBlaster = LoadOrSynth("Kenney/Sounds/blaster", 680f, 190f, 0.14f, 0.28f);
            _clipRepeater = LoadOrSynth("Kenney/Sounds/blaster_repeater", 920f, 340f, 0.09f, 0.24f);
            _clipEnemyHurt = LoadOrSynth("Kenney/Sounds/enemy_hurt", 320f, 160f, 0.08f, 0.24f);
            _clipEnemyDestroy = LoadOrSynth("Kenney/Sounds/enemy_destroy", 240f, 55f, 0.30f, 0.35f);
            _clipJump = LoadOrSynth("Kenney/Sounds/jump_a", 240f, 540f, 0.14f, 0.20f);
            _clipLand = LoadOrSynth("Kenney/Sounds/land", 140f, 70f, 0.09f, 0.20f);
            _clipUpgrade = LoadOrSynth("Kenney/Sounds/weapon_change", 440f, 880f, 0.22f, 0.25f);

            _clipFootsteps = new AudioClip[6];
            for (int i = 0; i < 6; i++)
                _clipFootsteps[i] = Resources.Load<AudioClip>("RealSfx/step_gravel_" + (i + 1)) ?? SynthFootstep(105f + i * 7f, 0.92f + i * 0.03f);

            // 3 punchy close-mic sci-fi pulse carbine variations (tight chest thump + mechanical bolt + plasma crack!)
            _clipRifleShots = new[] { SynthPunchyPulseCarbine(0, false), SynthPunchyPulseCarbine(1, false), SynthPunchyPulseCarbine(2, false) };
            _clipRifleRapidShots = new[] { SynthPunchyPulseCarbine(0, true), SynthPunchyPulseCarbine(1, true), SynthPunchyPulseCarbine(2, true) };

            _clipHitmarkerTick = SynthTactileHitmarker();
            _clipHitMetalLight = SynthDampedArmorImpact(false);
            _clipHitMetalBoss = SynthDampedArmorImpact(true);
            _clipHitCritShatter = SynthCritShatter();
            _clipShieldDeflect = SynthShieldRicochet();
            _clipNoGrapple = SynthGrappleWhiff();
            _clipTurretRepair = SynthTurretWrench();
            _clipDoorSlide = SynthHydraulicDoorSlide();
            _clipDashWhoosh = SynthDashWhoosh();
            _clipBigExplosion = Resources.Load<AudioClip>("RealSfx/explosion_boom") ?? SynthLayeredExplosion();
            _clipGrenadeThrow = SynthSweep(360f, 180f, 0.14f, 0.22f);
            _clipGrenadeBounce = SynthSweep(920f, 640f, 0.06f, 0.20f);

            // Real CC0 Cinematic Music Transition Stingers (with lush orchestral-synth pad fallbacks!)
            _clipWaveStartMusic = Resources.Load<AudioClip>("RealSfx/music_wave_start") ?? SynthCinematicStinger(false, false);
            _clipWaveClearMusic = Resources.Load<AudioClip>("RealSfx/music_wave_clear") ?? SynthCinematicStinger(true, false);
            _clipDoorRevealMusic = Resources.Load<AudioClip>("RealSfx/music_door_reveal") ?? SynthCinematicStinger(true, true);
            _clipBossHorn = Resources.Load<AudioClip>("RealSfx/music_boss_arrive") ?? SynthBossBrassHorn();

            _clipEnemyLaser = SynthEnemyLaser(520f, 150f, 0.16f);
            _clipEnemyHeavyCannon = SynthEnemyHeavyCannon();
            _clipDroneTurbineLoop = Resources.Load<AudioClip>("RealSfx/drone_turbine_loop") ?? SynthDroneTurbineWhir();
            _clipGeneratorHumLoop = SynthFieldGeneratorHum();
            _clipPickupHumLoop = SynthCrystallinePickupHum();
            _clipBossSiren = SynthBossDiveSiren();
            _clipJetpackLoop = Resources.Load<AudioClip>("RealSfx/jetpack_thrust_loop") ?? SynthNoiseLoop(2.0f, 0.45f, true);
            _clipAmbientWindLoop = Resources.Load<AudioClip>("RealSfx/mars_wind_loop") ?? SynthNoiseLoop(4.0f, 0.22f, false);

            _ambientSource.clip = _clipAmbientWindLoop;
            _ambientSource.Play();

            _jetpackSource.clip = _clipJetpackLoop;
            _jetpackSource.Play();

            BuildParticleMaterials();
        }

        private void BuildParticleMaterials()
        {
            Texture2D softDisc = CreateRadialSoftTexture(64);
            Shader addShader = Shader.Find("Legacy Shaders/Particles/Additive")
                ?? Shader.Find("Particles/Standard Unlit")
                ?? Shader.Find("Sprites/Default");
            _softGlowMat = new Material(addShader);
            _softGlowMat.mainTexture = softDisc;

            Shader alphaShader = Shader.Find("Legacy Shaders/Particles/Alpha Blended")
                ?? Shader.Find("Sprites/Default");
            _smokeMat = new Material(alphaShader);
            _smokeMat.mainTexture = softDisc;

            // High-Definition multi-octave wispy FBM cloud sprite for interactive ground fog!
            _hdFogCloudMat = new Material(alphaShader);
            _hdFogCloudMat.mainTexture = CreateHdCloudFogTexture(256);
        }

        private void Update()
        {
            float now = Time.time;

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

        // ==================== AUDIO API ====================

        public void SetJetpackThrusting(bool active, float dt)
        {
            if (_jetpackSource == null) return;
            float targetVol = active ? 0.42f : 0f;
            _jetpackSource.volume = Mathf.MoveTowards(_jetpackSource.volume, targetVol, 3.2f * dt);
            _jetpackSource.pitch = active ? Mathf.Lerp(_jetpackSource.pitch, 1.18f, 5f * dt) : 0.85f;
        }

        public void PlayFootstep(bool sprinting)
        {
            if (_clipFootsteps == null || _clipFootsteps.Length == 0) return;
            // Randomized non-repeating shuffle selection across 6 distinct real gravel footsteps!
            int pick = UnityEngine.Random.Range(0, _clipFootsteps.Length);
            if (pick == _lastFootstepIdx) pick = (pick + 1 + UnityEngine.Random.Range(0, 3)) % _clipFootsteps.Length;
            _lastFootstepIdx = pick;
            var clip = _clipFootsteps[pick];
            if (clip != null)
            {
                _sfx.pitch = UnityEngine.Random.Range(0.88f, 1.14f);
                float vol = (sprinting ? 0.50f : 0.32f) * UnityEngine.Random.Range(0.85f, 1.12f);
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
            _sfx.pitch = UnityEngine.Random.Range(0.95f, 1.06f);
            _sfx.PlayOneShot(bank[idx], rapid ? 0.58f : 0.72f);
            _sfx.pitch = 1f;
        }

        public void PlayTurretFireAt(Vector3 pos)
        {
            var clip = (_clipRifleRapidShots != null && _clipRifleRapidShots.Length > 0) ? _clipRifleRapidShots[0] : _clipRepeater;
            if (clip != null) PlaySpatial3D(clip, pos, 0.42f, 6f, 55f);
        }

        public void AttachDroneTurbineLoop(GameObject droneGo, bool isHeavy)
        {
            if (droneGo == null || _clipDroneTurbineLoop == null) return;
            var src = droneGo.AddComponent<AudioSource>();
            src.clip = _clipDroneTurbineLoop;
            src.loop = true;
            src.spatialBlend = 1.0f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = isHeavy ? 8f : 4.5f;
            src.maxDistance = isHeavy ? 52f : 34f;
            src.volume = isHeavy ? 0.44f : 0.28f;
            src.pitch = (isHeavy ? 0.78f : 1.05f) * UnityEngine.Random.Range(0.92f, 1.08f);
            src.Play();
        }

        public void AttachGeneratorHumLoop(GameObject genGo)
        {
            if (genGo == null || _clipGeneratorHumLoop == null) return;
            var src = genGo.AddComponent<AudioSource>();
            src.clip = _clipGeneratorHumLoop;
            src.loop = true;
            src.spatialBlend = 1.0f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = 4.0f;
            src.maxDistance = 28.0f;
            src.volume = 0.36f;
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
            src.minDistance = 1.5f;
            src.maxDistance = 12.0f;
            src.volume = 0.22f;
            src.pitch = pitch;
            src.Play();
        }

        public void PlayEnemyHurt() { if (_clipHitmarkerTick != null) _sfx.PlayOneShot(_clipHitmarkerTick, 0.55f); }
        public void PlayArmorHit(Vector3 pos, bool heavyOrBoss)
        {
            // 1. Crisp, tight 2D tactile hitmarker thud (instant confirmation — ZERO pot/pan ringing!)
            if (_clipHitmarkerTick != null)
            {
                _sfx.pitch = UnityEngine.Random.Range(0.95f, 1.06f);
                _sfx.PlayOneShot(_clipHitmarkerTick, heavyOrBoss ? 0.62f : 0.48f);
                _sfx.pitch = 1f;
            }
            // 2. True 3D distance-attenuated metallic armor punch right at the impact point!
            var clip = heavyOrBoss ? _clipHitMetalBoss : _clipHitMetalLight;
            if (clip != null) PlaySpatial3D(clip, pos, heavyOrBoss ? 0.92f : 0.68f, 5f, 68f);
        }
        public void PlayCritHit()
        {
            if (_clipHitCritShatter != null)
            {
                _sfx.pitch = UnityEngine.Random.Range(0.97f, 1.05f);
                _sfx.PlayOneShot(_clipHitCritShatter, 0.78f);
                _sfx.pitch = 1f;
            }
        }
        public void PlayShieldBlockedAt(Vector3 pos)
        {
            if (_clipShieldDeflect != null)
            {
                if (_clipHitmarkerTick != null) _sfx.PlayOneShot(_clipHitmarkerTick, 0.30f);
                PlaySpatial3D(_clipShieldDeflect, pos, 0.85f, 6f, 58f);
            }
        }
        public void PlayNoGrappleClick() { if (_clipNoGrapple != null) _sfx.PlayOneShot(_clipNoGrapple, 0.62f); }
        public void PlayTurretRepair() { if (_clipTurretRepair != null) _sfx.PlayOneShot(_clipTurretRepair, 0.85f); }
        public void PlayDoorSlideOpenAt(Vector3 pos) { if (_clipDoorSlide != null) PlaySpatial3D(_clipDoorSlide, pos, 0.92f, 8f, 55f); }

        private void PlaySpatial3D(AudioClip clip, Vector3 pos, float volume, float minDist, float maxDist)
        {
            var go = new GameObject("SpatialSfx3D");
            go.transform.position = pos;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = volume;
            src.pitch = UnityEngine.Random.Range(0.92f, 1.08f);
            src.spatialBlend = 1.0f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = minDist;
            src.maxDistance = maxDist;
            src.Play();
            Destroy(go, clip.length + 0.12f);
        }
        public void PlayExplosion() { if (_clipBigExplosion != null) _sfx.PlayOneShot(_clipBigExplosion, 0.82f); }
        public void PlayBigExplosionAt(Vector3 pos, float volume = 0.95f)
        {
            if (_clipBigExplosion != null) AudioSource.PlayClipAtPoint(_clipBigExplosion, pos, volume);
        }

        public void PlayEnemyFireAt(Vector3 pos, bool heavy)
        {
            var clip = heavy ? _clipEnemyHeavyCannon : _clipEnemyLaser;
            if (clip != null) AudioSource.PlayClipAtPoint(clip, pos, heavy ? 0.72f : 0.46f);
        }

        public void PlayEnemyVocalAt(Vector3 pos, bool isBoss)
        {
            // Removed annoying beetle-like drone chirps! Regular drones use continuous 3D flight turbine loops;
            // only Bosses emit dramatic deep warning sirens!
            if (isBoss && _clipBossSiren != null) PlaySpatial3D(_clipBossSiren, pos, 0.78f, 10f, 75f);
        }

        public void PlayWaveStartMusic() { if (_clipWaveStartMusic != null) _musicSource.PlayOneShot(_clipWaveStartMusic, 0.90f); }
        public void PlayWaveClearMusic() { if (_clipWaveClearMusic != null) _musicSource.PlayOneShot(_clipWaveClearMusic, 0.95f); }
        public void PlayDoorRevealMusic() { if (_clipDoorRevealMusic != null) _musicSource.PlayOneShot(_clipDoorRevealMusic, 0.85f); }
        public void PlayBossArrivalMusic() { if (_clipBossHorn != null) _musicSource.PlayOneShot(_clipBossHorn, 1.0f); }
        public void PlayJump() { if (_clipJump != null) _sfx.PlayOneShot(_clipJump, 0.42f); }
        public void PlayLand() { if (_clipLand != null) _sfx.PlayOneShot(_clipLand, 0.36f); }
        public void PlayPowerup() { if (_clipUpgrade != null) _sfx.PlayOneShot(_clipUpgrade, 0.75f); }
        public void PlayGrapple() { if (_clipJump != null) _sfx.PlayOneShot(_clipJump, 0.60f); }
        public void PlayDash() { if (_clipDashWhoosh != null) _sfx.PlayOneShot(_clipDashWhoosh, 0.78f); }
        public void PlayPlayerHit() { if (_clipEnemyHurt != null) _sfx.PlayOneShot(_clipEnemyHurt, 0.88f); }
        public void PlayReload() { if (_clipUpgrade != null) _sfx.PlayOneShot(_clipUpgrade, 0.48f); }
        public void PlayBank() { if (_clipWaveClearMusic != null) _sfx.PlayOneShot(_clipUpgrade, 0.85f); }
        public void PlayBossPhase() { if (_clipBossHorn != null) _musicSource.PlayOneShot(_clipBossHorn, 0.85f); }
        public void PlayDeath() { if (_clipBigExplosion != null) _sfx.PlayOneShot(_clipBigExplosion, 0.95f); }
        public void PlayGrenadeThrow() { if (_clipGrenadeThrow != null) _sfx.PlayOneShot(_clipGrenadeThrow, 0.65f); }
        public void PlayGrenadeBounceAt(Vector3 pos) { if (_clipGrenadeBounce != null) AudioSource.PlayClipAtPoint(_clipGrenadeBounce, pos, 0.55f); }

        // ==================== HIGH-FIDELITY PARTICLE VFX ====================

        /// <summary>
        /// Real multi-layer AAA-style explosion (Fireball + Sparks + Smoke Plume + Shockwave Ring + PointLight Flash)!
        /// </summary>
        public void SpawnRealExplosion(Vector3 pos, Color coreColor, float radius = 8f, bool playSound = true)
        {
            if (playSound) PlayBigExplosionAt(pos, Mathf.Clamp(radius / 10f, 0.65f, 1.0f));

            // 1. Expanding incandescent fireball core
            SpawnParticleBurst(pos, "ExplosionFireball", 26, 0.42f, 0.72f, radius * 0.45f, radius * 1.15f,
                radius * 0.25f, radius * 0.55f, 0f,
                Color.white, coreColor, new Color(coreColor.r * 0.6f, coreColor.g * 0.15f, 0.02f, 0f), true);

            // 2. High-velocity incandescent gravity spark shower
            SpawnParticleBurst(pos, "ExplosionSparks", 34, 0.45f, 0.95f, radius * 1.1f, radius * 2.4f,
                0.14f, 0.34f, 1.4f,
                new Color(1f, 0.95f, 0.72f), coreColor, new Color(coreColor.r, coreColor.g * 0.3f, 0f, 0f), true);

            // 3. Rising dark volumetric smoke plume
            SpawnParticleBurst(pos + Vector3.up * 0.5f, "ExplosionSmoke", 16, 0.85f, 1.55f, radius * 0.22f, radius * 0.58f,
                radius * 0.35f, radius * 0.75f, -0.35f,
                new Color(0.28f, 0.24f, 0.22f, 0.75f), new Color(0.14f, 0.13f, 0.14f, 0.42f), new Color(0.08f, 0.08f, 0.09f, 0f), false);

            // 4. Crisp glowing shockwave ring + physics shockwave impulse into HD ground fog!
            SpawnShockwave(pos, coreColor, radius * 1.35f);
            ImpulseGroundFogBlast(pos, radius * 2.4f, 11.5f);

            // 5. Dynamic PointLight blast flash illuminating nearby rocks/walls!
            SpawnFlashLight(pos + Vector3.up * 1.0f, coreColor, radius * 2.6f, 8.5f, 0.38f);
        }

        /// <summary>
        /// Crisp energy spark/shatter burst using real additive ParticleSystem (no primitive cubes!).
        /// </summary>
        public void SpawnShatterBurst(Vector3 origin, Color color, int count = 14)
        {
            SpawnParticleBurst(origin, "PlasmaSparks", count, 0.25f, 0.55f, 4.5f, 12.5f,
                0.14f, 0.34f, 0.9f,
                Color.white, color, new Color(color.r, color.g, color.b, 0f), true);
            SpawnFlashLight(origin, color, 8f, 3.2f, 0.15f);
        }

        /// <summary>
        /// Crisp glowing radial energy ring rendered via smooth LineRenderer (no solid primitive cylinder!).
        /// </summary>
        public void SpawnShockwave(Vector3 center, Color color, float maxRadius = 20f)
        {
            var go = new GameObject("EnergyShockwaveRing");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 40;
            lr.useWorldSpace = true;
            lr.material = _softGlowMat ?? new Material(Shader.Find("Sprites/Default"));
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

        /// <summary>
        /// Downward plasma jetpack thruster exhaust puff beneath the player while boosting!
        /// </summary>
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

        public void AttachCanyonDustAtmosphere(Transform playerRoot)
        {
            if (playerRoot == null) return;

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
            main.startColor = new Color(0.74f, 0.64f, 0.68f, 0.36f);
            main.maxParticles = 260;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = ps.emission;
            em.rateOverTime = 38f;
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
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.42f, 0.25f), new GradientAlphaKey(0.36f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = _softGlowMat;
            ps.Play();

            // Interactive HD Swirling Physics-Reactive Ground Fog!
            // Parts, curls, and shifts around you as you walk, sprint, dash, or detonate grenades through it!
            var mistGo = new GameObject("HDInteractiveGroundFog");
            mistGo.transform.SetParent(playerRoot, false);
            mistGo.transform.localPosition = new Vector3(0f, -0.45f, 4f);
            _interactiveFogPs = mistGo.AddComponent<ParticleSystem>();
            _interactiveFogPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var mmain = _interactiveFogPs.main;
            mmain.playOnAwake = false;
            mmain.loop = true;
            mmain.duration = 8f;
            mmain.startLifetime = new ParticleSystem.MinMaxCurve(6.0f, 10.0f);
            mmain.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.75f);
            mmain.startSize = new ParticleSystem.MinMaxCurve(7.5f, 14.5f);
            mmain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            mmain.startColor = new Color(0.72f, 0.80f, 0.92f, 0.38f);
            mmain.maxParticles = 360;
            mmain.simulationSpace = ParticleSystemSimulationSpace.World;
            var mem = _interactiveFogPs.emission;
            mem.rateOverTime = 56.0f;
            var mshape = _interactiveFogPs.shape;
            mshape.shapeType = ParticleSystemShapeType.Box;
            mshape.scale = new Vector3(68f, 1.8f, 68f);
            var mrot = _interactiveFogPs.rotationOverLifetime;
            mrot.enabled = true;
            mrot.z = new ParticleSystem.MinMaxCurve(-0.30f, 0.30f);
            var mcol = _interactiveFogPs.colorOverLifetime;
            mcol.enabled = true;
            var mgrad = new Gradient();
            mgrad.SetKeys(
                new[] { new GradientColorKey(new Color(0.74f, 0.82f, 0.94f), 0f), new GradientColorKey(new Color(0.58f, 0.68f, 0.84f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.40f, 0.22f), new GradientAlphaKey(0.32f, 0.76f), new GradientAlphaKey(0f, 1f) });
            mcol.color = mgrad;
            var mrend = _interactiveFogPs.GetComponent<ParticleSystemRenderer>();
            mrend.sharedMaterial = _hdFogCloudMat;
            mrend.sortMode = ParticleSystemSortMode.Distance;
            _fogParticles = new ParticleSystem.Particle[380];
            _interactiveFogPs.Play();
        }

        /// <summary>
        /// Real-time fluid-like physics displacement of the HD ground fog!
        /// Walking, sprinting, or [Q] dashing pushes fog billows outward & swirls curling vortices in your wake.
        /// </summary>
        public void UpdateInteractiveGroundFog(Vector3 playerPos, Vector3 playerVel, float dt)
        {
            if (_interactiveFogPs == null || _fogParticles == null) return;
            int count = _interactiveFogPs.GetParticles(_fogParticles);
            if (count <= 0) return;

            float speed = new Vector2(playerVel.x, playerVel.z).magnitude;
            Vector3 moveDir = speed > 0.3f ? new Vector3(playerVel.x, 0f, playerVel.z).normalized : Vector3.zero;
            float t = Time.time;

            for (int i = 0; i < count; i++)
            {
                Vector3 p = _fogParticles[i].position;
                Vector3 v = _fogParticles[i].velocity;

                // Subtle organic curl-noise canyon breeze drift
                float windX = Mathf.Sin(p.z * 0.08f + t * 0.45f) * 0.9f + 0.65f;
                float windZ = Mathf.Cos(p.x * 0.08f + t * 0.38f) * 0.9f;
                v.x = Mathf.Lerp(v.x, windX, 1.4f * dt);
                v.z = Mathf.Lerp(v.z, windZ, 1.4f * dt);
                v.y = Mathf.Lerp(v.y, Mathf.Sin(t * 0.8f + i) * 0.12f, 2.0f * dt);

                // Interactive physics wake around moving player!
                Vector3 delta = p - playerPos;
                delta.y *= 0.45f;
                float distSq = delta.sqrMagnitude;
                const float wakeRadius = 7.5f;
                if (distSq < wakeRadius * wakeRadius && distSq > 0.01f)
                {
                    float dist = Mathf.Sqrt(distSq);
                    float falloff = 1f - (dist / wakeRadius);
                    Vector3 radial = new Vector3(delta.x, 0f, delta.z).normalized;
                    // Radial parting force + tangential vortex curl as you run/dash through the mist!
                    Vector3 tangent = new Vector3(-radial.z, 0f, radial.x) * (Vector3.Dot(radial, moveDir) >= 0f ? 1f : -1f);
                    float pushStrength = (2.8f + speed * 0.95f) * falloff * falloff;
                    v += (radial * pushStrength + tangent * (speed * 0.45f * falloff) + Vector3.up * (0.65f * falloff)) * dt * 6.0f;
                    _fogParticles[i].angularVelocity = Mathf.Clamp(_fogParticles[i].angularVelocity + (speed * 4.5f * falloff) * dt, -65f, 65f);
                }

                _fogParticles[i].velocity = v;
            }
            _interactiveFogPs.SetParticles(_fogParticles, count);
        }

        public void ImpulseGroundFogBlast(Vector3 center, float radius, float strength)
        {
            if (_interactiveFogPs == null || _fogParticles == null) return;
            int count = _interactiveFogPs.GetParticles(_fogParticles);
            for (int i = 0; i < count; i++)
            {
                Vector3 delta = _fogParticles[i].position - center;
                float d = delta.magnitude;
                if (d < radius && d > 0.05f)
                {
                    float f = 1f - (d / radius);
                    _fogParticles[i].velocity += (delta / d) * (strength * f) + Vector3.up * (strength * 0.25f * f);
                }
            }
            _interactiveFogPs.SetParticles(_fogParticles, count);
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

                    // 4-octave FBM wispy billowing cloud detail!
                    float u = x / (float)sz;
                    float v = y / (float)sz;
                    float fbm = Mathf.PerlinNoise(u * 4.2f + 2.1f, v * 4.2f + 7.3f) * 0.50f
                              + Mathf.PerlinNoise(u * 8.6f + 13.4f, v * 8.6f + 4.9f) * 0.28f
                              + Mathf.PerlinNoise(u * 17.2f + 29.1f, v * 17.2f + 11.7f) * 0.14f
                              + Mathf.PerlinNoise(u * 34.0f + 5.5f, v * 34.0f + 19.2f) * 0.08f;
                    float cloud = Mathf.SmoothStep(0.26f, 0.82f, fbm) * mask;
                    float shade = Mathf.Lerp(0.84f, 1.00f, fbm);
                    px[y * sz + x] = new Color(shade, shade, shade, cloud);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static AudioClip SynthPunchyPulseCarbine(int variant, bool rapid)
        {
            // Close-mic AAA sci-fi pulse carbine: crisp mechanical bolt snap + 90Hz chest thump
            // + high-voltage rail discharge + subtle canyon tail! (Zero cheesy arcade laser pew!)
            const int sr = 44100;
            float dur = rapid ? 0.16f : 0.24f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            var rng = new System.Random(1200 + variant * 73 + (rapid ? 17 : 0));
            float lp = 0f, hp = 0f;
            float pitchShift = 0.96f + variant * 0.04f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.26f;
                hp = white - lp;
                // 1. Crisp 10ms close-mic mechanical breech snap & muzzle crack
                float crack = hp * Mathf.Exp(-t * 140f) * 0.85f;
                // 2. Heavy chest-punching ballistic sub-kick (145Hz -> 44Hz)
                float kickFreq = Mathf.Lerp(148f * pitchShift, 44f, Mathf.Pow(Mathf.Clamp01(t / 0.075f), 0.6f));
                float kick = Mathf.Sin(2f * Mathf.PI * kickFreq * t) * Mathf.Exp(-t * 32f) * 0.78f;
                // 3. Tight mid-body punch + subtle sci-fi magnetic coil resonance
                float body = lp * Mathf.Exp(-t * (rapid ? 24f : 17f)) * 0.52f;
                float rail = Mathf.Sin(2f * Mathf.PI * (760f * pitchShift) * t) * Mathf.Exp(-t * 68f) * 0.18f;
                float raw = (crack + kick + body + rail) * 1.15f;
                data[i] = (float)System.Math.Tanh(raw) * 0.88f;
            }
            var c = AudioClip.Create("PulseCarbine_" + variant, n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthDroneTurbineWhir()
        {
            const int sr = 44100;
            float dur = 1.6f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            var rng = new System.Random(305);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float bladePulse = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * 26f * t);
                float whine = Mathf.Sin(2f * Mathf.PI * 290f * t) * 0.26f + Mathf.Sin(2f * Mathf.PI * 580f * t) * 0.14f;
                float air = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (air - lp) * 0.12f;
                data[i] = Mathf.Clamp((whine + lp * 0.45f) * bladePulse * 0.58f, -0.9f, 0.9f);
            }
            var c = AudioClip.Create("DroneTurbineWhir", n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthFieldGeneratorHum()
        {
            const int sr = 44100;
            float dur = 2.0f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float lfo = 0.86f + 0.14f * Mathf.Sin(2f * Mathf.PI * 1.5f * t);
                float hum = Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.48f
                          + Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.26f
                          + Mathf.Sin(2f * Mathf.PI * 180f * t) * 0.12f
                          + Mathf.Sin(2f * Mathf.PI * 240f * t) * 0.06f;
                data[i] = Mathf.Clamp(hum * lfo * 0.65f, -0.9f, 0.9f);
            }
            var c = AudioClip.Create("FieldGeneratorHum", n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthCrystallinePickupHum()
        {
            const int sr = 44100;
            float dur = 2.0f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float shimmer = 0.70f + 0.30f * Mathf.Sin(2f * Mathf.PI * 2.5f * t);
                float tone = Mathf.Sin(2f * Mathf.PI * 440f * t) * 0.32f
                           + Mathf.Sin(2f * Mathf.PI * 659.25f * t) * 0.24f
                           + Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.16f;
                data[i] = Mathf.Clamp(tone * shimmer * 0.55f, -0.9f, 0.9f);
            }
            var c = AudioClip.Create("CrystallinePickupHum", n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthCinematicStinger(bool uplifting, bool doorReveal)
        {
            // Rich Hans-Zimmer-inspired multi-voice cinematic brass/string swell + sub-bass impact!
            const int sr = 44100;
            float dur = doorReveal ? 3.2f : 4.0f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            float[] chord = doorReveal
                ? new[] { 110f, 164.81f, 220f, 277.18f, 329.63f }      // A major cinematic reveal swell
                : (uplifting
                    ? new[] { 130.81f, 196.00f, 261.63f, 329.63f, 392f } // C major triumphant resolution
                    : new[] { 98.00f, 146.83f, 196.00f, 233.08f, 293.66f }); // G minor dramatic wave start
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float p = t / dur;
                float swell = Mathf.Clamp01(t / 0.35f) * Mathf.Pow(1f - Mathf.Clamp01((t - 0.8f) / (dur - 0.8f)), 1.6f);
                // Deep cinematic bass boom on beat 0
                float boom = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(78f, 38f, Mathf.Clamp01(t / 0.6f)) * t) * Mathf.Exp(-t * 2.8f) * 0.55f;
                float pad = 0f;
                for (int k = 0; k < chord.Length; k++)
                {
                    float f = chord[k];
                    pad += (Mathf.Sin(2f * Mathf.PI * f * t) * 0.65f + Mathf.Sin(2f * Mathf.PI * f * 1.004f * t) * 0.35f) * (0.24f / (k * 0.2f + 1f));
                }
                data[i] = (float)System.Math.Tanh((boom + pad * swell) * 1.1f) * 0.78f;
            }
            var c = AudioClip.Create("CinematicStinger", n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthTactileHitmarker()
        {
            // Tight 42ms Call-of-Duty/Apex tactile hitmarker thud-tick (zero metallic ringing!)
            const int sr = 44100;
            int n = Mathf.RoundToInt(sr * 0.042f);
            float[] data = new float[n];
            var rng = new System.Random(512);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (raw - lp) * 0.35f;
                float tick = lp * Mathf.Exp(-t * 115f) * 0.55f;
                float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(260f, 105f, t / 0.042f) * t) * Mathf.Exp(-t * 78f) * 0.65f;
                data[i] = Mathf.Clamp(tick + thud, -0.95f, 0.95f);
            }
            var c = AudioClip.Create("TactileHitmarker", n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthDampedArmorImpact(bool heavyBoss)
        {
            // Heavily damped ballistics-on-steel punch + debris crunch (short decay — NO kitchen pot/pan ring!)
            const int sr = 44100;
            float dur = heavyBoss ? 0.19f : 0.11f;
            int n = Mathf.RoundToInt(sr * dur);
            float[] data = new float[n];
            var rng = new System.Random(heavyBoss ? 881 : 882);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (noise - lp) * (heavyBoss ? 0.18f : 0.28f);
                // Heavy low-end ballistic body punch + damped thick armor plate thud
                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(heavyBoss ? 145f : 220f, 52f, t / dur) * t)
                            * Mathf.Exp(-t * (heavyBoss ? 22f : 38f)) * 0.78f;
                float crunch = lp * Mathf.Exp(-t * (heavyBoss ? 26f : 44f)) * 0.52f;
                float dampSteel = Mathf.Sin(2f * Mathf.PI * (heavyBoss ? 520f : 840f) * t)
                                * Mathf.Exp(-t * (heavyBoss ? 48f : 72f)) * 0.22f;
                data[i] = Mathf.Clamp((sub + crunch + dampSteel) * (heavyBoss ? 0.92f : 0.72f), -0.96f, 0.96f);
            }
            var c = AudioClip.Create(heavyBoss ? "ArmorImpactHeavy" : "ArmorImpactLight", n, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip SynthGrappleWhiff()
        {
            // Crisp mechanical tether misfire/fall-short fizzle + retraction clunk!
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
            // Heavy pneumatic hiss + low mechanical gear rumble as armored blast doors part!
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
                data[i] = Mathf.Clamp((hiss + rumble) * 0.82f, -0.95f, 0.95f);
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
                data[i] = Mathf.Clamp((snap + chime + punch) * 0.85f, -0.98f, 0.98f);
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

        // ==================== PROCEDURAL AUDIO SYNTHESIZERS ====================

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
                data[i] = (lp * 0.55f + Mathf.Sin(phase) * 0.50f) * env * 0.55f;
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
                data[i] = Mathf.Clamp(sample * 0.78f, -1f, 1f);
            }
            var clip = AudioClip.Create("LayeredExplosion", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthSciFiFanfare(float[] notes, float seconds, bool brightChord)
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * seconds);
            float[] data = new float[len];
            float noteDur = seconds / (notes.Length + 1.2f);
            for (int i = 0; i < len; i++)
            {
                float time = i / (float)sr;
                float sum = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float start = n * (noteDur * 0.55f);
                    if (time < start) continue;
                    float local = time - start;
                    float fade = Mathf.Min(1f, local / 0.03f) * Mathf.Exp(-local * (brightChord ? 2.1f : 2.6f));
                    float hz = notes[n];
                    // Warm saw/sine sci-fi synth pad voice
                    float v = Mathf.Sin(2f * Mathf.PI * hz * local) * 0.65f
                            + Mathf.Sin(2f * Mathf.PI * hz * 2f * local) * (brightChord ? 0.22f : 0.14f)
                            + Mathf.Sin(2f * Mathf.PI * hz * 0.5f * local) * 0.28f;
                    sum += v * fade;
                }
                data[i] = Mathf.Clamp(sum * 0.22f, -0.9f, 0.9f);
            }
            var clip = AudioClip.Create("WaveFanfare", len, 1, sr, false);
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
                float hz = Mathf.Lerp(73.4f, 65.4f, t); // Deep ominous war horn
                float raw = Mathf.Sin(2f * Mathf.PI * hz * time)
                          + 0.65f * Mathf.Sin(2f * Mathf.PI * hz * 2f * time)
                          + 0.42f * Mathf.Sin(2f * Mathf.PI * hz * 3f * time)
                          + 0.25f * Mathf.Sin(2f * Mathf.PI * (hz * 1.015f) * time);
                data[i] = (float)System.Math.Tanh(raw * 0.9f) * env * 0.55f;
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
                data[i] = sq * (1f - t) * 0.38f;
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
                data[i] = (Mathf.Sin(phase) * 0.7f + lp * 0.5f) * Mathf.Pow(1f - t, 2.0f) * 0.58f;
            }
            var clip = AudioClip.Create("HeavyCannon", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthMechChirp()
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * 0.24f);
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float hz = 240f + Mathf.Sin(t * 24f) * 90f - t * 60f;
                phase += (2f * Mathf.PI * hz) / sr;
                data[i] = Mathf.Sin(phase) * Mathf.Sin(t * Mathf.PI) * 0.28f;
            }
            var clip = AudioClip.Create("MechChirp", len, 1, sr, false);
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
                data[i] = (Mathf.Sin(phase) + 0.35f * Mathf.Sin(phase * 2f)) * Mathf.Sin(t * Mathf.PI) * 0.36f;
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
