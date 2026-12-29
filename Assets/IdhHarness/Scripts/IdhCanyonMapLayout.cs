using UnityEngine;

namespace IdhHarness
{
    public enum RoomShape
    {
        Circle,
        Diamond,
        Star4,
        Pentagon,
        Hexagon
    }

    public struct MapRoomDef
    {
        public string Id;
        public string DisplayName;
        public string ShortTag;
        public Vector2 Center;
        public float Radius;
        public float FloorY;
        public RoomShape Shape;
        public Color Accent;
    }

    /// <summary>
    /// Exact Top-Down Multi-Room Canyon Network (Frontier Breach v14).
    ///
    /// Faithfully implements the user's interconnected Hub + Corridors + 7 Outer Rooms layout:
    ///   - Hub (0,0) center arena with 4 main exits (N, W, S, E)
    ///   - North zig-zag trench -> NW Circular Grotto -> curving trail -> NW Diamond Armory
    ///   - West corridor forks North -> NW Diamond Armory AND South -> SW 4-Point Star Clearing
    ///   - SW Star Clearing -> South Pentagon Citadel -> South corridor back to Hub
    ///   - SE branch off South corridor -> SE Hexagonal Sanctum Vault
    ///   - East S-curve canyon -> NE Diamond Outpost -> Far-NE Circular Spire Overlook
    ///
    /// Uses a 2D Signed Distance Field (SDF) so natural stepped canyon mesas (`+12.5m` flat-topped,
    /// NEVER infinite vertical walls!) organically separate every room and corridor.
    /// </summary>
    public static class IdhCanyonMapLayout
    {
        public const float CorridorHalfWidth = 6.2f;
        public const float MesaHeight = 13.0f;

        // Room indices
        public const int RoomHub = 0;
        public const int RoomNwGrotto = 1;
        public const int RoomNwArmory = 2;
        public const int RoomSwStar = 3;
        public const int RoomSouthCitadel = 4;
        public const int RoomSeHexVault = 5;
        public const int RoomNeOutpost = 6;
        public const int RoomNeSpire = 7;

        public static readonly MapRoomDef[] Rooms = new MapRoomDef[]
        {
            new MapRoomDef { Id = "hub",       DisplayName = "CENTRAL HUB",       ShortTag = "HUB", Center = new Vector2(   0f,    0f), Radius = 32f, FloorY =  0.0f, Shape = RoomShape.Circle,   Accent = new Color(1.00f, 0.80f, 0.24f) },
            new MapRoomDef { Id = "nw_circle", DisplayName = "CRYSTAL GROTTO",    ShortTag = "GRT", Center = new Vector2( -46f,   56f), Radius = 17f, FloorY =  0.6f, Shape = RoomShape.Circle,   Accent = new Color(0.16f, 0.94f, 1.00f) },
            new MapRoomDef { Id = "nw_diamond",DisplayName = "IRONCLAD ARMORY",   ShortTag = "ARM", Center = new Vector2( -92f,   92f), Radius = 19f, FloorY =  1.8f, Shape = RoomShape.Diamond,  Accent = new Color(0.98f, 0.48f, 0.16f) },
            new MapRoomDef { Id = "sw_star",   DisplayName = "STAR RELAY BASIN",  ShortTag = "STR", Center = new Vector2( -84f,  -56f), Radius = 21f, FloorY = -0.6f, Shape = RoomShape.Star4,    Accent = new Color(0.96f, 0.34f, 0.62f) },
            new MapRoomDef { Id = "s_pentagon",DisplayName = "AEON CITADEL",      ShortTag = "CIT", Center = new Vector2( -30f, -104f), Radius = 24f, FloorY =  0.8f, Shape = RoomShape.Pentagon, Accent = new Color(0.22f, 0.96f, 0.58f) },
            new MapRoomDef { Id = "se_hex",    DisplayName = "SUNKEN SANCTUM",    ShortTag = "SNC", Center = new Vector2(  68f,  -46f), Radius = 16f, FloorY = -1.2f, Shape = RoomShape.Hexagon,  Accent = new Color(0.84f, 0.34f, 1.00f) },
            new MapRoomDef { Id = "ne_diamond",DisplayName = "FRONTIER OUTPOST",  ShortTag = "OUT", Center = new Vector2(  76f,   62f), Radius = 18f, FloorY =  1.6f, Shape = RoomShape.Diamond,  Accent = new Color(0.20f, 0.80f, 1.00f) },
            new MapRoomDef { Id = "ne_circle", DisplayName = "HORIZON SPIRE",     ShortTag = "SPR", Center = new Vector2( 110f,   98f), Radius = 13f, FloorY =  3.2f, Shape = RoomShape.Circle,   Accent = new Color(1.00f, 0.72f, 0.24f) },
        };

