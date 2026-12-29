using System.Collections.Generic;
using UnityEngine;

namespace IdhHarness
{
    public enum EnemyKind
    {
        AirStriker,
        GroundScout,        // Fast 4-legged Recon Spider-Stalker
        GroundRobot,        // Balanced Bipedal Assault Strider
        GroundJuggernaut,   // Hulking Armored Riot-Shield Bruiser
        MiniBossGunship,    // Twin-nacelle VTOL Heavy Gunship
        SectorBoss,         // Aerial Command Dreadnought Boss
        GroundBossColossus  // Towering Quad-Legged Ground Siege Behemoth Boss!
    }

    /// <summary>
    /// Pac-Man Ghost-inspired swarm strategies so every enemy feels alive & distinct:
    /// - Blinky: Relentless direct pursuer
    /// - Pinky:  Predictive ambusher intercepting where you're heading
    /// - Inky:   Flanker weaving laterally to catch you in a crossfire
    /// - Clyde:  Skirmisher closing to mid-range bursts, retreating when pushed
    /// </summary>
    public enum SwarmPersonality
    {
        BlinkyPursuer,
        PinkyAmbusher,
        InkyFlanker,
        ClydeSkirmisher
    }

    public enum BossAttackMode
    {
        HunterSniper,       // Aerial Phase 1 / Ground Phase 1 (Artillery Mortar Bombardment)
        DivebombCarrier,    // Aerial Phase 2 (Impact Carpet Bombs) / Ground Phase 2 (Seismic Shockwave Charge)
        SiegeTeleporter     // Aerial Phase 3 (Blink Siege) / Ground Phase 3 (Overdrive Cluster Siege)
    }

    /// <summary>
    /// Marker component placed strictly on the Juggernaut's physical Energy Riot Shield mesh collider.
    /// Ensures ONLY shots physically impacting the shield trigger SHIELD BLOCKED — body & head shots always connect!
    /// </summary>
    public class IdhEnemyShieldCollider : MonoBehaviour { }

    public class IdhEnemyUnit : MonoBehaviour
    {
        public EnemyKind Kind;
        public SwarmPersonality Personality;
        public BossAttackMode BossMode = BossAttackMode.HunterSniper;
        public Vector3 AnchorPos;
        public Vector3 LastProgressPos;
        public float LastProgressCheckAt;
        public Vector3 DiveTarget;
        public bool IsDiving;
        public float DiveEndsAt;
        public float NextMineDropTime;
        public float NextTeleportTime;
        public float LockSightUntil;
        public float NextVocalTime;
        public LineRenderer SniperSightLine;

        public float OrbitRadius;
        public float OrbitSpeed;
        public float Phase;
        public float HoverHeight;
        public int Hp;
        public int MaxHp;
        public int BossPhase = 1;
        public float InvulnerableUntil;
        public float FlashUntil;
        public float NextFireTime;
        public float NextMeleeTime;
        public float NextDiveTime;
        public float FlankSign = 1f;
        public Transform AnimPartA;
        public Transform AnimPartB;
        public List<Renderer> Renderers = new List<Renderer>();
        public List<Color> OriginalColors = new List<Color>();

        public bool IsBoss() => Kind == EnemyKind.SectorBoss || Kind == EnemyKind.GroundBossColossus;
        public bool IsGroundUnit() => Kind == EnemyKind.GroundRobot || Kind == EnemyKind.GroundScout || Kind == EnemyKind.GroundJuggernaut || Kind == EnemyKind.GroundBossColossus;

        public string DisplayTag()
        {
            if (Kind == EnemyKind.SectorBoss) return "DREADNOUGHT BOSS [" + BossMode + "]";
            if (Kind == EnemyKind.GroundBossColossus) return "GOLIATH GROUND BOSS [PHASE " + BossPhase + "]";
            if (Kind == EnemyKind.MiniBossGunship) return "HEAVY GUNSHIP";
            string role = Kind == EnemyKind.GroundScout ? "SPIDER STALKER"
                : (Kind == EnemyKind.GroundJuggernaut ? "SHIELD JUGGERNAUT"
                : (Kind == EnemyKind.GroundRobot ? "ASSAULT STRIDER" : "INTERCEPTOR"));
            return role;
        }
    }

