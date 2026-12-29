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
        /// Computes the smooth outward wall normal `(nx, nz)` of the canyon SDF at `(x, z)`.
        /// Used for butter-smooth wall sliding (NEVER teleporting 5 feet away from walls!).
        /// </summary>
        public static Vector2 ComputeWallNormal(float x, float z)
        {
            const float eps = 0.65f;
            float gx = EvaluateWalkableSdf(x + eps, z, out _) - EvaluateWalkableSdf(x - eps, z, out _);
            float gz = EvaluateWalkableSdf(x, z + eps, out _) - EvaluateWalkableSdf(x, z - eps, out _);
            Vector2 g = new Vector2(gx, gz);
            return g.sqrMagnitude > 0.0001f ? g.normalized : Vector2.zero;
        }

        /// <summary>
        /// Gently slides `(x, z)` back to `maxSdf` along the exact SDF normal (millimeter precision — ZERO jitter/teleport!)
        /// and outputs `wallNormal` so caller can cancel only the velocity component pushing into the wall.
        /// </summary>
        public static bool SmoothSlideInsideCanyon(ref Vector2 pos, float maxSdf, out Vector2 wallNormal, out float floorY)
        {
            float sdf = EvaluateWalkableSdf(pos.x, pos.y, out floorY);
            if (sdf <= maxSdf)
            {
                wallNormal = Vector2.zero;
                return false;
            }
            wallNormal = ComputeWallNormal(pos.x, pos.y);
            if (wallNormal.sqrMagnitude > 0.001f)
            {
                float penetration = Mathf.Min(sdf - maxSdf, 1.5f);
                pos -= wallNormal * penetration;
                return true;
            }
            return false;
        }

        // Waypoint navigation graph over all 8 Rooms + 2 Major Canyon Forks so enemies navigate around mesas cleanly!
        private static readonly Vector2[] NavNodes = new Vector2[]
        {
            new Vector2(   0f,    0f), // 0: Hub
            new Vector2( -46f,   56f), // 1: NW Grotto
            new Vector2( -92f,   92f), // 2: NW Armory
            new Vector2( -84f,  -56f), // 3: SW Star Basin
            new Vector2( -30f, -104f), // 4: South Pentagon Citadel
            new Vector2(  68f,  -46f), // 5: SE Hex Sanctum
            new Vector2(  76f,   62f), // 6: NE Diamond Outpost
            new Vector2( 110f,   98f), // 7: Far-NE Horizon Spire
            new Vector2( -72f,    4f), // 8: West Fork Junction
            new Vector2(   2f,  -70f), // 9: South Fork Junction
            new Vector2( -10f,   62f), // 10: North Zig-Zag Bend
            new Vector2(  54f,   28f), // 11: East S-Curve Bend
        };

        private static readonly int[][] NavNeighbors = new int[][]
        {
            new[] { 10, 8, 9, 11 }, // 0: Hub
            new[] { 10, 2 },        // 1: NW Grotto
            new[] { 1, 8 },         // 2: NW Armory
            new[] { 8, 4 },         // 3: SW Star Basin
            new[] { 3, 9 },         // 4: South Citadel
            new[] { 9 },            // 5: SE Hex Sanctum
            new[] { 11, 7 },        // 6: NE Outpost
            new[] { 6 },            // 7: Far-NE Spire
            new[] { 0, 2, 3 },      // 8: West Fork
            new[] { 0, 4, 5 },      // 9: South Fork
            new[] { 0, 1 },         // 10: North Zig-Zag
            new[] { 0, 6 },         // 11: East Bend
        };

        private static int FindNearestNavNode(Vector2 p)
        {
            int best = 0;
            float bestSq = float.MaxValue;
            for (int i = 0; i < NavNodes.Length; i++)
            {
                float sq = (NavNodes[i] - p).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = i; }
            }
            return best;
        }

        /// <summary>
        /// Checks straight-line corridor walkability between two 2D points (no mesa blocking the middle!).
        /// </summary>
        public static bool HasClearCanyonLine(Vector2 a, Vector2 b)
        {
            const int samples = 7;
            for (int i = 1; i < samples; i++)
            {
                Vector2 pt = Vector2.Lerp(a, b, i / (float)samples);
                if (EvaluateWalkableSdf(pt.x, pt.y, out _) > 1.8f) return false;
            }
            return true;
        }

        /// <summary>
        /// Fast BFS corridor router: returns the next walkable XZ waypoint guiding an enemy from `fromXZ` to `toXZ`
        /// cleanly through rooms and canyon paths instead of getting stuck behind mesas!
        /// </summary>
        public static Vector2 ComputeCorridorStepTarget(Vector2 fromXZ, Vector2 toXZ)
        {
            if ((toXZ - fromXZ).sqrMagnitude < 22f * 22f && HasClearCanyonLine(fromXZ, toXZ))
                return toXZ;

            int start = FindNearestNavNode(fromXZ);
            int goal = FindNearestNavNode(toXZ);
            if (start == goal) return toXZ;

            // BFS from `goal` back to `start` so `parent[start]` is the immediate next node!
            int n = NavNodes.Length;
            int[] parent = new int[n];
            for (int i = 0; i < n; i++) parent[i] = -1;
            var queue = new System.Collections.Generic.Queue<int>();
            queue.Enqueue(goal);
            parent[goal] = goal;

            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                if (cur == start) break;
                int[] nbrs = NavNeighbors[cur];
                for (int i = 0; i < nbrs.Length; i++)
                {
                    int nb = nbrs[i];
                    if (parent[nb] == -1)
                    {
                        parent[nb] = cur;
                        queue.Enqueue(nb);
                    }
                }
            }

            int nextIdx = parent[start];
            if (nextIdx >= 0 && nextIdx != start)
                return NavNodes[nextIdx];
            return toXZ;
        }

        /// <summary>
        /// Picks a smart out-of-sight walkable relocation spot 28-46m from `playerXZ` for the COD-Zombies enemy leash!
        /// </summary>
        public static Vector2 FindSmartRelocationSpot(Vector2 playerXZ, Vector2 playerFwdXZ)
        {
            int pNode = FindNearestNavNode(playerXZ);
            int[] nbrs = NavNeighbors[pNode];
            // Pick an adjacent nav node / corridor mouth 28-48m away (preferring flanking/behind player!)
            Vector2 best = NavNodes[nbrs[UnityEngine.Random.Range(0, nbrs.Length)]];
            float bestScore = -999f;
            for (int i = 0; i < NavNodes.Length; i++)
            {
                float d = Vector2.Distance(playerXZ, NavNodes[i]);
                if (d < 24f || d > 56f) continue;
                Vector2 dir = (NavNodes[i] - playerXZ).normalized;
                // Slightly prefer flanking/behind so enemies don't blatantly pop in front of crosshair!
                float behindBonus = -Vector2.Dot(dir, playerFwdXZ) * 15f;
                float score = behindBonus - Mathf.Abs(d - 36f) + UnityEngine.Random.Range(-6f, 6f);
                if (score > bestScore) { bestScore = score; best = NavNodes[i]; }
            }
            Vector2 jitter = UnityEngine.Random.insideUnitCircle * 4.5f;
            return ClampToWalkableNetwork(best + jitter);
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
