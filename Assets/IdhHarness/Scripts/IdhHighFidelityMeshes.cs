using System.Collections.Generic;
using UnityEngine;

namespace IdhHarness
{
    /// <summary>
    /// High-Fidelity Procedural Curved/Lathed PBR Mesh & Unit Kit (Frontier Breach v9).
    ///
    /// Major Non-Blockout Overhaul:
    /// - Anchored Deep-Foundation Octagonal Pads (solid 3.8m deep skirt — ZERO floating/see-under pads!)
    /// - Towering Sculpted Natural Canyon Rock Archways framing the 4 biome passes!
    /// - Lathe-Turned Curved Armored Chassis, Sleek Swept Delta Wings, Tapered Articulated Limbs
    ///   (NO primitive box-man enemies!)
    /// - High-Detail Sci-Fi Plasma Ammo Canisters & Emerald Syphon Orbs (NO blockout pickup cubes!)
    /// - Placeable Twin-Barrel Auto-Sentry Turrets + Orbiting Wingman Companion Combat Drones!
    /// </summary>
    public static class IdhHighFidelityMeshes
    {
        private static Mesh _octaPadMesh;
        private static Mesh _crystalPrismMesh;
        private static Mesh _parabolicDishMesh;
        private static Mesh _spikedMineMesh;
        private static Mesh _curvedFuselageMesh;
        private static Mesh _armoredPodMesh;
        private static Mesh _taperedLimbMesh;
        private static Mesh _deltaWingMesh;
        private static Mesh _ammoCanisterMesh;
        private static readonly Mesh[] _boulderVariants = new Mesh[4];

        // ==================== CURVED / LATHED PROCEDURAL MESHES ====================

        /// <summary>
        /// Anchored octagonal landing pad with a deep 3.8m solid concrete/metal foundation skirt
        /// extending below y=0 so you can NEVER walk underneath or see a hollow underside!
        /// </summary>
        public static Mesh GetBeveledOctagonPadMesh()
        {
            if (_octaPadMesh != null) return _octaPadMesh;

            const int sides = 8;
            float rTop = 0.90f;
            float rRim = 1.00f;
            float rBase = 1.08f;
            float hTop = 0.28f;
            float hDepth = -3.8f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            verts.Add(new Vector3(0f, hTop, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));

            // Ring 1 (1..8): Top deck
            for (int i = 0; i < sides; i++)
            {
                float a = (i / (float)sides) * Mathf.PI * 2f + Mathf.PI / 8f;
                verts.Add(new Vector3(Mathf.Cos(a) * rTop, hTop, Mathf.Sin(a) * rTop));
                uvs.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.44f, 0.5f + Mathf.Sin(a) * 0.44f));
            }
            // Ring 2 (9..16): Bevel shoulder at y=0
            for (int i = 0; i < sides; i++)
            {
                float a = (i / (float)sides) * Mathf.PI * 2f + Mathf.PI / 8f;
                verts.Add(new Vector3(Mathf.Cos(a) * rRim, 0f, Mathf.Sin(a) * rRim));
                uvs.Add(new Vector2(i / (float)sides * 4f, 0.5f));
            }
            // Ring 3 (17..24): Deep subterranean foundation skirt anchored into canyon rock!
            for (int i = 0; i < sides; i++)
            {
                float a = (i / (float)sides) * Mathf.PI * 2f + Mathf.PI / 8f;
                verts.Add(new Vector3(Mathf.Cos(a) * rBase, hDepth, Mathf.Sin(a) * rBase));
                uvs.Add(new Vector2(i / (float)sides * 4f, 0f));
            }

            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                tris.Add(0); tris.Add(1 + next); tris.Add(1 + i);

                int t0 = 1 + i, t1 = 1 + next;
                int m0 = 9 + i, m1 = 9 + next;
                int b0 = 17 + i, b1 = 17 + next;

                tris.Add(t0); tris.Add(t1); tris.Add(m0);
                tris.Add(t1); tris.Add(m1); tris.Add(m0);

