using System.Collections.Generic;
using UnityEngine;

namespace IdhHarness
{
    /// <summary>
    /// Procedural High-Fidelity PBR Geometry & Articulated Unit Kit for Frontier Breach v7.
    /// Everything shares the exact same real 2K Poly Haven PBR material language
    /// (canyon rock, cliff basalt, brushed sci-fi metal + glowing crystal/plasma energy),
    /// eliminating mismatched low-poly cartoon/blocky assets.
    /// </summary>
    public static class IdhHighFidelityMeshes
    {
        private static Mesh _octaPadMesh;
        private static Mesh _crystalPrismMesh;
        private static Mesh _parabolicDishMesh;
        private static Mesh _spikedMineMesh;
        private static readonly Mesh[] _boulderVariants = new Mesh[4];

        // ==================== PROCEDURAL MESH GENERATORS ====================

        /// <summary>
        /// Beveled octagonal sci-fi landing pad with sloped rim chamfer.
        /// Native radius = 1.0, height = 0.25 (bottom at y=0, top at y=0.25).
        /// </summary>
        public static Mesh GetBeveledOctagonPadMesh()
        {
            if (_octaPadMesh != null) return _octaPadMesh;

            const int sides = 8;
            float rOuter = 1.0f;
            float rTop = 0.88f;
            float h = 0.25f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Center top vertex (index 0)
            verts.Add(new Vector3(0f, h, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));

            // Top inner ring (1..8)
            for (int i = 0; i < sides; i++)
            {
                float a = (i / (float)sides) * Mathf.PI * 2f + Mathf.PI / 8f;
                verts.Add(new Vector3(Mathf.Cos(a) * rTop, h, Mathf.Sin(a) * rTop));
                uvs.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.44f, 0.5f + Mathf.Sin(a) * 0.44f));
            }

            // Bottom outer ring (9..16)
            for (int i = 0; i < sides; i++)
            {
                float a = (i / (float)sides) * Mathf.PI * 2f + Mathf.PI / 8f;
                verts.Add(new Vector3(Mathf.Cos(a) * rOuter, 0f, Mathf.Sin(a) * rOuter));
                uvs.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
            }