        // Exact polyline corridors faithfully matching every path, zig-zag, fork & branch in the layout!
        public static readonly Vector2[][] Corridors = new Vector2[][]
        {
            // 1. North Hub Exit -> Sharp Zig-Zag Trench -> NW Circular Grotto
            new[] { new Vector2(-2f, 28f), new Vector2(-2f, 66f), new Vector2(-20f, 66f), new Vector2(-20f, 56f), new Vector2(-46f, 56f) },

            // 2. NW Circular Grotto -> Arching North Trail -> NW Diamond Armory
            new[] { new Vector2(-46f, 70f), new Vector2(-48f, 94f), new Vector2(-70f, 98f), new Vector2(-92f, 92f) },

            // 3. West Hub Exit -> West Fork Junction (-72, 4) -> Sweeping Trail North -> NW Diamond Armory
            new[] { new Vector2(-28f, 4f), new Vector2(-72f, 4f), new Vector2(-94f, 28f), new Vector2(-102f, 60f), new Vector2(-92f, 92f) },

            // 4. West Fork Junction (-72, 4) -> Sweeping Trail South-West -> SW Star Relay Basin
            new[] { new Vector2(-72f, 4f), new Vector2(-94f, -14f), new Vector2(-96f, -38f), new Vector2(-84f, -56f) },

            // 5. SW Star Relay Basin -> SE Connecting Pass -> South Pentagon Citadel
            new[] { new Vector2(-84f, -56f), new Vector2(-64f, -84f), new Vector2(-30f, -104f) },

            // 6. South Hub Exit -> Curving South Corridor -> South Pentagon Citadel
            new[] { new Vector2(4f, -28f), new Vector2(4f, -66f), new Vector2(-8f, -88f), new Vector2(-30f, -104f) },

            // 7. SE Branch off South Corridor -> SE Hexagonal Sanctum Vault
            new[] { new Vector2(0f, -72f), new Vector2(36f, -64f), new Vector2(68f, -46f) },

            // 8. East Hub Exit -> Winding S-Curve Canyon -> NE Diamond Outpost
            new[] { new Vector2(28f, 2f), new Vector2(48f, 6f), new Vector2(56f, 32f), new Vector2(76f, 62f) },

            // 9. NE Diamond Outpost -> High Ridge Trail -> Far-NE Circular Horizon Spire
            new[] { new Vector2(76f, 62f), new Vector2(94f, 80f), new Vector2(110f, 98f) },
        };

        // 10 Decision Sector Pads positioned cleanly INSIDE rooms & wide canyon junctions!
        public static readonly Vector2[] DecisionSectorXZ = new Vector2[]
        {
            new Vector2( -46f,   56f), // S01: NW Crystal Grotto center
            new Vector2( -92f,   92f), // S02: NW Diamond Armory center
            new Vector2( -72f,    4f), // S03: West Canyon Fork junction
            new Vector2( -84f,  -56f), // S04: SW Star Relay Basin center
            new Vector2( -30f, -104f), // S05: South Pentagon Citadel courtyard
            new Vector2(  68f,  -46f), // S06: SE Hexagonal Sanctum
            new Vector2(  76f,   62f), // S07: NE Diamond Outpost center
            new Vector2( 110f,   98f), // S08: Far-NE Horizon Spire
            new Vector2(   4f,  -68f), // S09: South Fork Junction
            new Vector2(  56f,   32f), // S10: East Canyon Bend
        };