                tris.Add(m0); tris.Add(m1); tris.Add(b0);
                tris.Add(m1); tris.Add(b1); tris.Add(b0);
            }

            var mesh = new Mesh { name = "AnchoredOctagonalPad" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            _octaPadMesh = mesh;
            return mesh;
        }

        /// <summary>
        /// Sleek lathe-turned aerodynamic fuselage along Z axis (nose at +Z, thruster at -Z).
        /// Replaces boxy aircraft/drone cubes!
        /// </summary>
        public static Mesh GetCurvedFuselageMesh()
        {
            if (_curvedFuselageMesh != null) return _curvedFuselageMesh;
            // Profile (z, radiusX, radiusY)
            Vector3[] profile =
            {
                new Vector3(-1.00f, 0.24f, 0.22f),
                new Vector3(-0.72f, 0.44f, 0.34f),
                new Vector3(-0.10f, 0.56f, 0.42f),
                new Vector3( 0.48f, 0.42f, 0.32f),
                new Vector3( 0.88f, 0.18f, 0.14f),
                new Vector3( 1.05f, 0.02f, 0.02f),
            };
            _curvedFuselageMesh = BuildLatheAlongZ("CurvedFuselage", profile, 12);
            return _curvedFuselageMesh;
        }

        /// <summary>
        /// Octagonal beveled armored mech torso / chassis hull (non-boxy sloped armor!).
        /// </summary>
        public static Mesh GetArmoredPodMesh()
        {
            if (_armoredPodMesh != null) return _armoredPodMesh;
            Vector3[] profile =
            {
                new Vector3(-0.60f, 0.26f, 0.24f),
                new Vector3(-0.42f, 0.50f, 0.42f),
                new Vector3( 0.15f, 0.62f, 0.50f),
                new Vector3( 0.50f, 0.44f, 0.36f),
                new Vector3( 0.65f, 0.18f, 0.16f),
            };
            _armoredPodMesh = BuildLatheAlongY("ArmoredPodHull", profile, 8);
            return _armoredPodMesh;
        }

        /// <summary>
        /// Tapered biomechanical/hydraulic armor limb (pivots from y=0 downward to y=-1.0).
        /// </summary>
        public static Mesh GetTaperedLimbMesh()
        {
            if (_taperedLimbMesh != null) return _taperedLimbMesh;
            Vector3[] profile =
            {
                new Vector3(-1.00f, 0.11f, 0.14f),
                new Vector3(-0.75f, 0.16f, 0.18f),
                new Vector3(-0.35f, 0.22f, 0.24f),
                new Vector3( 0.00f, 0.15f, 0.16f),
            };
            _taperedLimbMesh = BuildLatheAlongY("TaperedArmoredLimb", profile, 8);
            return _taperedLimbMesh;
        }

        /// <summary>
        /// Swept beveled airfoil wing extending toward +X (mirror scale X = -1 for left wing).
        /// </summary>
        public static Mesh GetDeltaWingMesh()
        {
            if (_deltaWingMesh != null) return _deltaWingMesh;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            Vector3 rFront = new Vector3(0f, 0.08f, 0.55f);
            Vector3 rBack = new Vector3(0f, 0.06f, -0.55f);
            Vector3 rBotF = new Vector3(0f, -0.08f, 0.45f);
            Vector3 rBotB = new Vector3(0f, -0.06f, -0.50f);
            Vector3 tipFront = new Vector3(1.55f, -0.05f, -0.18f);
            Vector3 tipBack = new Vector3(1.50f, -0.06f, -0.62f);

            AddFlatQuad(verts, uvs, tris, rFront, tipFront, tipBack, rBack);
            AddFlatQuad(verts, uvs, tris, rBotB, tipBack, tipFront, rBotF);
            AddFlatQuad(verts, uvs, tris, rFront, rBotF, tipFront, tipFront + Vector3.down * 0.04f);
            AddFlatQuad(verts, uvs, tris, rBack, tipBack, tipBack + Vector3.down * 0.04f, rBotB);

            var mesh = new Mesh { name = "SweptDeltaWing" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            _deltaWingMesh = mesh;
            return mesh;
        }

        /// <summary>
        /// Sleek chamfered cylindrical plasma ammo canister (replaces blockout pickup cubes!).
        /// </summary>
        public static Mesh GetAmmoCanisterMesh()
        {
            if (_ammoCanisterMesh != null) return _ammoCanisterMesh;
            Vector3[] profile =
            {
                new Vector3(-0.40f, 0.16f, 0.16f),
                new Vector3(-0.34f, 0.26f, 0.26f),
                new Vector3(-0.20f, 0.22f, 0.22f),
                new Vector3( 0.20f, 0.22f, 0.22f),
                new Vector3( 0.34f, 0.26f, 0.26f),
                new Vector3( 0.40f, 0.16f, 0.16f),
            };
            _ammoCanisterMesh = BuildLatheAlongY("PlasmaAmmoCanister", profile, 12);
            return _ammoCanisterMesh;
        }

        private static Mesh BuildLatheAlongZ(string name, Vector3[] profile, int segs)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            int rings = profile.Length;
            int stride = segs + 1;

            for (int r = 0; r < rings; r++)
            {
                float v = r / (float)(rings - 1);
                float z = profile[r].x;
                float rx = profile[r].y;
                float ry = profile[r].z;
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float a = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry, z));
                    uvs.Add(new Vector2(u * 2f, v * 2f));
                }
            }
            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int i0 = r * stride + s;
                    int i1 = i0 + 1;
                    int i2 = (r + 1) * stride + s;
                    int i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i1); tris.Add(i2); tris.Add(i3);
                }
            }
            var m = new Mesh { name = name };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildLatheAlongY(string name, Vector3[] profile, int segs)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            int rings = profile.Length;
            int stride = segs + 1;

            for (int r = 0; r < rings; r++)
            {
                float v = r / (float)(rings - 1);
                float y = profile[r].x;
                float rx = profile[r].y;
                float rz = profile[r].z;
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float a = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * rx, y, Mathf.Sin(a) * rz));
                    uvs.Add(new Vector2(u * 2f, v * 2f));
                }
            }
            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int i0 = r * stride + s;
                    int i1 = i0 + 1;
                    int i2 = (r + 1) * stride + s;
                    int i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i1); tris.Add(i2);
                    tris.Add(i1); tris.Add(i3); tris.Add(i2);
                }
            }
            var m = new Mesh { name = name };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            return m;
        }

        public static Mesh GetFacetedCrystalMesh()
        {
            if (_crystalPrismMesh != null) return _crystalPrismMesh;
            const int sides = 6;
            float r = 0.48f, hMid = 0.55f, hTip = 1.05f;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            Vector3 topTip = new Vector3(0f, hTip, 0f), botTip = new Vector3(0f, -hTip, 0f);
            Vector3[] upRing = new Vector3[sides], dnRing = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (i / (float)sides) * Mathf.PI * 2f;
                upRing[i] = new Vector3(Mathf.Cos(a) * r, hMid, Mathf.Sin(a) * r);
                dnRing[i] = new Vector3(Mathf.Cos(a) * (r * 0.88f), -hMid, Mathf.Sin(a) * (r * 0.88f));
            }
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                AddFlatTri(verts, uvs, tris, topTip, upRing[next], upRing[i]);
                AddFlatQuad(verts, uvs, tris, upRing[i], upRing[next], dnRing[next], dnRing[i]);
                AddFlatTri(verts, uvs, tris, botTip, dnRing[i], dnRing[next]);
            }
            var mesh = new Mesh { name = "FacetedCrystalPrism" };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            _crystalPrismMesh = mesh;
            return mesh;
        }

        public static Mesh GetParabolicDishMesh()
        {
            if (_parabolicDishMesh != null) return _parabolicDishMesh;
            const int segs = 16, rings = 6;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                for (int s = 0; s <= segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * t, Mathf.Sin(a) * t, t * t * 0.42f));
                    uvs.Add(new Vector2(0.5f + Mathf.Cos(a) * t * 0.5f, 0.5f + Mathf.Sin(a) * t * 0.5f));
                }
            }
            int stride = segs + 1;
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < segs; s++)
                {
                    int i0 = r * stride + s, i1 = i0 + 1, i2 = (r + 1) * stride + s, i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i2); tris.Add(i1); tris.Add(i1); tris.Add(i2); tris.Add(i3);
                    tris.Add(i0); tris.Add(i1); tris.Add(i2); tris.Add(i1); tris.Add(i3); tris.Add(i2);
                }
            var mesh = new Mesh { name = "ParabolicDish" };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            _parabolicDishMesh = mesh;
            return mesh;
        }

        public static Mesh GetSculptedBoulderMesh(int variantIndex)
        {
            int idx = Mathf.Abs(variantIndex) % _boulderVariants.Length;
            if (_boulderVariants[idx] != null) return _boulderVariants[idx];
            const int lat = 10, lon = 14;
            float seedX = 13.7f + idx * 31.3f, seedZ = 27.1f + idx * 19.7f;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            for (int y = 0; y <= lat; y++)
            {
                float v = y / (float)lat, phi = v * Mathf.PI;
                for (int x = 0; x <= lon; x++)
                {
                    float u = x / (float)lon, theta = u * Mathf.PI * 2f;
                    Vector3 dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                    float n1 = Mathf.PerlinNoise(dir.x * 1.4f + seedX, dir.z * 1.4f + seedZ);
                    float n2 = Mathf.PerlinNoise(dir.y * 2.8f + seedZ, (dir.x + dir.z) * 1.8f + seedX);
                    float strata = Mathf.Sin(dir.y * 9f + n1 * 2.2f) * 0.08f;
                    float r = 0.72f + n1 * 0.36f + n2 * 0.16f + strata;
                    Vector3 p = new Vector3(dir.x * r * 1.15f, dir.y * r * 0.85f, dir.z * r * 1.10f);
                    if (p.y < -0.35f) p.y = -0.35f + (p.y + 0.35f) * 0.25f;
                    verts.Add(p); uvs.Add(new Vector2(u * 2.5f, v * 2.5f));
                }
            }
            int stride = lon + 1;
            for (int y = 0; y < lat; y++)
                for (int x = 0; x < lon; x++)
                {
                    int i0 = y * stride + x, i1 = i0 + 1, i2 = (y + 1) * stride + x, i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i1); tris.Add(i2); tris.Add(i1); tris.Add(i3); tris.Add(i2);
                }
            var mesh = new Mesh { name = "SculptedCanyonBoulder_" + idx };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            _boulderVariants[idx] = mesh;
            return mesh;
        }

        public static Mesh GetSpikedMineMesh()
        {
            if (_spikedMineMesh != null) return _spikedMineMesh;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            Vector3[] corners = { new Vector3(0,0.55f,0), new Vector3(0,-0.55f,0), new Vector3(0.55f,0,0), new Vector3(-0.55f,0,0), new Vector3(0,0,0.55f), new Vector3(0,0,-0.55f) };
            int[,] faces = { {0,4,2}, {0,2,5}, {0,5,3}, {0,3,4}, {1,2,4}, {1,5,2}, {1,3,5}, {1,4,3} };
            for (int f = 0; f < 8; f++)
            {
                Vector3 a = corners[faces[f, 0]], b = corners[faces[f, 1]], c = corners[faces[f, 2]];
                Vector3 spike = ((a + b + c) / 3f).normalized * 0.78f;
                AddFlatTri(verts, uvs, tris, a, b, spike); AddFlatTri(verts, uvs, tris, b, c, spike); AddFlatTri(verts, uvs, tris, c, a, spike);
            }
            var mesh = new Mesh { name = "SpikedPlasmaMine" };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            _spikedMineMesh = mesh;
            return mesh;
        }

        // ==================== CANYON ARCHWAYS, ANCHORED PADS & PROPS ====================

        public struct FloatingBoulderNode
        {
            public Transform Transform;
            public Vector3 CollapsedLocalPos;
            public Quaternion CollapsedLocalRot;
            public Vector3 FloatingLocalPos;
            public Quaternion FloatingLocalRot;
            public float BobPhase;
        }

        /// <summary>
        /// Interactive COD-Zombies-Style Boulder Debris Gate!
        /// Starts as a dense collapsed pile of Poly Haven boulders blocking the corridor mouth;
        /// once cleared with Shards, the boulders telekinetically LEVITATE into a hovering floating rock arch overhead!
        /// </summary>
        public static GameObject CreateLevitatingArchDebrisGate(
            Vector3 center,
            float yRotDeg,
            Material cliffMat,
            Color crystalTint,
            out FloatingBoulderNode[] nodes,
            out Collider blockingCollider)
        {
            var root = new GameObject("LevitatingArchDebrisGate");
            root.transform.position = center;
            root.transform.rotation = Quaternion.Euler(0f, yRotDeg, 0f);

            // Solid invisible doorway blocker while collapsed (disabled cleanly as soon as player clears the rubble!)
            var blocker = new GameObject("RubbleGateBlocker");
            blocker.transform.SetParent(root.transform, false);
            blocker.transform.localPosition = new Vector3(0f, 4.2f, 0f);
            var box = blocker.AddComponent<BoxCollider>();
            box.size = new Vector3(15.0f, 9.5f, 4.4f);
            blockingCollider = box;

            // 9 massive Poly Haven boulders: collapsed ground pile -> floating hovering arch ring overhead!
            Vector3[] collapsedPos = {
                new Vector3(-5.8f, 1.4f,  0.4f), new Vector3(-2.6f, 1.6f, -0.6f), new Vector3( 0.4f, 1.5f,  0.5f),
                new Vector3( 3.2f, 1.7f, -0.4f), new Vector3( 6.0f, 1.4f,  0.3f), new Vector3(-3.8f, 3.8f,  0.2f),
                new Vector3( 0.0f, 4.1f, -0.2f), new Vector3( 3.6f, 3.7f,  0.3f), new Vector3(-0.2f, 5.8f,  0.0f)
            };
            Vector3[] floatingPos = {
                new Vector3(-9.6f,  3.2f,  0.2f), new Vector3(-8.4f,  7.4f, -0.4f), new Vector3(-5.6f, 10.6f,  0.3f),
                new Vector3(-2.2f, 12.0f, -0.2f), new Vector3( 1.8f, 12.1f,  0.3f), new Vector3( 5.4f, 10.7f, -0.3f),
                new Vector3( 8.3f,  7.5f,  0.4f), new Vector3( 9.6f,  3.3f, -0.2f), new Vector3( 0.0f, 13.4f,  0.0f)
            };
            Vector3[] scales = {
                new Vector3(4.6f, 3.8f, 4.4f), new Vector3(4.4f, 4.0f, 4.2f), new Vector3(4.8f, 3.8f, 4.4f),
                new Vector3(4.2f, 3.8f, 4.2f), new Vector3(4.6f, 3.8f, 4.4f), new Vector3(4.4f, 3.4f, 4.0f),
                new Vector3(4.6f, 3.6f, 4.2f), new Vector3(4.2f, 3.4f, 4.0f), new Vector3(4.0f, 3.0f, 3.8f)
            };

            nodes = new FloatingBoulderNode[collapsedPos.Length];
            for (int i = 0; i < collapsedPos.Length; i++)
            {
                var holder = new GameObject("GateBoulder_" + i);
                holder.transform.SetParent(root.transform, false);
                holder.transform.localPosition = collapsedPos[i];
                Quaternion cRot = Quaternion.Euler((i * 23f) % 40f - 20f, i * 47f, (i * 19f) % 30f - 15f);
                Quaternion fRot = Quaternion.Euler((i * 31f) % 50f - 25f, i * 67f + 40f, (i * 27f) % 40f - 20f);
                holder.transform.localRotation = cRot;

                SpawnArchBoulder(holder.transform, Vector3.zero, scales[i], 0f, i % 4, cliffMat, false);
                nodes[i] = new FloatingBoulderNode
                {
                    Transform = holder.transform,
                    CollapsedLocalPos = collapsedPos[i],
                    CollapsedLocalRot = cRot,
                    FloatingLocalPos = floatingPos[i],
                    FloatingLocalRot = fRot,
                    BobPhase = i * 0.85f
                };
            }

            // Glowing anti-gravity runic crystals anchoring both sides of the gate
            Material glowMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(crystalTint);
            foreach (float sx in new[] { -7.8f, 7.8f })
            {
                var cry = new GameObject("ArchMarkerCrystal");
                cry.transform.SetParent(root.transform, false);
                cry.transform.localPosition = new Vector3(sx, 2.4f, 0f);
                cry.transform.localScale = new Vector3(0.58f, 1.45f, 0.58f);
                cry.transform.localRotation = Quaternion.Euler(0f, 0f, sx < 0 ? -16f : 16f);
                cry.AddComponent<MeshFilter>().sharedMesh = GetFacetedCrystalMesh();
                cry.AddComponent<MeshRenderer>().sharedMaterial = glowMat;
            }
            return root;
        }

        /// <summary>
        /// Towering grounded Natural Canyon Rock Archway bridging the canyon ridge walls (zero floating rocks!).
        /// </summary>
        public static GameObject CreateNaturalRockArchway(Vector3 center, float yRotDeg, Material cliffMat, Color crystalTint)
        {
            var root = new GameObject("NaturalRockArchway");
            root.transform.position = center;
            root.transform.rotation = Quaternion.Euler(0f, yRotDeg, 0f);

            // Deeply grounded overlapping rock piers sunk into the ground (y = -2.2m up to 11m!) so ZERO rocks float!
            SpawnArchBoulder(root.transform, new Vector3(-11.0f, -1.8f, 0f), new Vector3(8.5f, 8.5f, 8.5f), 15f, 0, cliffMat, true);
            SpawnArchBoulder(root.transform, new Vector3( 11.0f, -1.8f, 0f), new Vector3(8.5f, 8.5f, 8.5f), 145f, 1, cliffMat, true);
            SpawnArchBoulder(root.transform, new Vector3(-9.8f,  3.2f, 0f), new Vector3(7.6f, 7.6f, 7.6f), 45f, 2, cliffMat, true);
            SpawnArchBoulder(root.transform, new Vector3( 9.8f,  3.2f, 0f), new Vector3(7.6f, 7.6f, 7.6f), 205f, 3, cliffMat, true);
            SpawnArchBoulder(root.transform, new Vector3(-8.2f,  7.6f, 0f), new Vector3(6.8f, 6.4f, 6.8f), 80f, 1, cliffMat, true);
            SpawnArchBoulder(root.transform, new Vector3( 8.2f,  7.6f, 0f), new Vector3(6.8f, 6.4f, 6.8f), 240f, 0, cliffMat, true);

            // Tightly interlocked continuous natural stone lintel overhead (walkable clearance ~10.5m, ZERO gaps!)
            SpawnArchBoulder(root.transform, new Vector3(-5.2f, 10.6f, 0f), new Vector3(6.8f, 5.2f, 6.4f), 12f, 2, cliffMat, true);
            SpawnArchBoulder(root.transform, new Vector3( 5.2f, 10.6f, 0f), new Vector3(6.8f, 5.2f, 6.4f), 172f, 3, cliffMat, true);
            SpawnArchBoulder(root.transform, new Vector3( 0.0f, 11.4f, 0f), new Vector3(7.4f, 5.0f, 6.6f), 55f, 0, cliffMat, true);

            // Subtle glowing trailway crystal beacons embedded firmly into the rock piers
            Material glowMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(crystalTint);
            foreach (float sx in new[] { -7.6f, 7.6f })
            {
                var cry = new GameObject("ArchMarkerCrystal");
                cry.transform.SetParent(root.transform, false);
                cry.transform.localPosition = new Vector3(sx, 2.8f, 0f);
                cry.transform.localScale = new Vector3(0.55f, 1.35f, 0.55f);
                cry.transform.localRotation = Quaternion.Euler(0f, 0f, sx < 0 ? -16f : 16f);
                cry.AddComponent<MeshFilter>().sharedMesh = GetFacetedCrystalMesh();
                cry.AddComponent<MeshRenderer>().sharedMaterial = glowMat;
            }
            return root;
        }

        private static void SpawnArchBoulder(Transform parent, Vector3 localPos, Vector3 scale, float yRot, int variant, Material mat, bool collider)
        {
            GameObject prefab = Resources.Load<GameObject>("PolyHaven/boulder_01");
            if (prefab != null)
            {
                var inst = Object.Instantiate(prefab, parent);
                inst.name = "PolyHavenArchBoulder";
                inst.transform.localPosition = localPos;
                inst.transform.localRotation = Quaternion.Euler(variant * 17f, yRot, (variant % 2 == 0 ? 8f : -8f));
                NormalizeImportedMeshToScale(inst, scale * 1.45f, mat, collider);
                return;
            }
            var go = new GameObject("ArchStone");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yRot, 0f);
            go.transform.localScale = scale;
            Mesh m = GetSculptedBoulderMesh(variant);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider) { var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = m; mc.convex = true; }
        }

        private static Material _cachedPhRockMat;
        private static Material _cachedPhBarrelMat;

        private static Material GetPolyHavenRockMaterial(Material fallbackMat)
        {
            if (_cachedPhRockMat != null) return _cachedPhRockMat;
            Texture2D phDiff = Resources.Load<Texture2D>("PolyHaven/textures/boulder_01_diff_1k");
            // Use verified 2K tangent-space rock normal map (avoids EXR float normal-map black shading bugs!)
            Texture2D rockNorm = Resources.Load<Texture2D>("PBR/cave_normal");
            if (phDiff != null)
            {
                _cachedPhRockMat = new Material(Shader.Find("Standard"));
                _cachedPhRockMat.SetTexture("_MainTex", phDiff);
                _cachedPhRockMat.color = new Color(0.64f, 0.54f, 0.46f);
                if (rockNorm != null)
                {
                    _cachedPhRockMat.SetTexture("_BumpMap", rockNorm);
                    _cachedPhRockMat.SetFloat("_BumpScale", 1.15f);
                    _cachedPhRockMat.EnableKeyword("_NORMALMAP");
                }
                _cachedPhRockMat.SetFloat("_Metallic", 0.02f);
                _cachedPhRockMat.SetFloat("_Glossiness", 0.14f);
                return _cachedPhRockMat;
            }
            return fallbackMat;
        }

        private static Material GetPolyHavenBarrelMaterial()
        {
            if (_cachedPhBarrelMat != null) return _cachedPhBarrelMat;
            Texture2D bDiff = Resources.Load<Texture2D>("PolyHaven/textures/Barrel_01_explosive_diff_1k");
            Texture2D bNorm = Resources.Load<Texture2D>("PolyHaven/textures/Barrel_01_explosive_nor_gl_1k");
            if (bDiff == null) return null;
            _cachedPhBarrelMat = new Material(Shader.Find("Standard"));
            _cachedPhBarrelMat.SetTexture("_MainTex", bDiff);
            if (bNorm != null) { _cachedPhBarrelMat.SetTexture("_BumpMap", bNorm); _cachedPhBarrelMat.EnableKeyword("_NORMALMAP"); }
            _cachedPhBarrelMat.SetFloat("_Metallic", 0.55f);
            _cachedPhBarrelMat.SetFloat("_Glossiness", 0.42f);
            return _cachedPhBarrelMat;
        }

        private static void NormalizeImportedMeshToScale(GameObject inst, Vector3 targetSize, Material fallbackMat, bool addCollider)
        {
            // Measure directly from MeshFilter.sharedMesh.bounds (ALWAYS valid immediately in Awake()!)
            // Prevents uninitialized Renderer.bounds from blowing boulders up 12x into sky-scraping spires!
            var mfs = inst.GetComponentsInChildren<MeshFilter>();
            if (mfs.Length == 0) return;

            float maxLocalDim = 0.01f;
            float lowestLocalY = float.MaxValue;
            foreach (var mf in mfs)
            {
                if (mf.sharedMesh == null) continue;
                Vector3 sz = Vector3.Scale(mf.sharedMesh.bounds.size, mf.transform.localScale);
                maxLocalDim = Mathf.Max(maxLocalDim, Mathf.Max(Mathf.Abs(sz.x), Mathf.Max(Mathf.Abs(sz.y), Mathf.Abs(sz.z))));
                lowestLocalY = Mathf.Min(lowestLocalY, mf.sharedMesh.bounds.min.y * Mathf.Abs(mf.transform.localScale.y));
            }

            float maxTarget = Mathf.Max(targetSize.x, Mathf.Max(targetSize.y, targetSize.z));
            float uniformScale = Mathf.Clamp(maxTarget / maxLocalDim, 0.05f, 4.5f);
            inst.transform.localScale = Vector3.one * uniformScale;

            Material rockPbr = GetPolyHavenRockMaterial(fallbackMat);
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                if (rockPbr != null) r.sharedMaterial = rockPbr;
                if (addCollider && r.GetComponent<Collider>() == null)
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        var mc = r.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                        mc.convex = true;
                    }
                }
            }
        }

        private static void FitImportedPropToHeight(GameObject inst, float desiredHeight)
        {
            inst.transform.localScale = Vector3.one;
            var rends = inst.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return;
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            float h = Mathf.Max(0.1f, b.size.y);
            float s = Mathf.Clamp(desiredHeight / h, 0.1f, 8.0f);
            inst.transform.localScale = Vector3.one * s;
            // Re-seat bottom of prop cleanly at local y = 0!
            Bounds bAfter = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) bAfter.Encapsulate(rends[i].bounds);
            float bottomOffset = inst.transform.position.y - bAfter.min.y;
            inst.transform.position += new Vector3(0f, bottomOffset, 0f);
        }

        public static GameObject CreateBeveledPad(string name, Vector3 pos, float radius, float heightScale, Material padMat, Color trimColor)
        {
            var root = new GameObject(name);
            root.transform.position = pos;

            var pad = new GameObject("OctaPadBody");
            pad.transform.SetParent(root.transform, false);
            pad.transform.localScale = new Vector3(radius, heightScale, radius);
            pad.AddComponent<MeshFilter>().sharedMesh = GetBeveledOctagonPadMesh();
            pad.AddComponent<MeshRenderer>().sharedMaterial = padMat;
            pad.AddComponent<MeshCollider>().sharedMesh = GetBeveledOctagonPadMesh();

            Material trimMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(trimColor);
            for (int i = 0; i < 8; i++)
            {
                float a = (i / 8f) * Mathf.PI * 2f;
                AddDecoPart(root.transform, PrimitiveType.Cube,
                    new Vector3(Mathf.Cos(a) * (radius * 0.80f), 0.28f * heightScale + 0.015f, Mathf.Sin(a) * (radius * 0.80f)),
                    new Vector3(radius * 0.54f, 0.04f, 0.14f),
                    new Vector3(0f, -a * Mathf.Rad2Deg + 90f, 0f),
                    trimMat);
            }
            return root;
        }

        public static GameObject CreateSculptedBoulder(Vector3 pos, Vector3 scale, float yRot, int variant, Material rockMat, bool withCollider)
        {
            GameObject prefab = Resources.Load<GameObject>("PolyHaven/boulder_01");
            if (prefab != null)
            {
                var inst = Object.Instantiate(prefab);
                inst.name = "PolyHavenBoulder_" + variant;
                inst.transform.position = pos;
                inst.transform.rotation = Quaternion.Euler((variant - 1.5f) * 8f, yRot, (variant % 2 == 0 ? 5f : -5f));
                NormalizeImportedMeshToScale(inst, scale * 1.35f, rockMat, withCollider);
                return inst;
            }
            var go = new GameObject("CanyonBoulder_" + variant);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yRot, 0f);
            go.transform.localScale = scale;
            Mesh mesh = GetSculptedBoulderMesh(variant);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = rockMat;
            if (withCollider) { var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mesh; mc.convex = true; }
            return go;
        }

        /// <summary>
        /// Cohesive Dark-Gunmetal PBR Military Communications Array (matches Frontier Breach dark sci-fi palette!).
        /// </summary>
        public static GameObject CreateSatelliteRelayTower(Vector3 pos, Quaternion rot, Material metalMat, Material darkMat, Color beaconColor)
        {
            var root = new GameObject("FrontierRelayArray");
            root.transform.position = pos;
            root.transform.rotation = rot;
            Material glowMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(beaconColor);

            // Anchored subterranean heavy octagonal concrete/steel footing
            AddCustomMesh(root.transform, GetBeveledOctagonPadMesh(), new Vector3(0f, 0.35f, 0f), new Vector3(2.2f, 1.4f, 2.2f), Vector3.zero, darkMat, true);
            // Armored telemetry base housing
            AddCustomMesh(root.transform, GetArmoredPodMesh(), new Vector3(0f, 1.35f, 0f), new Vector3(2.2f, 1.7f, 2.2f), Vector3.zero, darkMat, true);
            // Central tapered hydraulic mast + 3 angled dark steel buttress legs
            AddSolidPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 3.6f, 0f), new Vector3(0.46f, 2.5f, 0.46f), Vector3.zero, metalMat);
            for (int i = 0; i < 3; i++)
            {
                float a = (i / 3f) * Mathf.PI * 2f;
                AddCustomMesh(root.transform, GetTaperedLimbMesh(),
                    new Vector3(Mathf.Cos(a) * 1.15f, 3.4f, Mathf.Sin(a) * 1.15f),
                    new Vector3(1.1f, 3.2f, 1.1f),
                    new Vector3(Mathf.Sin(a) * 20f, 0f, -Mathf.Cos(a) * 20f), darkMat, false);
            }
            // Precision armored parabolic radar dish + glowing feedhorn + vertical conduit strip
            var gimbal = new GameObject("DishGimbal");
            gimbal.transform.SetParent(root.transform, false);
            gimbal.transform.localPosition = new Vector3(0f, 6.2f, 0f);
            gimbal.transform.localRotation = Quaternion.Euler(-32f, 0f, 0f);
            AddCustomMesh(gimbal.transform, GetParabolicDishMesh(), Vector3.zero, Vector3.one * 2.45f, Vector3.zero, darkMat, false);
            AddCustomMesh(gimbal.transform, GetCurvedFuselageMesh(), new Vector3(0f, 0f, -0.42f), new Vector3(0.85f, 0.85f, 0.65f), Vector3.zero, metalMat, false);
            AddDecoPart(gimbal.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, 1.05f), new Vector3(0.11f, 0.95f, 0.11f), new Vector3(90f, 0f, 0f), metalMat);
            AddDecoPart(gimbal.transform, PrimitiveType.Sphere, new Vector3(0f, 0f, 2.05f), Vector3.one * 0.34f, Vector3.zero, glowMat);
            AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 1.45f, 1.12f), new Vector3(1.1f, 0.14f, 0.08f), Vector3.zero, glowMat);
            return root;
        }

        /// <summary>
        /// Cohesive Armored Sci-Fi Tactical Outpost Bunker (replaces mismatched cartoonish white shelters!).
        /// </summary>
        public static GameObject CreateOutpostShelter(Vector3 pos, Quaternion rot, Material metalMat, Material darkMat, Color trimColor)
        {
            var root = new GameObject("FrontierTacticalBunker");
            root.transform.position = pos;
            root.transform.rotation = rot;
            Material glowMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(trimColor);

            // Anchored subterranean pad base + beveled armored bunker chassis
            AddCustomMesh(root.transform, GetBeveledOctagonPadMesh(), new Vector3(0f, 0.25f, 0f), new Vector3(4.2f, 1.2f, 3.6f), Vector3.zero, darkMat, true);
            AddCustomMesh(root.transform, GetArmoredPodMesh(), new Vector3(0f, 2.0f, 0f), new Vector3(6.2f, 3.4f, 4.8f), Vector3.zero, darkMat, true);
            // Sloped titanium blast canopy + reinforced side armor buttresses
            AddSolidPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 3.75f, 0.15f), new Vector3(5.6f, 0.45f, 5.2f), new Vector3(8f, 0f, 0f), metalMat);
            AddCustomMesh(root.transform, GetArmoredPodMesh(), new Vector3(-3.1f, 1.4f, 0f), new Vector3(0.9f, 2.6f, 3.8f), Vector3.zero, metalMat, true);
            AddCustomMesh(root.transform, GetArmoredPodMesh(), new Vector3( 3.1f, 1.4f, 0f), new Vector3(0.9f, 2.6f, 3.8f), Vector3.zero, metalMat, true);
            // Glowing tactical visor slit & roof relay mast
            AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 2.45f, 2.42f), new Vector3(3.4f, 0.22f, 0.12f), Vector3.zero, glowMat);
            AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(-2.1f, 4.9f, -1.2f), new Vector3(0.10f, 1.2f, 0.10f), Vector3.zero, metalMat);
            AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(-2.1f, 6.1f, -1.2f), Vector3.one * 0.22f, Vector3.zero, glowMat);

            // Photorealistic Poly Haven CC0 industrial barrel beside the bunker for tactile scale
            GameObject barrelPrefab = Resources.Load<GameObject>("PolyHaven/Barrel_01");
            if (barrelPrefab != null)
            {
                var brl = Object.Instantiate(barrelPrefab, root.transform);
                brl.transform.localPosition = new Vector3(3.8f, 0f, 1.5f);
                FitImportedPropToHeight(brl, 1.25f);
                Material bMat = GetPolyHavenBarrelMaterial();
                if (bMat != null)
                    foreach (var r in brl.GetComponentsInChildren<Renderer>()) r.sharedMaterial = bMat;
            }
            return root;
        }

        public static GameObject CreateScrapPartPickupVisual(Material metalMat, Color amberCol)
        {
            var root = new GameObject("ScrapPartPickupVisual");
            Material glow = IdhProceduralPbr.CreateCrystalEnergyMaterial(amberCol);
            AddCustomMesh(root.transform, GetArmoredPodMesh(), Vector3.zero, new Vector3(0.62f, 0.34f, 0.62f), new Vector3(22f, 0f, 18f), metalMat, false);
            AddCustomMesh(root.transform, GetFacetedCrystalMesh(), new Vector3(0f, 0.12f, 0f), Vector3.one * 0.34f, Vector3.zero, glow, false);
            AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.45f, 0f), new Vector3(1.05f, 0.02f, 1.05f), Vector3.zero, IdhProceduralPbr.CreateTranslucentEnergyMaterial(amberCol, 0.34f));
            return root;
        }

        private static Material _cachedFloraStemMat;

        /// <summary>
        /// Grounded Bioluminescent Alien Grass & Glowing Spore-Plant Cluster!
        /// Adds organic frontier flora around boulders, canyon walls & biome approaches.
        /// </summary>
        public static GameObject CreateAlienFloraCluster(Vector3 pos, float scale, Color glowTint, int seed)
        {
            if (_cachedFloraStemMat == null)
            {
                _cachedFloraStemMat = new Material(Shader.Find("Standard"));
                _cachedFloraStemMat.color = new Color(0.14f, 0.28f, 0.22f);
                _cachedFloraStemMat.SetFloat("_Metallic", 0.05f);
                _cachedFloraStemMat.SetFloat("_Glossiness", 0.25f);
            }
            Material bulbMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(glowTint);

            var root = new GameObject("AlienFloraCluster");
            root.transform.position = pos;
            var rng = new System.Random(seed);

            // 5 radiating curved fern/grass blades rooted below ground (y = -0.15m so ZERO floating!)
            for (int i = 0; i < 5; i++)
            {
                float ang = (i / 5f) * 360f + (float)rng.NextDouble() * 35f;
                float tilt = 22f + (float)rng.NextDouble() * 24f;
                float h = (0.75f + (float)rng.NextDouble() * 0.65f) * scale;
                var blade = new GameObject("Frond_" + i);
                blade.transform.SetParent(root.transform, false);
                blade.transform.localPosition = new Vector3(0f, -0.08f, 0f);
                blade.transform.localRotation = Quaternion.Euler(tilt, ang, 0f);
                blade.transform.localScale = new Vector3(0.24f * scale, h, 0.06f * scale);
                blade.AddComponent<MeshFilter>().sharedMesh = GetFacetedCrystalMesh();
                blade.AddComponent<MeshRenderer>().sharedMaterial = _cachedFloraStemMat;
            }

            // 2 glowing bioluminescent alien spore stalks rising from the cluster center
            for (int s = 0; s < 2; s++)
            {
                float sa = (float)rng.NextDouble() * Mathf.PI * 2f;
                float sh = (0.90f + s * 0.35f) * scale;
                Vector3 tip = new Vector3(Mathf.Cos(sa) * 0.25f * scale, sh, Mathf.Sin(sa) * 0.25f * scale);
                AddDecoPart(root.transform, PrimitiveType.Cylinder,
                    new Vector3(tip.x * 0.5f, sh * 0.45f, tip.z * 0.5f),
                    new Vector3(0.05f * scale, sh * 0.5f, 0.05f * scale),
                    new Vector3(tip.z * 28f, 0f, -tip.x * 28f), _cachedFloraStemMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, tip, Vector3.one * (0.20f * scale), Vector3.zero, bulbMat);
            }
            return root;
        }

        /// <summary>
        /// Tactical Arena Cover Pillar / L-Barricade for bob-and-weave gunfights (replaces empty circle-kiting!).
        /// Deeply grounded below y=0 so it NEVER floats on sloped terrain.
        /// </summary>
        public static GameObject CreateTacticalCoverWall(Vector3 pos, float yRotDeg, Material metalMat, Material darkMat, Color trimCol)
        {
            var root = new GameObject("TacticalCoverBulkhead");
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yRotDeg, 0f);
            Material glow = IdhProceduralPbr.CreateCrystalEnergyMaterial(trimCol);

            // Anchored steel bulkhead (sunk -1.4m into terrain, rises +3.0m high for solid cover & sightline breaks!)
            AddSolidPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.9f, 0f), new Vector3(6.8f, 4.4f, 1.35f), Vector3.zero, darkMat);
            AddSolidPart(root.transform, PrimitiveType.Cube, new Vector3(-3.3f, 0.6f, 1.5f), new Vector3(1.3f, 3.8f, 3.6f), Vector3.zero, metalMat);
            AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 2.55f, 0.72f), new Vector3(4.8f, 0.14f, 0.08f), Vector3.zero, glow);
            AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 2.55f, -0.72f), new Vector3(4.8f, 0.14f, 0.08f), Vector3.zero, glow);
            return root;
        }

        /// <summary>
        /// Industrial Sci-Fi Field Power Generator (paired with a 3D spatialized turbine hum loop for rich world ambience!).
        /// </summary>
        public static GameObject CreateFieldPowerGenerator(Vector3 pos, float yRotDeg, Material metalMat, Material darkMat, Color coreCol)
        {
            var root = new GameObject("FieldPowerGenerator");
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yRotDeg, 0f);
            Material glow = IdhProceduralPbr.CreateCrystalEnergyMaterial(coreCol);

            // Anchored octagonal base + armored turbine body + glowing vertical plasma coil core
            AddCustomMesh(root.transform, GetBeveledOctagonPadMesh(), new Vector3(0f, 0.2f, 0f), new Vector3(1.8f, 1.0f, 1.8f), Vector3.zero, darkMat, true);
            AddCustomMesh(root.transform, GetArmoredPodMesh(), new Vector3(0f, 1.45f, 0f), new Vector3(2.2f, 2.2f, 2.6f), Vector3.zero, darkMat, true);
            AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 2.45f, 0f), new Vector3(0.72f, 0.85f, 0.72f), Vector3.zero, glow);
            for (int r = 0; r < 3; r++)
                AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.85f + r * 0.55f, 0f), new Vector3(1.12f, 0.09f, 1.12f), Vector3.zero, metalMat);
            AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(-0.95f, 2.8f, -0.5f), new Vector3(0.22f, 0.9f, 0.22f), Vector3.zero, metalMat);
            AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3( 0.95f, 2.8f, -0.5f), new Vector3(0.22f, 0.9f, 0.22f), Vector3.zero, metalMat);
            return root;
        }

        /// <summary>
        /// Ultra-lightweight 5-stone ground pebble/gravel scatter cluster (no collider — zero physics cost!).
        /// Brings the canyon floor physically to life underfoot!
        /// </summary>
        public static GameObject CreateGroundPebblePatch(Vector3 pos, Material rockMat, int seed)
        {
            var root = new GameObject("GroundPebblePatch");
            root.transform.position = pos;
            var rng = new System.Random(seed);
            for (int i = 0; i < 5; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = 0.25f + (float)rng.NextDouble() * 1.45f;
                float sx = 0.18f + (float)rng.NextDouble() * 0.36f;
                float sy = 0.09f + (float)rng.NextDouble() * 0.18f;
                float sz = 0.18f + (float)rng.NextDouble() * 0.34f;
                var stone = new GameObject("Pebble_" + i);
                stone.transform.SetParent(root.transform, false);
                stone.transform.localPosition = new Vector3(Mathf.Cos(a) * r, sy * 0.25f, Mathf.Sin(a) * r);
                stone.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * 25f, (float)rng.NextDouble() * 360f, 0f);
                stone.transform.localScale = new Vector3(sx, sy, sz);
                stone.AddComponent<MeshFilter>().sharedMesh = GetSculptedBoulderMesh(i % 4);
                var mr = stone.AddComponent<MeshRenderer>();
                mr.sharedMaterial = rockMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return root;
        }

        public static GameObject CreateTurretWreckVisual(Material darkMat)
        {
            var root = new GameObject("DestroyedTurretWreck");
            Material warnGlow = IdhProceduralPbr.CreateCrystalEnergyMaterial(new Color(1.0f, 0.36f, 0.10f));
            AddCustomMesh(root.transform, GetBeveledOctagonPadMesh(), new Vector3(0f, 0.2f, 0f), new Vector3(1.5f, 1.2f, 1.5f), Vector3.zero, darkMat, false);
            AddCustomMesh(root.transform, GetCurvedFuselageMesh(), new Vector3(0.15f, 1.05f, -0.1f), new Vector3(1.0f, 0.85f, 1.0f), new Vector3(24f, 35f, -32f), darkMat, false);
            AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 1.45f, 0f), Vector3.one * 0.28f, Vector3.zero, warnGlow);
            return root;
        }

        /// <summary>
        /// Heavy Two-Leaf Sliding Sci-Fi Armored Blast Door embedded into canyon rock abutments (ZERO side gaps!).
        /// Forward (+Z) aligns perpendicular to the corridor direction; leaves slide cleanly apart along local X.
        /// </summary>
        public static GameObject CreateArmoredBlastDoor(
            Vector3 center,
            float yRotDeg,
            float width,
            float height,
            Material metalMat,
            Material darkMat,
            Material rockMat,
            out Transform leftLeaf,
            out Transform rightLeaf,
            out Renderer[] lockBarRenderers)
        {
            var root = new GameObject("ArmoredBlastDoor");
            root.transform.position = center;
            root.transform.rotation = Quaternion.Euler(0f, yRotDeg, 0f);

            Material amberLock = IdhProceduralPbr.CreateCrystalEnergyMaterial(new Color(1.0f, 0.36f, 0.14f));
            float halfW = width * 0.5f;
            float leafW = halfW - 0.10f;

            // Grounded steel threshold sill + angled bunker jambs + armored overhead bulkhead lintel
            AddSolidPart(root.transform, PrimitiveType.Cube, new Vector3(0f, -height * 0.5f - 0.6f, 0f), new Vector3(width + 8f, 1.4f, 3.2f), Vector3.zero, darkMat);
            AddSolidPart(root.transform, PrimitiveType.Cube, new Vector3(-halfW - 1.6f, 0f, 0f), new Vector3(3.4f, height + 2.4f, 3.2f), new Vector3(0f, 0f, -4f), darkMat);
            AddSolidPart(root.transform, PrimitiveType.Cube, new Vector3( halfW + 1.6f, 0f, 0f), new Vector3(3.4f, height + 2.4f, 3.2f), new Vector3(0f, 0f,  4f), darkMat);
            AddSolidPart(root.transform, PrimitiveType.Cube, new Vector3(0f, height * 0.5f + 1.2f, 0f), new Vector3(width + 7.2f, 2.6f, 3.4f), Vector3.zero, metalMat);

            // Sculpted 3D rock abutments blending both flanks & top seamlessly into the natural canyon mesa walls!
            if (rockMat != null)
            {
                SpawnArchBoulder(root.transform, new Vector3(-halfW - 4.4f, -0.5f, 0f), new Vector3(6.8f, 8.8f, 6.4f), 25f, 0, rockMat, true);
                SpawnArchBoulder(root.transform, new Vector3( halfW + 4.4f, -0.5f, 0f), new Vector3(6.8f, 8.8f, 6.4f), 165f, 1, rockMat, true);
                SpawnArchBoulder(root.transform, new Vector3(-halfW - 2.2f, height * 0.5f + 2.2f, 0f), new Vector3(6.2f, 4.6f, 5.4f), 70f, 2, rockMat, true);
                SpawnArchBoulder(root.transform, new Vector3( halfW + 2.2f, height * 0.5f + 2.2f, 0f), new Vector3(6.2f, 4.6f, 5.4f), 220f, 3, rockMat, true);
            }

            // Left & Right Sliding Armored Steel Leaves
            var lGo = new GameObject("BlastDoorLeft");
            lGo.transform.SetParent(root.transform, false);
            lGo.transform.localPosition = new Vector3(-halfW * 0.5f, 0f, 0f);
            AddSolidPart(lGo.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(leafW, height, 0.85f), Vector3.zero, darkMat);
            AddDecoPart(lGo.transform, PrimitiveType.Cube, new Vector3(0f, 1.1f, 0f), new Vector3(leafW * 0.84f, 0.72f, 1.05f), Vector3.zero, metalMat);
            AddDecoPart(lGo.transform, PrimitiveType.Cube, new Vector3(0f, -1.6f, 0f), new Vector3(leafW * 0.84f, 0.72f, 1.05f), Vector3.zero, metalMat);
            var barL = AddDecoPart(lGo.transform, PrimitiveType.Cube, new Vector3(leafW * 0.45f, 0f, 0f), new Vector3(0.22f, height * 0.78f, 1.12f), Vector3.zero, amberLock);

            var rGo = new GameObject("BlastDoorRight");
            rGo.transform.SetParent(root.transform, false);
            rGo.transform.localPosition = new Vector3( halfW * 0.5f, 0f, 0f);
            AddSolidPart(rGo.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(leafW, height, 0.85f), Vector3.zero, darkMat);
            AddDecoPart(rGo.transform, PrimitiveType.Cube, new Vector3(0f, 1.1f, 0f), new Vector3(leafW * 0.84f, 0.72f, 1.05f), Vector3.zero, metalMat);
            AddDecoPart(rGo.transform, PrimitiveType.Cube, new Vector3(0f, -1.6f, 0f), new Vector3(leafW * 0.84f, 0.72f, 1.05f), Vector3.zero, metalMat);
            var barR = AddDecoPart(rGo.transform, PrimitiveType.Cube, new Vector3(-leafW * 0.45f, 0f, 0f), new Vector3(0.22f, height * 0.78f, 1.12f), Vector3.zero, amberLock);

            leftLeaf = lGo.transform;
            rightLeaf = rGo.transform;
            lockBarRenderers = new[] { barL.GetComponent<Renderer>(), barR.GetComponent<Renderer>() };
            return root;
        }

        public static GameObject CreateDecisionCrystalCore(float scale, Color accent, Material darkMat)
        {
            var root = new GameObject("DecisionCrystalCore");
            Material glowMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(accent);
            AddCustomMesh(root.transform, GetFacetedCrystalMesh(), new Vector3(0f, scale * 0.65f, 0f), Vector3.one * (scale * 0.55f), Vector3.zero, glowMat, false);
            for (int i = 0; i < 4; i++)
            {
                float a = (i / 4f) * Mathf.PI * 2f;
                AddCustomMesh(root.transform, GetTaperedLimbMesh(),
                    new Vector3(Mathf.Cos(a) * (scale * 0.44f), scale * 1.02f, Mathf.Sin(a) * (scale * 0.44f)),
                    new Vector3(0.9f, scale * 0.85f, 0.9f),
                    new Vector3(Mathf.Sin(a) * 14f, 0f, -Mathf.Cos(a) * 14f), darkMat, false);
            }
            return root;
        }

        public static GameObject CreateOptionCrystalTarget(Color moveColor, Material darkMat)
        {
            var root = new GameObject("OptionCrystalTarget");
            Material glowMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(moveColor);
            AddCustomMesh(root.transform, GetFacetedCrystalMesh(), Vector3.zero, new Vector3(1.15f, 1.35f, 1.15f), Vector3.zero, glowMat, false);
            AddDecoPart(root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.15f, 0.08f, 1.15f), Vector3.zero, darkMat);
            return root;
        }

        /// <summary>
        /// High-Detail Non-Blockout Plasma Ammo Canister & Emerald Syphon Orb Pickups!
        /// </summary>
        public static GameObject CreateAmmoCanisterPickupVisual(Material darkMat, Color glowCol)
        {
            var root = new GameObject("AmmoCanisterVisual");
            Material glow = IdhProceduralPbr.CreateCrystalEnergyMaterial(glowCol);
            AddCustomMesh(root.transform, GetAmmoCanisterMesh(), Vector3.zero, Vector3.one * 1.25f, new Vector3(18f, 0f, 12f), darkMat, false);
            AddDecoPart(root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.58f, 0.22f, 0.58f), new Vector3(18f, 0f, 12f), glow);
            AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.45f, 0f), new Vector3(1.10f, 0.02f, 1.10f), Vector3.zero, IdhProceduralPbr.CreateTranslucentEnergyMaterial(glowCol, 0.35f));
            return root;
        }

        public static GameObject CreateSyphonHealthOrbVisual(Color glowCol)
        {
            var root = new GameObject("SyphonOrbVisual");
            Material glow = IdhProceduralPbr.CreateCrystalEnergyMaterial(glowCol);
            AddCustomMesh(root.transform, GetFacetedCrystalMesh(), Vector3.zero, Vector3.one * 0.45f, Vector3.zero, glow, false);
            AddDecoPart(root.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.62f, Vector3.zero, IdhProceduralPbr.CreateTranslucentEnergyMaterial(glowCol, 0.28f));
            return root;
        }

        /// <summary>
        /// Placeable Twin-Barrel Auto-Sentry Turret (returns rotating `headTransform` for tracking enemies!).
        /// </summary>
        public static GameObject CreateSentryTurretVisual(Material metalMat, Material darkMat, Color glowCol, out Transform turretHead)
        {
            var root = new GameObject("AutoSentryTurret");
            Material glow = IdhProceduralPbr.CreateCrystalEnergyMaterial(glowCol);

            // Anchored Tripod Pedestal
            AddCustomMesh(root.transform, GetBeveledOctagonPadMesh(), new Vector3(0f, 0.2f, 0f), new Vector3(1.5f, 1.2f, 1.5f), Vector3.zero, darkMat, false);
            AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.05f, 0f), new Vector3(0.55f, 0.75f, 0.55f), Vector3.zero, metalMat);

            // Rotating Armored Weapon Head
            var head = new GameObject("TurretHead");
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.95f, 0f);
            AddCustomMesh(head.transform, GetCurvedFuselageMesh(), Vector3.zero, new Vector3(1.1f, 0.95f, 1.15f), Vector3.zero, darkMat, false);
            AddDecoPart(head.transform, PrimitiveType.Sphere, new Vector3(0f, 0.32f, 0.38f), Vector3.one * 0.32f, Vector3.zero, glow);
            AddDecoPart(head.transform, PrimitiveType.Cylinder, new Vector3(-0.34f, 0f, 0.95f), new Vector3(0.16f, 0.78f, 0.16f), new Vector3(90f, 0f, 0f), metalMat);
            AddDecoPart(head.transform, PrimitiveType.Cylinder, new Vector3( 0.34f, 0f, 0.95f), new Vector3(0.16f, 0.78f, 0.16f), new Vector3(90f, 0f, 0f), metalMat);
            AddDecoPart(head.transform, PrimitiveType.Sphere, new Vector3(-0.34f, 0f, 1.72f), Vector3.one * 0.14f, Vector3.zero, glow);
            AddDecoPart(head.transform, PrimitiveType.Sphere, new Vector3( 0.34f, 0f, 1.72f), Vector3.one * 0.14f, Vector3.zero, glow);

            turretHead = head.transform;
            return root;
        }

        /// <summary>
        /// Orbiting Autonomous Wingman Combat Drone companion!
        /// </summary>
        public static GameObject CreateCompanionDroneVisual(Material metalMat, Material darkMat, Color glowCol)
        {
            var root = new GameObject("CompanionWingmanDrone");
            Material glow = IdhProceduralPbr.CreateCrystalEnergyMaterial(glowCol);
            AddCustomMesh(root.transform, GetCurvedFuselageMesh(), Vector3.zero, new Vector3(0.75f, 0.65f, 0.90f), Vector3.zero, metalMat, false);
            AddCustomMesh(root.transform, GetDeltaWingMesh(), new Vector3( 0.25f, 0f, 0f), new Vector3(0.55f, 0.55f, 0.55f), Vector3.zero, darkMat, false);
            AddCustomMesh(root.transform, GetDeltaWingMesh(), new Vector3(-0.25f, 0f, 0f), new Vector3(-0.55f, 0.55f, 0.55f), Vector3.zero, darkMat, false);
            AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.04f, 0.68f), Vector3.one * 0.24f, Vector3.zero, glow);
            AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.78f), new Vector3(0.28f, 0.12f, 0.28f), new Vector3(90f, 0f, 0f), glow);
            return root;
        }

        public static GameObject CreatePerkPedestalVisual(PerkKind perk, Color color, Material metalMat, Material darkMat, out GameObject holoObj)
        {
            var root = new GameObject("PedestalVisual_" + perk);
            Material glowMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(color);

            AddCustomMesh(root.transform, GetBeveledOctagonPadMesh(), Vector3.zero, new Vector3(1.15f, 1.4f, 1.15f), Vector3.zero, darkMat, false);
            AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.75f, 0f), new Vector3(0.65f, 0.35f, 0.65f), Vector3.zero, metalMat);
            AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.12f, 0f), new Vector3(0.72f, 0.04f, 0.72f), Vector3.zero, glowMat);

            holoObj = new GameObject("PerkHolo_" + perk);
            holoObj.transform.SetParent(root.transform, false);
            holoObj.transform.localPosition = new Vector3(0f, 2.05f, 0f);

            switch (perk)
            {
                case PerkKind.RapidPlasma:
                    AddDecoPart(holoObj.transform, PrimitiveType.Cylinder, new Vector3(-0.14f, 0f, 0f), new Vector3(0.14f, 0.58f, 0.14f), new Vector3(0f, 0f, 90f), glowMat);
                    AddDecoPart(holoObj.transform, PrimitiveType.Cylinder, new Vector3(0.14f, 0.18f, 0f), new Vector3(0.14f, 0.58f, 0.14f), new Vector3(0f, 0f, 90f), glowMat);
                    break;
                case PerkKind.ShockwaveRounds:
                    AddDecoPart(holoObj.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.45f, Vector3.zero, glowMat);
                    AddDecoPart(holoObj.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.05f, 0.05f, 1.05f), new Vector3(25f, 0f, 20f), glowMat);
                    break;
                case PerkKind.TurboJetpack:
                    AddDecoPart(holoObj.transform, PrimitiveType.Cylinder, new Vector3(-0.22f, 0f, 0f), new Vector3(0.24f, 0.48f, 0.24f), Vector3.zero, glowMat);
                    AddDecoPart(holoObj.transform, PrimitiveType.Cylinder, new Vector3(0.22f, 0f, 0f), new Vector3(0.24f, 0.48f, 0.24f), Vector3.zero, glowMat);
                    break;
                case PerkKind.SpeedBoosters:
                    AddCustomMesh(holoObj.transform, GetDeltaWingMesh(), new Vector3(-0.35f, 0f, 0f), Vector3.one * 0.55f, new Vector3(0f, 0f, 20f), glowMat, false);
                    break;
                case PerkKind.ShieldMatrix:
                    AddCustomMesh(holoObj.transform, GetArmoredPodMesh(), Vector3.zero, new Vector3(0.75f, 0.90f, 0.35f), Vector3.zero, glowMat, false);
                    break;
                case PerkKind.MedGel:
                    AddDecoPart(holoObj.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.26f, 0.86f, 0.22f), Vector3.zero, glowMat);
                    AddDecoPart(holoObj.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.86f, 0.26f, 0.22f), Vector3.zero, glowMat);
                    break;
                case PerkKind.AmmoSupply:
                    AddCustomMesh(holoObj.transform, GetAmmoCanisterMesh(), Vector3.zero, Vector3.one * 1.45f, new Vector3(16f, 0f, 14f), glowMat, false);
                    break;
                case PerkKind.WeaponOverclock:
                    AddCustomMesh(holoObj.transform, GetFacetedCrystalMesh(), Vector3.zero, new Vector3(0.65f, 0.85f, 0.65f), new Vector3(0f, 0f, 25f), glowMat, false);
                    break;
                case PerkKind.CompanionDrone:
                    AddCustomMesh(holoObj.transform, GetCurvedFuselageMesh(), Vector3.zero, Vector3.one * 0.65f, Vector3.zero, glowMat, false);
                    AddCustomMesh(holoObj.transform, GetDeltaWingMesh(), new Vector3(0.2f, 0f, 0f), Vector3.one * 0.45f, Vector3.zero, glowMat, false);
                    AddCustomMesh(holoObj.transform, GetDeltaWingMesh(), new Vector3(-0.2f, 0f, 0f), new Vector3(-0.45f, 0.45f, 0.45f), Vector3.zero, glowMat, false);
                    break;
                default: // ApexDamageRelic
                    AddCustomMesh(holoObj.transform, GetFacetedCrystalMesh(), Vector3.zero, Vector3.one * 0.72f, Vector3.zero, glowMat, false);
                    break;
            }
            return root;
        }

        public static GameObject CreateDropBombVisual(Material darkMat, Color glowCol)
        {
            var root = new GameObject("DropBombWarhead");
            Material glowMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(glowCol);
            AddCustomMesh(root.transform, GetCurvedFuselageMesh(), Vector3.zero, new Vector3(0.65f, 0.65f, 0.82f), new Vector3(90f, 0f, 0f), darkMat, false);
            AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, -0.72f, 0f), Vector3.one * 0.34f, Vector3.zero, glowMat);
            AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.56f, 0f), new Vector3(0.88f, 0.32f, 0.06f), Vector3.zero, darkMat);
            AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.56f, 0f), new Vector3(0.06f, 0.32f, 0.88f), Vector3.zero, darkMat);
            return root;
        }

        public static GameObject CreatePlayerGrenadeVisual(Material darkMat, Color glowCol)
        {
            var root = new GameObject("PlasmaFragGrenade");
            Material glowMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(glowCol);
            AddCustomMesh(root.transform, GetAmmoCanisterMesh(), Vector3.zero, Vector3.one * 0.82f, Vector3.zero, darkMat, false);
            AddDecoPart(root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.42f, 0.08f, 0.42f), Vector3.zero, glowMat);
            return root;
        }

        // ==================== NON-BLOCKOUT SCULPTED ENEMIES & BOSSES ====================

        public static GameObject BuildHighFidelityEnemy(
            EnemyKind kind,
            Color accentColor,
            Material metalMat,
            Material darkMat,
            out Transform animPartA,
            out Transform animPartB)
        {
            animPartA = null;
            animPartB = null;

            Material armorMat = new Material(darkMat) { color = Color.Lerp(new Color(0.18f, 0.21f, 0.26f), accentColor, 0.22f) };
            Material plateMat = new Material(metalMat) { color = Color.Lerp(new Color(0.46f, 0.52f, 0.60f), accentColor, 0.16f) };
            Material glowMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(accentColor);
            var root = new GameObject("UnitMesh_" + kind);

            if (kind == EnemyKind.GroundScout)
            {
                // Sculpted Curved Carapace Arachnid Stalker (4 tapered legs!)
                AddCustomMesh(root.transform, GetCurvedFuselageMesh(), new Vector3(0f, 0.92f, 0f), new Vector3(1.10f, 0.72f, 0.98f), Vector3.zero, armorMat, false);
                AddCustomMesh(root.transform, GetArmoredPodMesh(), new Vector3(0f, 1.08f, 0.15f), new Vector3(0.85f, 0.42f, 0.95f), Vector3.zero, plateMat, false);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(-0.22f, 1.02f, 0.88f), Vector3.one * 0.20f, Vector3.zero, glowMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3( 0.22f, 1.02f, 0.88f), Vector3.one * 0.20f, Vector3.zero, glowMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 1.15f, -0.58f), Vector3.one * 0.36f, Vector3.zero, glowMat);

                var leftPair = new GameObject("SpiderLegsL"); leftPair.transform.SetParent(root.transform, false); leftPair.transform.localPosition = new Vector3(-0.48f, 0.92f, 0f);
                var rightPair = new GameObject("SpiderLegsR"); rightPair.transform.SetParent(root.transform, false); rightPair.transform.localPosition = new Vector3(0.48f, 0.92f, 0f);
                foreach (float zOff in new[] { 0.44f, -0.44f })
                {
                    AddCustomMesh(leftPair.transform, GetTaperedLimbMesh(), new Vector3(-0.55f, 0.10f, zOff), new Vector3(0.85f, 1.10f, 0.85f), new Vector3(0f, 0f, -28f), plateMat, false);
                    AddCustomMesh(rightPair.transform, GetTaperedLimbMesh(), new Vector3( 0.55f, 0.10f, zOff), new Vector3(0.85f, 1.10f, 0.85f), new Vector3(0f, 0f,  28f), plateMat, false);
                }
                animPartA = leftPair.transform; animPartB = rightPair.transform;
            }
            else if (kind == EnemyKind.GroundJuggernaut)
            {
                // Curved Armored Juggernaut Titan + Curved Energy Riot Shield!
                Material energyShieldMat = IdhProceduralPbr.CreateTranslucentEnergyMaterial(new Color(1.0f, 0.52f, 0.14f), 0.34f);
                AddCustomMesh(root.transform, GetArmoredPodMesh(), new Vector3(0f, 2.05f, 0f), new Vector3(1.85f, 1.45f, 1.50f), Vector3.zero, armorMat, false);
                AddCustomMesh(root.transform, GetArmoredPodMesh(), new Vector3(-1.05f, 2.48f, 0f), new Vector3(0.75f, 0.65f, 0.85f), new Vector3(0f, 0f, 18f), plateMat, false);
                AddCustomMesh(root.transform, GetArmoredPodMesh(), new Vector3( 1.05f, 2.48f, 0f), new Vector3(0.75f, 0.65f, 0.85f), new Vector3(0f, 0f, -18f), plateMat, false);
                // Armored Dome Helmet + Glowing Crit Visor
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 2.86f, 0.10f), new Vector3(0.72f, 0.56f, 0.72f), Vector3.zero, plateMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 2.88f, 0.42f), new Vector3(0.52f, 0.18f, 0.18f), Vector3.zero, glowMat);
                // Heavy Mortar Cannon + Physical Energy Riot Shield with its own exact collider hitbox!
                AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(1.18f, 2.55f, 0.58f), new Vector3(0.36f, 0.92f, 0.36f), new Vector3(90f, 0f, 0f), armorMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(1.18f, 2.55f, 1.45f), Vector3.one * 0.28f, Vector3.zero, glowMat);
                var riotShield = AddCustomMesh(root.transform, GetArmoredPodMesh(), new Vector3(-0.78f, 1.85f, 1.48f), new Vector3(1.26f, 1.95f, 0.24f), new Vector3(0f, -14f, 0f), energyShieldMat, false);
                var shieldBox = riotShield.AddComponent<BoxCollider>();
                shieldBox.size = new Vector3(1.10f, 1.25f, 1.10f);
                riotShield.AddComponent<IdhEnemyShieldCollider>();

                var leftLeg = new GameObject("HeavyLegL"); leftLeg.transform.SetParent(root.transform, false); leftLeg.transform.localPosition = new Vector3(-0.56f, 1.38f, 0f);
                var rightLeg = new GameObject("HeavyLegR"); rightLeg.transform.SetParent(root.transform, false); rightLeg.transform.localPosition = new Vector3( 0.56f, 1.38f, 0f);
                AddCustomMesh(leftLeg.transform, GetTaperedLimbMesh(), Vector3.zero, new Vector3(1.75f, 1.38f, 1.75f), Vector3.zero, plateMat, false);
                AddCustomMesh(rightLeg.transform, GetTaperedLimbMesh(), Vector3.zero, new Vector3(1.75f, 1.38f, 1.75f), Vector3.zero, plateMat, false);
                animPartA = leftLeg.transform; animPartB = rightLeg.transform;
            }
            else if (kind == EnemyKind.GroundBossColossus)
            {
                // Towering Sculpted Quad-Legged Goliath Siege Behemoth (~7.5m tall!)
                AddCustomMesh(root.transform, GetArmoredPodMesh(), new Vector3(0f, 4.5f, 0f), new Vector3(4.2f, 2.5f, 4.6f), Vector3.zero, armorMat, false);
                AddCustomMesh(root.transform, GetCurvedFuselageMesh(), new Vector3(0f, 5.8f, 0.2f), new Vector3(2.8f, 1.6f, 2.6f), Vector3.zero, plateMat, false);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 4.7f, 2.3f), new Vector3(2.2f, 0.72f, 0.55f), Vector3.zero, glowMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 4.2f, 0f), Vector3.one * 2.2f, Vector3.zero, glowMat);
                // Dorsal Siege Mortar + Twin Side Gatling Nacelles
                AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 7.1f, 0.35f), new Vector3(0.90f, 2.3f, 0.90f), new Vector3(52f, 0f, 0f), armorMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 8.2f, 1.85f), Vector3.one * 0.72f, Vector3.zero, glowMat);
                AddCustomMesh(root.transform, GetCurvedFuselageMesh(), new Vector3(-2.65f, 4.4f, 0.8f), new Vector3(1.2f, 1.1f, 2.2f), Vector3.zero, plateMat, false);
                AddCustomMesh(root.transform, GetCurvedFuselageMesh(), new Vector3( 2.65f, 4.4f, 0.8f), new Vector3(1.2f, 1.1f, 2.2f), Vector3.zero, plateMat, false);

                var legA = new GameObject("ColossusLegsA"); legA.transform.SetParent(root.transform, false); legA.transform.localPosition = new Vector3(0f, 3.6f, 0f);
                var legB = new GameObject("ColossusLegsB"); legB.transform.SetParent(root.transform, false); legB.transform.localPosition = new Vector3(0f, 3.6f, 0f);
                foreach (Vector2 c in new[] { new Vector2(-2.2f, 1.8f), new Vector2(2.2f, -1.8f) })
                    AddCustomMesh(legA.transform, GetTaperedLimbMesh(), new Vector3(c.x, 0f, c.y), new Vector3(3.4f, 3.6f, 3.4f), new Vector3(0f, 0f, c.x > 0 ? -12f : 12f), plateMat, false);
                foreach (Vector2 c in new[] { new Vector2(2.2f, 1.8f), new Vector2(-2.2f, -1.8f) })
                    AddCustomMesh(legB.transform, GetTaperedLimbMesh(), new Vector3(c.x, 0f, c.y), new Vector3(3.4f, 3.6f, 3.4f), new Vector3(0f, 0f, c.x > 0 ? -12f : 12f), plateMat, false);
                animPartA = legA.transform; animPartB = legB.transform;
            }
            else if (kind == EnemyKind.GroundRobot)
            {
                // Sleek Tapered Bipedal Assault Strider (octagonal curved torso + dome head + tapered legs!)
                AddCustomMesh(root.transform, GetArmoredPodMesh(), new Vector3(0f, 1.80f, 0f), new Vector3(1.15f, 1.05f, 1.05f), new Vector3(8f, 0f, 0f), armorMat, false);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 2.42f, 0.08f), new Vector3(0.56f, 0.44f, 0.56f), Vector3.zero, plateMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 2.42f, 0.34f), new Vector3(0.42f, 0.14f, 0.14f), Vector3.zero, glowMat);
                AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(-0.76f, 2.02f, 0.22f), new Vector3(0.22f, 0.58f, 0.22f), new Vector3(90f, 0f, 0f), plateMat);
                AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3( 0.76f, 2.02f, 0.22f), new Vector3(0.22f, 0.58f, 0.22f), new Vector3(90f, 0f, 0f), plateMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 1.82f, -0.48f), Vector3.one * 0.34f, Vector3.zero, glowMat);

                var leftLeg = new GameObject("LeftLeg"); leftLeg.transform.SetParent(root.transform, false); leftLeg.transform.localPosition = new Vector3(-0.36f, 1.28f, 0f);
                var rightLeg = new GameObject("RightLeg"); rightLeg.transform.SetParent(root.transform, false); rightLeg.transform.localPosition = new Vector3( 0.36f, 1.28f, 0f);
                AddCustomMesh(leftLeg.transform, GetTaperedLimbMesh(), Vector3.zero, new Vector3(1.15f, 1.28f, 1.15f), Vector3.zero, plateMat, false);
                AddCustomMesh(rightLeg.transform, GetTaperedLimbMesh(), Vector3.zero, new Vector3(1.15f, 1.28f, 1.15f), Vector3.zero, plateMat, false);
                animPartA = leftLeg.transform; animPartB = rightLeg.transform;
            }
            else if (kind == EnemyKind.AirStriker)
            {
                // Sleek Curved-Fuselage Swept-Delta Stealth Interceptor!
                AddCustomMesh(root.transform, GetCurvedFuselageMesh(), Vector3.zero, new Vector3(1.05f, 0.85f, 1.35f), Vector3.zero, armorMat, false);
                AddCustomMesh(root.transform, GetDeltaWingMesh(), new Vector3( 0.32f, 0f, -0.10f), new Vector3(1.15f, 1.0f, 1.15f), Vector3.zero, plateMat, false);
                AddCustomMesh(root.transform, GetDeltaWingMesh(), new Vector3(-0.32f, 0f, -0.10f), new Vector3(-1.15f, 1.0f, 1.15f), Vector3.zero, plateMat, false);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.08f, 1.05f), new Vector3(0.38f, 0.24f, 0.30f), Vector3.zero, glowMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 0f, -1.28f), new Vector3(0.42f, 0.30f, 0.32f), Vector3.zero, glowMat);
            }
            else if (kind == EnemyKind.MiniBossGunship)
            {
                // Aerodynamic Twin-Nacelle VTOL Heavy Gunship
                AddCustomMesh(root.transform, GetCurvedFuselageMesh(), Vector3.zero, new Vector3(2.0f, 1.55f, 2.25f), Vector3.zero, armorMat, false);
                AddCustomMesh(root.transform, GetDeltaWingMesh(), new Vector3( 0.75f, 0.1f, -0.2f), new Vector3(1.55f, 1.3f, 1.45f), Vector3.zero, plateMat, false);
                AddCustomMesh(root.transform, GetDeltaWingMesh(), new Vector3(-0.75f, 0.1f, -0.2f), new Vector3(-1.55f, 1.3f, 1.45f), Vector3.zero, plateMat, false);
                AddCustomMesh(root.transform, GetCurvedFuselageMesh(), new Vector3(-2.15f, 0.05f, -0.2f), new Vector3(0.85f, 0.85f, 1.45f), Vector3.zero, armorMat, false);
                AddCustomMesh(root.transform, GetCurvedFuselageMesh(), new Vector3( 2.15f, 0.05f, -0.2f), new Vector3(0.85f, 0.85f, 1.45f), Vector3.zero, armorMat, false);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.25f, 1.75f), new Vector3(0.95f, 0.42f, 0.45f), Vector3.zero, glowMat);
                var rotor = new GameObject("TopRadarArray"); rotor.transform.SetParent(root.transform, false); rotor.transform.localPosition = new Vector3(0f, 0.95f, -0.35f);
                AddDecoPart(rotor.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(1.8f, 0.10f, 0.24f), Vector3.zero, glowMat);
                animPartA = rotor.transform;
            }
            else // SectorBoss (Aerial Dreadnought)
            {
                AddCustomMesh(root.transform, GetCurvedFuselageMesh(), Vector3.zero, new Vector3(3.4f, 2.4f, 3.8f), Vector3.zero, armorMat, false);
                AddCustomMesh(root.transform, GetDeltaWingMesh(), new Vector3( 1.2f, 0.1f, -0.2f), new Vector3(2.8f, 2.2f, 2.6f), Vector3.zero, plateMat, false);
                AddCustomMesh(root.transform, GetDeltaWingMesh(), new Vector3(-1.2f, 0.1f, -0.2f), new Vector3(-2.8f, 2.2f, 2.6f), Vector3.zero, plateMat, false);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.5f, 2.8f), new Vector3(1.8f, 0.6f, 0.6f), Vector3.zero, glowMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, -0.8f, 0.3f), Vector3.one * 1.65f, Vector3.zero, glowMat);

                var gyro = new GameObject("BossReactorGyro"); gyro.transform.SetParent(root.transform, false);
                for (int i = 0; i < 4; i++)
                {
                    float a = (i / 4f) * Mathf.PI * 2f;
                    AddCustomMesh(gyro.transform, GetFacetedCrystalMesh(), new Vector3(Mathf.Cos(a) * 4.4f, 0.2f, Mathf.Sin(a) * 4.4f), new Vector3(0.85f, 1.35f, 0.85f), Vector3.zero, glowMat, false);
                }
                animPartA = gyro.transform;
            }
            return root;
        }

        // ==================== HELPERS ====================

        private static GameObject AddCustomMesh(Transform parent, Mesh mesh, Vector3 pos, Vector3 scale, Vector3 euler, Material mat, bool collider)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider) { var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mesh; mc.convex = true; }
            return go;
        }

        private static void AddFlatTri(List<Vector3> verts, List<Vector2> uvs, List<int> tris, Vector3 a, Vector3 b, Vector3 c)
        {
            int idx = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            uvs.Add(new Vector2(0.5f, 1f)); uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(1f, 0f));
            tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
        }

        private static void AddFlatQuad(List<Vector3> verts, List<Vector2> uvs, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int idx = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            uvs.Add(new Vector2(0f, 1f)); uvs.Add(new Vector2(1f, 1f)); uvs.Add(new Vector2(1f, 0f)); uvs.Add(new Vector2(0f, 0f));
            tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
        }

        private static GameObject AddDecoPart(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject AddSolidPart(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
    }
}
