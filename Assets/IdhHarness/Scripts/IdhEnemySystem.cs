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

    public class IdhEnemyUnit : MonoBehaviour
    {
        public EnemyKind Kind;
        public SwarmPersonality Personality;
        public BossAttackMode BossMode = BossAttackMode.HunterSniper;
        public Vector3 AnchorPos;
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
            Vector3 flatPlayer = new Vector3(playerPos.x, 0f, playerPos.z);
            Vector3 flatSelf = new Vector3(unit.transform.position.x, 0f, unit.transform.position.z);
            Vector3 toPlayer = flatPlayer - flatSelf;
            float dist = toPlayer.magnitude;
            Vector3 dirToPlayer = dist > 0.01f ? toPlayer / dist : Vector3.forward;

            Vector3 targetXZ;
            switch (unit.Personality)
            {
                case SwarmPersonality.BlinkyPursuer:
                    float stopDist = unit.Kind == EnemyKind.GroundScout ? 5.0f : (unit.IsGroundUnit() ? 8.0f : 11.5f);
                    targetXZ = flatPlayer - dirToPlayer * stopDist;
                    break;

                case SwarmPersonality.PinkyAmbusher:
                    Vector3 flatVel = new Vector3(playerVel.x, 0f, playerVel.z);
                    targetXZ = flatPlayer + flatVel * 1.5f;
                    break;

                case SwarmPersonality.InkyFlanker:
                    Vector3 perp = Vector3.Cross(Vector3.up, dirToPlayer) * unit.FlankSign;
                    targetXZ = flatPlayer + perp * 16f - dirToPlayer * 5f;
                    break;

                default: // ClydeSkirmisher
                    if (dist < 13f)
                        targetXZ = flatSelf - dirToPlayer * 14f + Vector3.Cross(Vector3.up, dirToPlayer) * (unit.FlankSign * 8f);
                    else
                        targetXZ = flatPlayer - dirToPlayer * 20f;
                    break;
            }

            targetXZ = PushOutsideSafeRadius(targetXZ, Vector3.zero, 13.0f);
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