            // Top cap
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                tris.Add(0);
                tris.Add(1 + next);
                tris.Add(1 + i);
            }

            // Beveled skirt
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                int t0 = 1 + i;
                int t1 = 1 + next;
                int b0 = 9 + i;
                int b1 = 9 + next;

                tris.Add(t0); tris.Add(t1); tris.Add(b0);
                tris.Add(t1); tris.Add(b1); tris.Add(b0);
            }

            var mesh = new Mesh { name = "OctagonalBeveledPad" };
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
        /// Faceted double-terminated hexagonal energy crystal prism (height ~2.0m, centered at 0).
        /// </summary>
        public static Mesh GetFacetedCrystalMesh()
        {
            if (_crystalPrismMesh != null) return _crystalPrismMesh;

            const int sides = 6;
            float r = 0.48f;
            float hMid = 0.55f;
            float hTip = 1.05f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            Vector3 topTip = new Vector3(0f, hTip, 0f);
            Vector3 botTip = new Vector3(0f, -hTip, 0f);
            Vector3[] upRing = new Vector3[sides];
            Vector3[] dnRing = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (i / (float)sides) * Mathf.PI * 2f;
                upRing[i] = new Vector3(Mathf.Cos(a) * r, hMid, Mathf.Sin(a) * r);
                dnRing[i] = new Vector3(Mathf.Cos(a) * (r * 0.88f), -hMid, Mathf.Sin(a) * (r * 0.88f));
            }

            // Build sharp flat-faceted faces so specular highlights pop like cut quartz!
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                AddFlatTri(verts, uvs, tris, topTip, upRing[next], upRing[i]);
                AddFlatQuad(verts, uvs, tris, upRing[i], upRing[next], dnRing[next], dnRing[i]);
                AddFlatTri(verts, uvs, tris, botTip, dnRing[i], dnRing[next]);
            }

            var mesh = new Mesh { name = "FacetedCrystalPrism" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            _crystalPrismMesh = mesh;
            return mesh;
        }

        /// <summary>
        /// Smooth curved parabolic satellite dish mesh facing +Z (radius = 1.0).
        /// </summary>
        public static Mesh GetParabolicDishMesh()
        {
            if (_parabolicDishMesh != null) return _parabolicDishMesh;

            const int segs = 16;
            const int rings = 6;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float rad = t;
                float z = t * t * 0.42f;
                for (int s = 0; s <= segs; s++)
                {
                    float a = (s / (float)segs) * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad, z));
                    uvs.Add(new Vector2(0.5f + Mathf.Cos(a) * rad * 0.5f, 0.5f + Mathf.Sin(a) * rad * 0.5f));
                }
            }

            int stride = segs + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int i0 = r * stride + s;
                    int i1 = i0 + 1;
                    int i2 = (r + 1) * stride + s;
                    int i3 = i2 + 1;

                    // Front concave face
                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i1); tris.Add(i2); tris.Add(i3);
                    // Back convex face (double-sided dish)
                    tris.Add(i0); tris.Add(i1); tris.Add(i2);
                    tris.Add(i1); tris.Add(i3); tris.Add(i2);
                }
            }

            var mesh = new Mesh { name = "ParabolicDish" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            _parabolicDishMesh = mesh;
            return mesh;
        }

        /// <summary>
        /// Organic noise-sculpted canyon boulder mesh that matches the 2K canyon/cave PBR terrain!
        /// </summary>
        public static Mesh GetSculptedBoulderMesh(int variantIndex)
        {
            int idx = Mathf.Abs(variantIndex) % _boulderVariants.Length;
            if (_boulderVariants[idx] != null) return _boulderVariants[idx];

            const int lat = 10;
            const int lon = 14;
            float seedX = 13.7f + idx * 31.3f;
            float seedZ = 27.1f + idx * 19.7f;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int y = 0; y <= lat; y++)
            {
                float v = y / (float)lat;
                float phi = v * Mathf.PI;
                for (int x = 0; x <= lon; x++)
                {
                    float u = x / (float)lon;
                    float theta = u * Mathf.PI * 2f;

                    Vector3 dir = new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(theta),
                        Mathf.Cos(phi),
                        Mathf.Sin(phi) * Mathf.Sin(theta)
                    );

                    // Stratified sandstone / basalt noise displacement
                    float n1 = Mathf.PerlinNoise(dir.x * 1.4f + seedX, dir.z * 1.4f + seedZ);
                    float n2 = Mathf.PerlinNoise(dir.y * 2.8f + seedZ, (dir.x + dir.z) * 1.8f + seedX);
                    float strata = Mathf.Sin(dir.y * 9f + n1 * 2.2f) * 0.08f;
                    float r = 0.72f + n1 * 0.36f + n2 * 0.16f + strata;

                    Vector3 p = new Vector3(dir.x * r * 1.15f, dir.y * r * 0.85f, dir.z * r * 1.10f);
                    // Flatten underside slightly so boulders sit naturally embedded in canyon soil
                    if (p.y < -0.35f) p.y = -0.35f + (p.y + 0.35f) * 0.25f;

                    verts.Add(p);
                    uvs.Add(new Vector2(u * 2.5f, v * 2.5f));
                }
            }

            int stride = lon + 1;
            for (int y = 0; y < lat; y++)
            {
                for (int x = 0; x < lon; x++)
                {
                    int i0 = y * stride + x;
                    int i1 = i0 + 1;
                    int i2 = (y + 1) * stride + x;
                    int i3 = i2 + 1;

                    tris.Add(i0); tris.Add(i1); tris.Add(i2);
                    tris.Add(i1); tris.Add(i3); tris.Add(i2);
                }
            }

            var mesh = new Mesh { name = "SculptedCanyonBoulder_" + idx };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            _boulderVariants[idx] = mesh;
            return mesh;
        }

        /// <summary>
        /// Spiked octahedral proximity plasma mine mesh (replaces plain orange cubes!).
        /// </summary>
        public static Mesh GetSpikedMineMesh()
        {
            if (_spikedMineMesh != null) return _spikedMineMesh;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // 8 octahedral faces with extruded spikes
            Vector3[] corners =
            {
                new Vector3(0, 0.55f, 0), new Vector3(0, -0.55f, 0),
                new Vector3(0.55f, 0, 0), new Vector3(-0.55f, 0, 0),
                new Vector3(0, 0, 0.55f), new Vector3(0, 0, -0.55f)
            };
            int[,] faces =
            {
                {0,4,2}, {0,2,5}, {0,5,3}, {0,3,4},
                {1,2,4}, {1,5,2}, {1,3,5}, {1,4,3}
            };
            for (int f = 0; f < 8; f++)
            {
                Vector3 a = corners[faces[f, 0]];
                Vector3 b = corners[faces[f, 1]];
                Vector3 c = corners[faces[f, 2]];
                Vector3 center = (a + b + c) / 3f;
                Vector3 spike = center.normalized * 0.78f;
                AddFlatTri(verts, uvs, tris, a, b, spike);
                AddFlatTri(verts, uvs, tris, b, c, spike);
                AddFlatTri(verts, uvs, tris, c, a, spike);
            }

            var mesh = new Mesh { name = "SpikedPlasmaMine" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            _spikedMineMesh = mesh;
            return mesh;
        }

        // ==================== COHESIVE WORLD STRUCTURES & PROPS ====================

        public static GameObject CreateBeveledPad(string name, Vector3 pos, float radius, float heightScale, Material padMat, Color trimColor)
        {
            var root = new GameObject(name);
            root.transform.position = pos;

            var pad = new GameObject("OctaPadBody");
            pad.transform.SetParent(root.transform, false);
            pad.transform.localScale = new Vector3(radius, heightScale, radius);
            pad.AddComponent<MeshFilter>().sharedMesh = GetBeveledOctagonPadMesh();
            var mr = pad.AddComponent<MeshRenderer>();
            mr.sharedMaterial = padMat;
            pad.AddComponent<MeshCollider>().sharedMesh = GetBeveledOctagonPadMesh();

            // Subtle glowing conduit trim ring inlaid near the top rim
            Material trimMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(trimColor);
            for (int i = 0; i < 8; i++)
            {
                float a = (i / 8f) * Mathf.PI * 2f;
                var strip = AddDecoPart(root.transform, PrimitiveType.Cube,
                    new Vector3(Mathf.Cos(a) * (radius * 0.80f), 0.25f * heightScale + 0.015f, Mathf.Sin(a) * (radius * 0.80f)),
                    new Vector3(radius * 0.56f, 0.04f, 0.14f),
                    new Vector3(0f, -a * Mathf.Rad2Deg + 90f, 0f),
                    trimMat);
                strip.name = "TrimConduit_" + i;
            }
            return root;
        }

        public static GameObject CreateSculptedBoulder(Vector3 pos, Vector3 scale, float yRot, int variant, Material rockMat, bool withCollider)
        {
            var go = new GameObject("CanyonBoulder_" + variant);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yRot, 0f);
            go.transform.localScale = scale;

            Mesh mesh = GetSculptedBoulderMesh(variant);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = rockMat;
            if (withCollider)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mesh;
                mc.convex = true;
            }
            return go;
        }

        public static GameObject CreateSatelliteRelayTower(Vector3 pos, Quaternion rot, Material metalMat, Material darkMat, Color beaconColor)
        {
            var root = new GameObject("SatelliteRelayTower");
            root.transform.position = pos;
            root.transform.rotation = rot;

            Material glowMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(beaconColor);

            // Armored concrete/metal base plinth
            AddSolidPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(2.8f, 1.0f, 2.8f), new Vector3(0f, 45f, 0f), darkMat);
            // Tapered central mast + diagonal support struts
            AddSolidPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 3.2f, 0f), new Vector3(0.45f, 2.6f, 0.45f), Vector3.zero, metalMat);
            for (int i = 0; i < 3; i++)
            {
                float a = (i / 3f) * Mathf.PI * 2f;
                AddDecoPart(root.transform, PrimitiveType.Cube,
                    new Vector3(Mathf.Cos(a) * 0.85f, 2.2f, Mathf.Sin(a) * 0.85f),
                    new Vector3(0.18f, 3.6f, 0.18f),
                    new Vector3(Mathf.Sin(a) * 18f, 0f, -Mathf.Cos(a) * 18f),
                    darkMat);
            }

            // Gimbal head + curved parabolic dish tilted skyward
            var gimbal = new GameObject("DishGimbal");
            gimbal.transform.SetParent(root.transform, false);
            gimbal.transform.localPosition = new Vector3(0f, 5.8f, 0f);
            gimbal.transform.localRotation = Quaternion.Euler(-34f, 0f, 0f);

            var dish = new GameObject("ParabolicDish");
            dish.transform.SetParent(gimbal.transform, false);
            dish.transform.localScale = Vector3.one * 2.15f;
            dish.AddComponent<MeshFilter>().sharedMesh = GetParabolicDishMesh();
            dish.AddComponent<MeshRenderer>().sharedMaterial = metalMat;

            // Receiver needle + glowing signal tip
            AddDecoPart(gimbal.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.95f), new Vector3(0.10f, 0.85f, 0.10f), new Vector3(90f, 0f, 0f), darkMat);
            AddDecoPart(gimbal.transform, PrimitiveType.Sphere, new Vector3(0f, 0f, 1.85f), Vector3.one * 0.36f, Vector3.zero, glowMat);

            return root;
        }

        public static GameObject CreateOutpostShelter(Vector3 pos, Quaternion rot, Material metalMat, Material darkMat, Color trimColor)
        {
            var root = new GameObject("SectorOutpostShelter");
            root.transform.position = pos;
            root.transform.rotation = rot;
            Material glowMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(trimColor);

            // Sloped armored bunker hull (not a flat box!)
            AddSolidPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 1.6f, 0f), new Vector3(5.6f, 3.2f, 4.4f), Vector3.zero, darkMat);
            // Angled armored side buttresses
            AddSolidPart(root.transform, PrimitiveType.Cube, new Vector3(-3.0f, 1.4f, 0f), new Vector3(1.1f, 3.1f, 3.8f), new Vector3(0f, 0f, -16f), metalMat);
            AddSolidPart(root.transform, PrimitiveType.Cube, new Vector3(3.0f, 1.4f, 0f), new Vector3(1.1f, 3.1f, 3.8f), new Vector3(0f, 0f, 16f), metalMat);
            // Sloped roof cowling + comms vents
            AddSolidPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 3.4f, -0.2f), new Vector3(5.2f, 0.65f, 4.8f), new Vector3(6f, 0f, 0f), metalMat);
            // Glowing armored visor strip & side status strips
            AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 2.35f, 2.25f), new Vector3(3.6f, 0.34f, 0.14f), Vector3.zero, glowMat);
            AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.85f, 2.24f), new Vector3(2.2f, 1.7f, 0.16f), Vector3.zero, metalMat);

            return root;
        }

        public static GameObject CreateDecisionCrystalCore(float scale, Color accent, Material darkMat)
        {
            var root = new GameObject("DecisionCrystalCore");
            Material glowMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(accent);

            // Central cut crystal obelisk
            var crystal = new GameObject("CoreCrystal");
            crystal.transform.SetParent(root.transform, false);
            crystal.transform.localPosition = new Vector3(0f, scale * 0.65f, 0f);
            crystal.transform.localScale = Vector3.one * (scale * 0.55f);
            crystal.AddComponent<MeshFilter>().sharedMesh = GetFacetedCrystalMesh();
            crystal.AddComponent<MeshRenderer>().sharedMaterial = glowMat;

            // Gyroscopic dark-metal containment prongs around the crystal
            for (int i = 0; i < 4; i++)
            {
                float a = (i / 4f) * Mathf.PI * 2f;
                AddDecoPart(root.transform, PrimitiveType.Cube,
                    new Vector3(Mathf.Cos(a) * (scale * 0.42f), scale * 0.58f, Mathf.Sin(a) * (scale * 0.42f)),
                    new Vector3(0.22f, scale * 0.72f, 0.22f),
                    new Vector3(Mathf.Sin(a) * 14f, 0f, -Mathf.Cos(a) * 14f),
                    darkMat);
            }
            return root;
        }

        public static GameObject CreateOptionCrystalTarget(Color moveColor, Material darkMat)
        {
            var root = new GameObject("OptionCrystalTarget");
            Material glowMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(moveColor);

            var crystal = new GameObject("FacetedCrystal");
            crystal.transform.SetParent(root.transform, false);
            crystal.transform.localScale = new Vector3(1.15f, 1.35f, 1.15f);
            crystal.AddComponent<MeshFilter>().sharedMesh = GetFacetedCrystalMesh();
            crystal.AddComponent<MeshRenderer>().sharedMaterial = glowMat;

            // Metallic equatorial containment band
            AddDecoPart(root.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(1.25f, 0.14f, 1.25f), new Vector3(0f, 45f, 0f), darkMat);
            return root;
        }

        public static GameObject CreatePerkPedestalVisual(PerkKind perk, Color color, Material metalMat, Material darkMat, out GameObject holoObj)
        {
            var root = new GameObject("PedestalVisual_" + perk);
            Material glowMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(color);

            // Sleek octagonal metallic holo-projector plinth
            var plinth = new GameObject("Plinth");
            plinth.transform.SetParent(root.transform, false);
            plinth.transform.localScale = new Vector3(1.15f, 2.2f, 1.15f);
            plinth.AddComponent<MeshFilter>().sharedMesh = GetBeveledOctagonPadMesh();
            plinth.AddComponent<MeshRenderer>().sharedMaterial = darkMat;

            AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.75f, 0f), new Vector3(0.65f, 0.35f, 0.65f), Vector3.zero, metalMat);
            AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 1.12f, 0f), new Vector3(0.72f, 0.04f, 0.72f), Vector3.zero, glowMat);

            // Floating spinning 3D perk-specific hologram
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
                    AddDecoPart(holoObj.transform, PrimitiveType.Cube, new Vector3(0f, 0.18f, 0f), new Vector3(0.75f, 0.16f, 0.18f), new Vector3(0f, 0f, 28f), glowMat);
                    AddDecoPart(holoObj.transform, PrimitiveType.Cube, new Vector3(0f, -0.18f, 0f), new Vector3(0.75f, 0.16f, 0.18f), new Vector3(0f, 0f, 28f), glowMat);
                    break;
                case PerkKind.ShieldMatrix:
                    AddDecoPart(holoObj.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.78f, 0.92f, 0.14f), new Vector3(0f, 0f, 45f), glowMat);
                    break;
                case PerkKind.MedGel:
                    AddDecoPart(holoObj.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.28f, 0.88f, 0.22f), Vector3.zero, glowMat);
                    AddDecoPart(holoObj.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.88f, 0.28f, 0.22f), Vector3.zero, glowMat);
                    break;
                case PerkKind.AmmoSupply:
                    AddDecoPart(holoObj.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.76f, 0.52f, 0.46f), Vector3.zero, darkMat);
                    AddDecoPart(holoObj.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.82f, 0.16f, 0.52f), Vector3.zero, glowMat);
                    AddDecoPart(holoObj.transform, PrimitiveType.Cylinder, new Vector3(-0.22f, 0.36f, 0f), new Vector3(0.14f, 0.18f, 0.14f), Vector3.zero, glowMat);
                    AddDecoPart(holoObj.transform, PrimitiveType.Cylinder, new Vector3(0.22f, 0.36f, 0f), new Vector3(0.14f, 0.18f, 0.14f), Vector3.zero, glowMat);
                    break;
                case PerkKind.WeaponOverclock:
                    AddDecoPart(holoObj.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.95f, 0.24f, 0.24f), new Vector3(0f, 0f, 35f), glowMat);
                    AddDecoPart(holoObj.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.95f, 0.24f, 0.24f), new Vector3(0f, 0f, -35f), glowMat);
                    AddDecoPart(holoObj.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.34f, Vector3.zero, darkMat);
                    break;
                default: // ApexDamageRelic
                    var relic = new GameObject("RelicPrism");
                    relic.transform.SetParent(holoObj.transform, false);
                    relic.transform.localScale = Vector3.one * 0.72f;
                    relic.AddComponent<MeshFilter>().sharedMesh = GetFacetedCrystalMesh();
                    relic.AddComponent<MeshRenderer>().sharedMaterial = glowMat;
                    break;
            }
            return root;
        }

        // ==================== ARTICULATED HIGH-FIDELITY PBR ENEMIES & ORDNANCE ====================

        /// <summary>
        /// Sleek finned Air-to-Surface Drop Bomb warhead with glowing red armed nose cone
        /// (replaces boring yellow mine cubes — explodes on ground impact!).
        /// </summary>
        public static GameObject CreateDropBombVisual(Material darkMat, Color glowCol)
        {
            var root = new GameObject("DropBombWarhead");
            Material glowMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(glowCol);

            // Streamlined cylindrical warhead body + conical nose + 4 tail stabilizer fins
            AddDecoPart(root.transform, PrimitiveType.Capsule, Vector3.zero, new Vector3(0.46f, 0.72f, 0.46f), Vector3.zero, darkMat);
            AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, -0.62f, 0f), Vector3.one * 0.38f, Vector3.zero, glowMat);
            AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.56f, 0f), new Vector3(0.92f, 0.36f, 0.08f), Vector3.zero, darkMat);
            AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.56f, 0f), new Vector3(0.08f, 0.36f, 0.92f), Vector3.zero, darkMat);
            AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.10f, 0f), new Vector3(0.50f, 0.08f, 0.50f), Vector3.zero, glowMat);
            return root;
        }

        /// <summary>
        /// Tactical glowing Plasma Frag Grenade thrown by the player with [G]!
        /// </summary>
        public static GameObject CreatePlayerGrenadeVisual(Material darkMat, Color glowCol)
        {
            var root = new GameObject("PlasmaFragGrenade");
            Material glowMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(glowCol);
            AddDecoPart(root.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.32f, Vector3.zero, darkMat);
            AddDecoPart(root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.35f, 0.07f, 0.35f), Vector3.zero, glowMat);
            AddDecoPart(root.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.35f, 0.07f, 0.35f), new Vector3(90f, 0f, 0f), glowMat);
            return root;
        }

        /// <summary>
        /// Builds cohesive, realistic armored sci-fi combat units matching the 2K PBR world:
        /// - GroundScout: Fast 4-legged Recon Spider-Stalker
        /// - GroundRobot: Articulated bipedal Assault Strider
        /// - GroundJuggernaut: Hulking Armored Bruiser with glowing front Energy Riot Shield
        /// - AirStriker: Swept-wing stealth Interceptor Drone
        /// - MiniBossGunship: Twin-nacelle armored VTOL Heavy Gunship
        /// - SectorBoss: Aerial Multi-Deck Command Dreadnought
        /// - GroundBossColossus: Towering Quad-Legged Goliath Siege Behemoth Ground Boss!
        /// </summary>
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

            Material armorMat = new Material(darkMat) { color = Color.Lerp(new Color(0.20f, 0.23f, 0.28f), accentColor, 0.22f) };
            Material plateMat = new Material(metalMat) { color = Color.Lerp(new Color(0.45f, 0.50f, 0.56f), accentColor, 0.16f) };
            Material glowMat = IdhProceduralPbr.CreateCrystalEnergyMaterial(accentColor);

            var root = new GameObject("UnitMesh_" + kind);

            if (kind == EnemyKind.GroundScout)
            {
                // Low-slung fast 4-legged Recon Spider-Stalker!
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.95f, 0f), new Vector3(1.15f, 0.42f, 1.45f), new Vector3(6f, 0f, 0f), armorMat);
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 1.12f, 0.35f), new Vector3(0.75f, 0.26f, 0.80f), new Vector3(-12f, 0f, 0f), plateMat);
                // Dual glowing hunter eyes + rear sensor fin
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(-0.22f, 1.04f, 0.76f), Vector3.one * 0.18f, Vector3.zero, glowMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0.22f, 1.04f, 0.76f), Vector3.one * 0.18f, Vector3.zero, glowMat);
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 1.38f, -0.45f), new Vector3(0.10f, 0.55f, 0.48f), new Vector3(-24f, 0f, 0f), glowMat);

                var leftPair = new GameObject("SpiderLegsLeft");
                leftPair.transform.SetParent(root.transform, false);
                leftPair.transform.localPosition = new Vector3(-0.55f, 0.90f, 0f);
                foreach (float zOff in new[] { 0.48f, -0.48f })
                {
                    AddDecoPart(leftPair.transform, PrimitiveType.Cube, new Vector3(-0.42f, 0.08f, zOff), new Vector3(0.82f, 0.14f, 0.16f), new Vector3(0f, 0f, 24f), plateMat);
                    AddDecoPart(leftPair.transform, PrimitiveType.Cube, new Vector3(-0.82f, -0.42f, zOff), new Vector3(0.14f, 0.95f, 0.14f), new Vector3(0f, 0f, -14f), armorMat);
                }

                var rightPair = new GameObject("SpiderLegsRight");
                rightPair.transform.SetParent(root.transform, false);
                rightPair.transform.localPosition = new Vector3(0.55f, 0.90f, 0f);
                foreach (float zOff in new[] { 0.48f, -0.48f })
                {
                    AddDecoPart(rightPair.transform, PrimitiveType.Cube, new Vector3(0.42f, 0.08f, zOff), new Vector3(0.82f, 0.14f, 0.16f), new Vector3(0f, 0f, -24f), plateMat);
                    AddDecoPart(rightPair.transform, PrimitiveType.Cube, new Vector3(0.82f, -0.42f, zOff), new Vector3(0.14f, 0.95f, 0.14f), new Vector3(0f, 0f, 14f), armorMat);
                }

                animPartA = leftPair.transform;
                animPartB = rightPair.transform;
            }
            else if (kind == EnemyKind.GroundJuggernaut)
            {
                // Hulking Heavy Armored Riot-Shield Bruiser (~3.3m tall!)
                Material energyShieldMat = IdhProceduralPbr.CreateTranslucentEnergyMaterial(new Color(1.0f, 0.52f, 0.14f), 0.34f);

                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 2.05f, 0f), new Vector3(1.85f, 1.35f, 1.25f), Vector3.zero, armorMat);
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(-1.05f, 2.45f, 0f), new Vector3(0.65f, 0.72f, 1.05f), new Vector3(0f, 0f, 18f), plateMat);
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(1.05f, 2.45f, 0f), new Vector3(0.65f, 0.72f, 1.05f), new Vector3(0f, 0f, -18f), plateMat);
                // Recessed Armored Helmet + Glowing Orange Visor Weakpoint
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 2.86f, 0.15f), new Vector3(0.70f, 0.44f, 0.65f), Vector3.zero, plateMat);
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 2.86f, 0.49f), new Vector3(0.56f, 0.16f, 0.08f), Vector3.zero, glowMat);
                // Heavy Right-Shoulder Plasma Cannon
                AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(1.18f, 2.55f, 0.58f), new Vector3(0.38f, 0.95f, 0.38f), new Vector3(90f, 0f, 0f), armorMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(1.18f, 2.55f, 1.48f), Vector3.one * 0.30f, Vector3.zero, glowMat);
                // Left-Arm Mounted Glowing Riot Energy Shield!
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(-0.78f, 1.85f, 1.02f), new Vector3(1.55f, 2.25f, 0.14f), new Vector3(0f, -12f, 0f), energyShieldMat);
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(-0.78f, 1.85f, 0.95f), new Vector3(0.30f, 1.90f, 0.20f), new Vector3(0f, -12f, 0f), armorMat);

                var leftLeg = new GameObject("HeavyLegL");
                leftLeg.transform.SetParent(root.transform, false);
                leftLeg.transform.localPosition = new Vector3(-0.56f, 1.38f, 0f);
                AddDecoPart(leftLeg.transform, PrimitiveType.Cube, new Vector3(0f, -0.65f, 0f), new Vector3(0.52f, 1.35f, 0.56f), Vector3.zero, plateMat);
                AddDecoPart(leftLeg.transform, PrimitiveType.Cube, new Vector3(0f, -1.28f, 0.14f), new Vector3(0.62f, 0.24f, 0.85f), Vector3.zero, armorMat);

                var rightLeg = new GameObject("HeavyLegR");
                rightLeg.transform.SetParent(root.transform, false);
                rightLeg.transform.localPosition = new Vector3(0.56f, 1.38f, 0f);
                AddDecoPart(rightLeg.transform, PrimitiveType.Cube, new Vector3(0f, -0.65f, 0f), new Vector3(0.52f, 1.35f, 0.56f), Vector3.zero, plateMat);
                AddDecoPart(rightLeg.transform, PrimitiveType.Cube, new Vector3(0f, -1.28f, 0.14f), new Vector3(0.62f, 0.24f, 0.85f), Vector3.zero, armorMat);

                animPartA = leftLeg.transform;
                animPartB = rightLeg.transform;
            }
            else if (kind == EnemyKind.GroundBossColossus)
            {
                // TOWERING QUAD-LEGGED GROUND BOSS — GOLIATH SIEGE BEHEMOTH (~7.2m TALL!)
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 4.4f, 0f), new Vector3(4.2f, 2.4f, 4.8f), Vector3.zero, armorMat);
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 5.8f, -0.4f), new Vector3(3.1f, 1.35f, 3.6f), new Vector3(6f, 0f, 0f), plateMat);
                // Glowing Front Siege Eye + Armored Jaw Plates
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 4.65f, 2.48f), new Vector3(2.8f, 0.65f, 0.28f), Vector3.zero, glowMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 4.25f, 0f), Vector3.one * 2.1f, Vector3.zero, glowMat);
                // Massive Dorsal Artillery Mortar Cannon tilted upward!
                AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 7.1f, 0.35f), new Vector3(0.95f, 2.3f, 0.95f), new Vector3(52f, 0f, 0f), armorMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 8.2f, 1.85f), Vector3.one * 0.72f, Vector3.zero, glowMat);
                // Twin Heavy Side Plasma Gatling Pods
                AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(-2.65f, 4.4f, 1.35f), new Vector3(0.68f, 1.85f, 0.68f), new Vector3(90f, 0f, 0f), plateMat);
                AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(2.65f, 4.4f, 1.35f), new Vector3(0.68f, 1.85f, 0.68f), new Vector3(90f, 0f, 0f), plateMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(-2.65f, 4.4f, 3.15f), Vector3.one * 0.55f, Vector3.zero, glowMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(2.65f, 4.4f, 3.15f), Vector3.one * 0.55f, Vector3.zero, glowMat);

                // 4 Articulated Hydraulic Titan Legs (grouped into diagonal pairs for heavy stomping stride!)
                var legGroupA = new GameObject("ColossusLegsA");
                legGroupA.transform.SetParent(root.transform, false);
                legGroupA.transform.localPosition = new Vector3(0f, 3.4f, 0f);
                foreach (Vector2 corner in new[] { new Vector2(-2.2f, 1.8f), new Vector2(2.2f, -1.8f) })
                {
                    AddDecoPart(legGroupA.transform, PrimitiveType.Cube, new Vector3(corner.x, -1.4f, corner.y), new Vector3(0.95f, 3.4f, 0.95f), new Vector3(0f, 0f, corner.x > 0 ? -12f : 12f), plateMat);
                    AddDecoPart(legGroupA.transform, PrimitiveType.Cube, new Vector3(corner.x * 1.15f, -3.1f, corner.y), new Vector3(1.35f, 0.55f, 1.55f), Vector3.zero, armorMat);
                }

                var legGroupB = new GameObject("ColossusLegsB");
                legGroupB.transform.SetParent(root.transform, false);
                legGroupB.transform.localPosition = new Vector3(0f, 3.4f, 0f);
                foreach (Vector2 corner in new[] { new Vector2(2.2f, 1.8f), new Vector2(-2.2f, -1.8f) })
                {
                    AddDecoPart(legGroupB.transform, PrimitiveType.Cube, new Vector3(corner.x, -1.4f, corner.y), new Vector3(0.95f, 3.4f, 0.95f), new Vector3(0f, 0f, corner.x > 0 ? -12f : 12f), plateMat);
                    AddDecoPart(legGroupB.transform, PrimitiveType.Cube, new Vector3(corner.x * 1.15f, -3.1f, corner.y), new Vector3(1.35f, 0.55f, 1.55f), Vector3.zero, armorMat);
                }

                animPartA = legGroupA.transform;
                animPartB = legGroupB.transform;
            }
            else if (kind == EnemyKind.GroundRobot)
            {
                // Armored Bipedal Assault Strider (height ~2.7m, feet at y=0)
                // Torso & sloped chest plate
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 1.75f, 0f), new Vector3(1.15f, 0.95f, 0.85f), new Vector3(8f, 0f, 0f), armorMat);
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 1.92f, 0.32f), new Vector3(0.95f, 0.45f, 0.40f), new Vector3(-16f, 0f, 0f), plateMat);
                // Armored Head + Glowing Predator Visor
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 2.38f, 0.08f), new Vector3(0.58f, 0.36f, 0.56f), Vector3.zero, armorMat);
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 2.38f, 0.36f), new Vector3(0.46f, 0.12f, 0.08f), Vector3.zero, glowMat);
                // Twin Shoulder Plasma Cannon Pods
                AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(-0.78f, 2.02f, 0.22f), new Vector3(0.24f, 0.58f, 0.24f), new Vector3(90f, 0f, 0f), plateMat);
                AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(0.78f, 2.02f, 0.22f), new Vector3(0.24f, 0.58f, 0.24f), new Vector3(90f, 0f, 0f), plateMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(-0.78f, 2.02f, 0.78f), Vector3.one * 0.20f, Vector3.zero, glowMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0.78f, 2.02f, 0.78f), Vector3.one * 0.20f, Vector3.zero, glowMat);
                // Glowing Rear Reactor Core
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 1.80f, -0.45f), Vector3.one * 0.34f, Vector3.zero, glowMat);

                // Articulated Left & Right Legs (pivoted at hips for striding animation!)
                var leftLeg = new GameObject("LeftLeg");
                leftLeg.transform.SetParent(root.transform, false);
                leftLeg.transform.localPosition = new Vector3(-0.38f, 1.25f, 0f);
                AddDecoPart(leftLeg.transform, PrimitiveType.Cube, new Vector3(0f, -0.35f, 0.08f), new Vector3(0.26f, 0.72f, 0.30f), new Vector3(-12f, 0f, 0f), plateMat);
                AddDecoPart(leftLeg.transform, PrimitiveType.Cube, new Vector3(0f, -0.92f, -0.05f), new Vector3(0.22f, 0.68f, 0.26f), new Vector3(12f, 0f, 0f), armorMat);
                AddDecoPart(leftLeg.transform, PrimitiveType.Cube, new Vector3(0f, -1.20f, 0.12f), new Vector3(0.32f, 0.16f, 0.52f), Vector3.zero, armorMat);

                var rightLeg = new GameObject("RightLeg");
                rightLeg.transform.SetParent(root.transform, false);
                rightLeg.transform.localPosition = new Vector3(0.38f, 1.25f, 0f);
                AddDecoPart(rightLeg.transform, PrimitiveType.Cube, new Vector3(0f, -0.35f, 0.08f), new Vector3(0.26f, 0.72f, 0.30f), new Vector3(-12f, 0f, 0f), plateMat);
                AddDecoPart(rightLeg.transform, PrimitiveType.Cube, new Vector3(0f, -0.92f, -0.05f), new Vector3(0.22f, 0.68f, 0.26f), new Vector3(12f, 0f, 0f), armorMat);
                AddDecoPart(rightLeg.transform, PrimitiveType.Cube, new Vector3(0f, -1.20f, 0.12f), new Vector3(0.32f, 0.16f, 0.52f), Vector3.zero, armorMat);

                animPartA = leftLeg.transform;
                animPartB = rightLeg.transform;
            }
            else if (kind == EnemyKind.AirStriker)
            {
                // Sleek Swept-Wing Stealth Interceptor Drone
                AddDecoPart(root.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.82f, 0.44f, 1.95f), Vector3.zero, armorMat);
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.12f, 0.85f), new Vector3(0.54f, 0.28f, 0.72f), new Vector3(14f, 0f, 0f), plateMat);
                // Swept Wings
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(-1.15f, -0.04f, -0.15f), new Vector3(1.75f, 0.12f, 0.75f), new Vector3(0f, 22f, -8f), plateMat);
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(1.15f, -0.04f, -0.15f), new Vector3(1.75f, 0.12f, 0.75f), new Vector3(0f, -22f, 8f), plateMat);
                // Glowing Front Optical Eye + Twin Rear Ion Thrusters
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, 0.04f, 1.05f), new Vector3(0.36f, 0.20f, 0.24f), Vector3.zero, glowMat);
                AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(-0.32f, 0f, -1.05f), new Vector3(0.26f, 0.22f, 0.26f), new Vector3(90f, 0f, 0f), glowMat);
                AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(0.32f, 0f, -1.05f), new Vector3(0.26f, 0.22f, 0.26f), new Vector3(90f, 0f, 0f), glowMat);
            }
            else if (kind == EnemyKind.MiniBossGunship)
            {
                // Heavy Twin-Nacelle Armored VTOL Gunship
                AddDecoPart(root.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(1.85f, 1.05f, 3.2f), Vector3.zero, armorMat);
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.35f, 0.95f), new Vector3(1.35f, 0.58f, 1.45f), new Vector3(12f, 0f, 0f), plateMat);
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.32f, 1.68f), new Vector3(1.12f, 0.28f, 0.18f), Vector3.zero, glowMat);
                // Wing Pylons & Twin Engine Nacelles
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.10f, -0.25f), new Vector3(4.6f, 0.24f, 1.15f), Vector3.zero, plateMat);
                AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(-2.15f, 0.10f, -0.15f), new Vector3(0.85f, 1.45f, 0.85f), new Vector3(90f, 0f, 0f), armorMat);
                AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(2.15f, 0.10f, -0.15f), new Vector3(0.85f, 1.45f, 0.85f), new Vector3(90f, 0f, 0f), armorMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(-2.15f, 0.10f, -1.55f), Vector3.one * 0.65f, Vector3.zero, glowMat);
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(2.15f, 0.10f, -1.55f), Vector3.one * 0.65f, Vector3.zero, glowMat);

                var rotor = new GameObject("TopRadarArray");
                rotor.transform.SetParent(root.transform, false);
                rotor.transform.localPosition = new Vector3(0f, 0.85f, -0.45f);
                AddDecoPart(rotor.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(1.6f, 0.12f, 0.28f), Vector3.zero, glowMat);
                animPartA = rotor.transform;
            }
            else // SectorBoss
            {
                // Massive Multi-Deck Hovering Command Dreadnought!
                AddDecoPart(root.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(3.4f, 1.85f, 5.6f), Vector3.zero, armorMat);
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.85f, 0.6f), new Vector3(2.4f, 1.15f, 3.2f), new Vector3(8f, 0f, 0f), plateMat);
                // Swept Heavy Fortress Wings (4 wing pods)
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(-3.6f, 0.1f, -0.2f), new Vector3(4.6f, 0.55f, 2.5f), new Vector3(0f, 18f, -10f), armorMat);
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(3.6f, 0.1f, -0.2f), new Vector3(4.6f, 0.55f, 2.5f), new Vector3(0f, -18f, 10f), armorMat);
                // Glowing Front Siege Visor + Twin Forward Rail Cannons
                AddDecoPart(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.85f, 2.25f), new Vector3(1.85f, 0.42f, 0.25f), Vector3.zero, glowMat);
                AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(-1.65f, -0.25f, 2.4f), new Vector3(0.45f, 1.85f, 0.45f), new Vector3(90f, 0f, 0f), plateMat);
                AddDecoPart(root.transform, PrimitiveType.Cylinder, new Vector3(1.65f, -0.25f, 2.4f), new Vector3(0.45f, 1.85f, 0.45f), new Vector3(90f, 0f, 0f), plateMat);
                // Exposed Glowing Core + Rotating Armored Gyro Shield Ring!
                AddDecoPart(root.transform, PrimitiveType.Sphere, new Vector3(0f, -0.75f, 0.4f), Vector3.one * 1.45f, Vector3.zero, glowMat);

                var gyro = new GameObject("BossReactorGyro");
                gyro.transform.SetParent(root.transform, false);
                gyro.transform.localPosition = new Vector3(0f, 0f, 0f);
                for (int i = 0; i < 4; i++)
                {
                    float a = (i / 4f) * Mathf.PI * 2f;
                    AddDecoPart(gyro.transform, PrimitiveType.Cube,
                        new Vector3(Mathf.Cos(a) * 4.2f, 0.2f, Mathf.Sin(a) * 4.2f),
                        new Vector3(0.55f, 1.15f, 1.85f),
                        new Vector3(0f, -a * Mathf.Rad2Deg, 0f),
                        glowMat);
                }
                animPartA = gyro.transform;
            }

            return root;
        }

        // ==================== HELPERS ====================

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