        /// <summary>
        /// Evaluates signed distance `d` to the nearest walkable room or corridor (`d <= 0` means flat walkable floor;
        /// `d > 0` means rising natural canyon mesa wall) and outputs the smooth interpolated floor elevation `floorY`.
        /// </summary>
        public static float EvaluateWalkableSdf(float x, float z, out float floorY)
        {
            Vector2 p = new Vector2(x, z);
            float minD = 999f;
            float bestY = 0f;

            // 1. Rooms (true geometric footprints: Circle, Diamond, 4-Point Star, Pentagon, Hexagon!)
            for (int i = 0; i < Rooms.Length; i++)
            {
                float d = SignedDistanceToRoom(p, Rooms[i]);
                if (d < minD)
                {
                    minD = d;
                    bestY = Rooms[i].FloorY;
                }
            }

            // 2. Polyline Corridors with smooth floor-height interpolation along each path!
            for (int c = 0; c < Corridors.Length; c++)
            {
                Vector2[] pts = Corridors[c];
                float startY = NearestRoomFloorY(pts[0]);
                float endY = NearestRoomFloorY(pts[pts.Length - 1]);
                for (int s = 0; s < pts.Length - 1; s++)
                {
                    float segT;
                    float segDist = DistanceToSegment(p, pts[s], pts[s + 1], out segT) - CorridorHalfWidth;
                    if (segDist < minD)
                    {
                        minD = segDist;
                        float totalT = (s + segT) / (pts.Length - 1);
                        bestY = Mathf.Lerp(startY, endY, totalT);
                    }
                }
            }

            floorY = bestY;
            return minD;
        }

        public static bool IsWalkablePoint(float x, float z, float margin = 0f)
        {
            return EvaluateWalkableSdf(x, z, out _) <= -margin;
        }

        /// <summary>
        /// Clamps any stray entity position smoothly back onto the walkable room/corridor network.
        /// </summary>
        public static Vector2 ClampToWalkableNetwork(Vector2 p)
        {
            if (EvaluateWalkableSdf(p.x, p.y, out _) <= 1.2f) return p;

            // Project onto nearest corridor segment or room center
            Vector2 best = Vector2.zero;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < Rooms.Length; i++)
            {
                Vector2 d = p - Rooms[i].Center;
                float m = d.magnitude;
                Vector2 cand = m <= Rooms[i].Radius - 2f ? p : Rooms[i].Center + (d / Mathf.Max(0.001f, m)) * (Rooms[i].Radius - 2f);
                float sq = (cand - p).sqrMagnitude;
                if (sq < bestDistSq) { bestDistSq = sq; best = cand; }
            }
            for (int c = 0; c < Corridors.Length; c++)
            {
                var pts = Corridors[c];
                for (int s = 0; s < pts.Length - 1; s++)
                {
                    Vector2 closest = ClosestPointOnSegment(p, pts[s], pts[s + 1]);
                    float sq = (closest - p).sqrMagnitude;
                    if (sq < bestDistSq) { bestDistSq = sq; best = closest; }
                }
            }
            return best;
        }

        private static float NearestRoomFloorY(Vector2 p)
        {
            float bestSq = float.MaxValue;
            float y = 0f;
            for (int i = 0; i < Rooms.Length; i++)
            {
                float sq = (p - Rooms[i].Center).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; y = Rooms[i].FloorY; }
            }
            return y;
        }

        private static float SignedDistanceToRoom(Vector2 p, MapRoomDef r)
        {
            Vector2 d = p - r.Center;
            float dist = d.magnitude;
            switch (r.Shape)
            {
                case RoomShape.Diamond:
                    // Rotated 45-deg diamond (L1 norm!)
                    return (Mathf.Abs(d.x) + Mathf.Abs(d.y)) * 0.78f - r.Radius;

                case RoomShape.Star4:
                    // Dramatic 4-pointed star canyon clearing!
                    float ang = Mathf.Atan2(d.y, d.x);
                    float starRad = r.Radius * (0.66f + 0.36f * Mathf.Abs(Mathf.Cos(ang * 2f)));
                    return dist - starRad;

                case RoomShape.Pentagon:
                    return RegularPolygonSdf(d, 5, r.Radius, -Mathf.PI * 0.5f);

                case RoomShape.Hexagon:
                    return RegularPolygonSdf(d, 6, r.Radius, 0f);

                default:
                    return dist - r.Radius;
            }
        }

        private static float RegularPolygonSdf(Vector2 d, int sides, float radius, float rotOffset)
        {
            float ang = Mathf.Atan2(d.y, d.x) - rotOffset;
            float sector = (Mathf.PI * 2f) / sides;
            float local = Mathf.Repeat(ang + sector * 0.5f, sector) - sector * 0.5f;
            float apothem = radius * Mathf.Cos(sector * 0.5f);
            return d.magnitude * Mathf.Cos(local) - apothem;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b, out float t)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) { t = 0f; return Vector2.Distance(p, a); }
            t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
        }

        private static Vector2 ClosestPointOnSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return a + ab * t;
        }
    }
}