    public static class IdhEnemyBehavior
    {
        public static Vector3 ComputeSwarmGoal(
            IdhEnemyUnit unit,
            Vector3 playerPos,
            Vector3 playerVel,
            Vector3[] sectorPositions)
        {
            Vector2 selfXZ = new Vector2(unit.transform.position.x, unit.transform.position.z);
            Vector2 playerXZ = new Vector2(playerPos.x, playerPos.z);

            // Ground units route cleanly through the carved canyon corridor graph when separated from the player by a mesa!
            if (unit.IsGroundUnit() && !IdhCanyonMapLayout.HasClearCanyonLine(selfXZ, playerXZ))
            {
                Vector2 wp = IdhCanyonMapLayout.ComputeCorridorStepTarget(selfXZ, playerXZ);
                return new Vector3(wp.x, 0f, wp.y);
            }

            Vector3 flatPlayer = new Vector3(playerPos.x, 0f, playerPos.z);
            Vector3 flatSelf = new Vector3(unit.transform.position.x, 0f, unit.transform.position.z);
            Vector3 toPlayer = flatPlayer - flatSelf;
            float dist = toPlayer.magnitude;
            Vector3 dirToPlayer = dist > 0.01f ? toPlayer / dist : Vector3.forward;

            float t = Time.time;
            Vector3 perp = Vector3.Cross(Vector3.up, dirToPlayer);
            Vector3 targetXZ;
            switch (unit.Personality)
            {
                case SwarmPersonality.BlinkyPursuer:
                    float stopDist = unit.Kind == EnemyKind.GroundScout ? 2.4f : (unit.IsGroundUnit() ? 4.2f : 14.5f);
                    targetXZ = flatPlayer - dirToPlayer * stopDist;
                    break;

                case SwarmPersonality.PinkyAmbusher:
                    Vector3 flatVel = new Vector3(playerVel.x, 0f, playerVel.z);
                    // Predict ahead with lateral flank offset so Pinky drones NEVER camp straight overhead at zenith!
                    Vector3 flankOffset = perp * (unit.FlankSign * (unit.IsGroundUnit() ? 3.5f : 11.5f));
                    targetXZ = flatPlayer + flatVel * 1.15f + flankOffset;
                    break;

                case SwarmPersonality.InkyFlanker:
                    targetXZ = flatPlayer + perp * (unit.FlankSign * 13.5f) - dirToPlayer * 5.0f;
                    break;

                default: // ClydeSkirmisher
                    if (dist < 13f)
                        targetXZ = flatSelf - dirToPlayer * 11f + perp * (unit.FlankSign * 7f);
                    else
                        targetXZ = flatPlayer - dirToPlayer * 17f;
                    break;
            }

            // Organic unpredictable serpentine weave & feints for Ground Spider Stalkers (never mirrors your backpedal!)
            if (unit.Kind == EnemyKind.GroundScout)
            {
                float weave = Mathf.Sin(t * 2.9f + unit.Phase * 2.1f) * 4.4f
                            + Mathf.Cos(t * 5.1f + unit.Phase) * 1.6f;
                // Alternating lunge-in vs lateral juke rhythm so stalkers dart unpredictably!
                float lungeBias = Mathf.Sin(t * 1.7f + unit.Phase) > 0.15f ? 2.8f : -1.4f;
                targetXZ += perp * weave + dirToPlayer * lungeBias;
            }

            // Enforce minimum horizontal standoff radius for ALL non-diving flying drones so they ALWAYS stay shootable!
            if (!unit.IsGroundUnit() && !unit.IsDiving)
            {
                float minAirStand = unit.Kind == EnemyKind.MiniBossGunship ? 16.5f : 13.5f;
                targetXZ = PushOutsideSafeRadius(targetXZ, flatPlayer, minAirStand);
                // Add gentle orbital drift so flyers strafe smoothly across your horizon instead of parking still!
                targetXZ += perp * (Mathf.Sin(t * 1.2f + unit.Phase) * 4.5f);
            }

            return targetXZ;
        }

        private static Vector3 PushOutsideSafeRadius(Vector3 pos, Vector3 center, float minR)
        {
            Vector3 delta = new Vector3(pos.x - center.x, 0f, pos.z - center.z);
            float d = delta.magnitude;
            if (d < minR)
            {
                Vector3 pushDir = d > 0.01f ? (delta / d) : Vector3.forward;
                return new Vector3(center.x + pushDir.x * minR, 0f, center.z + pushDir.z * minR);
            }
            return pos;
        }
    }
}
