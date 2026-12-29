using UnityEngine;

namespace IdhHarness
{
    /// <summary>
    /// High-Fidelity PBR & Multi-Biome Canyon Terrain Engine for Frontier Breach v9:
    /// - Expanded 350m x 350m (`WorldHalfSize = 175m`, `136x136` mesh) multi-zone frontier!
    /// - Natural dividing canyon ridge ring (`r = 46..64m`) separating the Central Basin
    ///   from 4 sprawling outer valleys, carved with 4 wide walkable Archway Passes (N/E/W/S)
    ///   for genuine exploration, sightline cover, and tower-defense choke points!
    /// - Real 4K Poly Haven HDRI Skybox + 3D Ringed Gas Giant & Moon
    /// - Real 2K Photographed Poly Haven Albedo + Tangent-Space Normal Maps
    /// </summary>
    public static class IdhProceduralPbr
    {
        public const float WorldHalfSize = 175f;
        public const int GridResolution = 180;

        // 4 Sprawling Outer Canyon Zone Plazas (beyond the dividing canyon ridge ring!)
        public static readonly Vector3[] WingPositions = new Vector3[]
        {
            new Vector3(0f, 5.5f, 106f),    // North: Ironclad Armory Gorge (+5.5m ridge)
            new Vector3(106f, -3.8f, 0f),   // East:  Bioluminescent Crystal Cavern (-3.8m basin)
            new Vector3(-106f, 4.8f, 0f),   // West:  Aeon Citadel Plateau (+4.8m mesa)
            new Vector3(0f, -4.0f, -106f),  // South: Sunken Sanctum Crater (-4.0m crater)
        };

        // 4 Natural Rock Archway Choke Passes carving through the inner canyon ridge ring!
        public static readonly Vector3[] ArchwayPassPositions = new Vector3[]
        {
            new Vector3(0f, 1.5f, 54f),     // North Pass
            new Vector3(54f, -0.8f, 0f),    // East Pass
            new Vector3(-54f, 1.2f, 0f),    // West Pass
            new Vector3(0f, -1.0f, -54f),   // South Pass
        };

        public static float SampleTerrainHeight(float x, float z, Vector3[] sectorPositions)
        {
            float distFromCenter = Mathf.Sqrt(x * x + z * z);

            // Balanced alien canyon terrain: readable open combat sightlines + tactile micro-strata!
            float n1 = Mathf.PerlinNoise(x * 0.020f + 11.3f, z * 0.020f + 7.1f);
            float ridge = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.046f + 27.4f, z * 0.046f + 13.8f) * 2f - 1f);
            float micro = (Mathf.PerlinNoise(x * 0.14f + 91.2f, z * 0.14f + 5.8f) - 0.50f) * 0.65f;
            float h = (n1 - 0.48f) * 4.8f + (ridge * ridge - 0.35f) * 1.9f + micro;

            // Sculpted, natural-proportion dividing canyon ridge (r ~ 38..68m, ~13.5m high):
            // Blocks sightlines & jump-pack hops WITHOUT stretching infinitely or hiding the space skybox!
            if (distFromCenter > 37f && distFromCenter < 69f)
            {
                float ringT = 1f - Mathf.Abs((distFromCenter - 53f) / 16f);
                ringT = Mathf.Clamp01(ringT);
                float ringSmooth = ringT * ringT * (3f - 2f * ringT);

                float angle = Mathf.Atan2(z, x);
                float distToCardinal = Mathf.Abs(Mathf.Sin(angle * 2f));
                float passMask = Mathf.SmoothStep(0.14f, 0.38f, distToCardinal);

                float crag = 0.80f + 0.32f * Mathf.PerlinNoise(x * 0.06f + 5f, z * 0.06f + 14f);
                h += ringSmooth * passMask * 13.5f * crag;
            }

            // Sculpted radial canyon walls separating the 4 outer biome valleys (12.5m high — clean horizon!)
            if (distFromCenter > 70f && distFromCenter < 138f)
            {
                float angle = Mathf.Atan2(z, x);
                float diagMask = Mathf.SmoothStep(0.74f, 0.96f, Mathf.Abs(Mathf.Sin(angle * 2f)));
                float radialMask = Mathf.SmoothStep(70f, 84f, distFromCenter);
                float crag = 0.80f + 0.32f * Mathf.PerlinNoise(x * 0.055f + 19f, z * 0.055f + 31f);
                h += diagMask * radialMask * 12.5f * crag;
            }

            // Natural outer canyon rim mesa (18m high — frames the vista while showcasing the giant ringed planet!)
            if (distFromCenter > 132f)
            {
                float rimT = Mathf.Clamp01((distFromCenter - 132f) / 40f);
                float ridgeNoise = 0.78f + 0.38f * Mathf.PerlinNoise(x * 0.04f + 3f, z * 0.04f + 8f);
                h += rimT * rimT * 18.5f * ridgeNoise;
            }

            // Smoothly flatten Central Hub Basin (y = 0)
            float hubBlend = Mathf.Clamp01((distFromCenter - 16.5f) / 11f);
            h *= hubBlend;

            // Smooth walkable canyon floors through the 4 Archway Choke Passes
            for (int a = 0; a < ArchwayPassPositions.Length; a++)
            {
                h = BlendPlateau(x, z, ArchwayPassPositions[a].x, ArchwayPassPositions[a].z, 9.5f, 17.5f, ArchwayPassPositions[a].y, h);
            }

            // Flat plateaus for all 10 Outer Sector Outposts
            if (sectorPositions != null)
            {
                for (int i = 0; i < sectorPositions.Length; i++)
                {
                    h = BlendPlateau(x, z, sectorPositions[i].x, sectorPositions[i].z, 11.0f, 20.0f, sectorPositions[i].y, h);
                }
            }

            // Wide flat floors + CLEAN FRONT APPROACHES for all 4 Outer Rooms (ZERO terrain lips blocking doorways!)
            for (int w = 0; w < WingPositions.Length; w++)
            {
                Vector3 wp = WingPositions[w];
                h = BlendPlateau(x, z, wp.x, wp.z, 18.0f, 30.0f, wp.y, h);
                // Flatten doorway entry apron 16m in front of each building toward the arena center!
                Vector3 inward = (-new Vector3(wp.x, 0f, wp.z)).normalized;
                Vector3 apron = wp + inward * 16.5f;
                h = BlendPlateau(x, z, apron.x, apron.z, 10.5f, 21.0f, wp.y, h);
            }

            return h;
        }

        private static float BlendPlateau(float x, float z, float cx, float cz, float innerR, float outerR, float targetY, float currentH)
        {
            float dx = x - cx;
            float dz = z - cz;
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            if (d < outerR)
            {
                float t = Mathf.Clamp01((d - innerR) / (outerR - innerR));
                float smooth = t * t * (3f - 2f * t);
                return Mathf.Lerp(targetY, currentH, smooth);
            }
            return currentH;
        }

        public static GameObject CreateSculptedCanyonTerrain(Vector3[] sectorPositions)
        {
            int n = GridResolution;
            int vertCount = (n + 1) * (n + 1);
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            int[] tris = new int[n * n * 6];

            float size = WorldHalfSize * 2f;
            float step = size / n;

            for (int iz = 0; iz <= n; iz++)
            {
                for (int ix = 0; ix <= n; ix++)
                {
                    int idx = iz * (n + 1) + ix;
                    float x = -WorldHalfSize + ix * step;
                    float z = -WorldHalfSize + iz * step;
                    float y = SampleTerrainHeight(x, z, sectorPositions);
                    verts[idx] = new Vector3(x, y, z);
                    uvs[idx] = new Vector2(ix / (float)n * 34f, iz / (float)n * 34f);
                }
            }

            int tIdx = 0;
            for (int iz = 0; iz < n; iz++)
            {
                for (int ix = 0; ix < n; ix++)
                {
                    int a = iz * (n + 1) + ix;
                    int b = a + 1;
                    int c = a + (n + 1);
                    int d = c + 1;

                    tris[tIdx++] = a; tris[tIdx++] = c; tris[tIdx++] = b;
                    tris[tIdx++] = b; tris[tIdx++] = c; tris[tIdx++] = d;
                }
            }

            Mesh mesh = new Mesh();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            var go = new GameObject("SculptedAlienCanyonTerrain");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = CreateCanyonPbrMaterial();
            mr.receiveShadows = true;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        public static void ApplyHighFidelitySkybox(Camera cam)
        {
            // 1. Deep-Space Alien Nebula & Starfield Panoramic Skybox
            Shader panoShader = Shader.Find("Skybox/Panoramic");
            if (panoShader != null)
            {
                Texture2D spaceTex = CreateDeepSpaceNebulaPanorama(1024, 512);
                Material skyMat = new Material(panoShader);
                skyMat.SetTexture("_MainTex", spaceTex);
                skyMat.SetFloat("_Exposure", 1.55f);
                skyMat.SetFloat("_Rotation", 18f);
                skyMat.SetColor("_Tint", new Color(0.84f, 0.88f, 0.98f, 1f));
                RenderSettings.skybox = skyMat;
                if (cam != null) cam.clearFlags = CameraClearFlags.Skybox;
                DynamicGI.UpdateEnvironment();
            }

            // 2. COLOSSAL Horizon-Looming Parallax Planet Backdrop — properly proportioned & FAR outside the arena!
            // Sphere radius = 0.5f, so Ring innerR/outerR MUST be 0.66f..1.08f (NOT 2.35f which sliced through the map!)
            Mesh hiResSphere = CreateHighResSphereMesh(72, 54);
            Mesh hiResRing = CreatePlanetaryRingDiscMesh(120, 0.66f, 1.08f);

            var planetRoot = new GameObject("SkyMegaPlanetVista");
            planetRoot.transform.position = new Vector3(260f, 205f, 840f);
            planetRoot.transform.rotation = Quaternion.Euler(22f, -26f, -22f);

            var planet = new GameObject("MegaGasGiantFacade");
            planet.transform.SetParent(planetRoot.transform, false);
            planet.transform.localScale = Vector3.one * 380f;
            planet.AddComponent<MeshFilter>().sharedMesh = hiResSphere;
            var pmr = planet.AddComponent<MeshRenderer>();
            pmr.sharedMaterial = CreateMegaPlanetVistaMaterial();
            pmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pmr.receiveShadows = false;

            var ring = new GameObject("MegaPlanetRingSystem");
            ring.transform.SetParent(planetRoot.transform, false);
            ring.transform.localScale = Vector3.one * 380f;
            ring.AddComponent<MeshFilter>().sharedMesh = hiResRing;
            var rmr = ring.AddComponent<MeshRenderer>();
            rmr.sharedMaterial = CreatePlanetaryRingMaterial();
            rmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var moon = new GameObject("DistantCrescentMoon");
            moon.transform.position = new Vector3(-420f, 260f, 680f);
            moon.transform.localScale = Vector3.one * 92f;
            moon.AddComponent<MeshFilter>().sharedMesh = hiResSphere;
            var mmr = moon.AddComponent<MeshRenderer>();
            mmr.sharedMaterial = CreateCrescentMoonMaterial();
            mmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mmr.receiveShadows = false;
        }

        /// <summary>
        /// Layered floor-level drifting ground fog sheets hugging the canyon floor (y = 0.55m & 1.45m)
        /// for genuine moody ground-level atmospheric mist!
        /// </summary>
        public static GameObject CreateGroundFogBlanket(out Material fogSheetMat)
        {
            const int sz = 256;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            Color[] px = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                float v = y / (float)sz;
                for (int x = 0; x < sz; x++)
                {
                    float u = x / (float)sz;
                    // Seamless tileable wispy fog using 2D periodic angles
                    float a = u * Mathf.PI * 2f;
                    float b = v * Mathf.PI * 2f;
                    float n1 = Mathf.PerlinNoise(Mathf.Cos(a) * 1.6f + 3f, Mathf.Sin(b) * 1.6f + 3f);
                    float n2 = Mathf.PerlinNoise(Mathf.Sin(a) * 3.4f + 9f, Mathf.Cos(b) * 3.4f + 9f);
                    float wisp = Mathf.SmoothStep(0.30f, 0.84f, n1 * 0.65f + n2 * 0.35f);
                    px[y * sz + x] = new Color(0.54f, 0.60f, 0.74f, wisp * 0.22f);
                }
            }
            tex.SetPixels(px);
            tex.Apply();

            Shader sh = Shader.Find("Particles/Standard Unlit")
                ?? Shader.Find("Legacy Shaders/Particles/Alpha Blended")
                ?? Shader.Find("Unlit/Transparent");
            fogSheetMat = new Material(sh);
            fogSheetMat.SetTexture("_MainTex", tex);
            fogSheetMat.SetTextureScale("_MainTex", new Vector2(10f, 10f));
            if (fogSheetMat.HasProperty("_Mode"))
            {
                fogSheetMat.SetFloat("_Mode", 2f);
                fogSheetMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                fogSheetMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                fogSheetMat.SetInt("_ZWrite", 0);
                fogSheetMat.renderQueue = 3000;
            }

            var root = new GameObject("GroundLevelFogBlanket");
            foreach (float layerY in new[] { 0.55f, 1.40f })
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(quad.GetComponent<Collider>());
                quad.name = "GroundFogLayer_" + layerY.ToString("0.0");
                quad.transform.SetParent(root.transform, false);
                quad.transform.position = new Vector3(0f, layerY, 0f);
                quad.transform.rotation = Quaternion.Euler(90f, layerY > 1f ? 32f : 0f, 0f);
                quad.transform.localScale = new Vector3(310f, 310f, 1f);
                var mr = quad.GetComponent<MeshRenderer>();
                mr.sharedMaterial = fogSheetMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            return root;
        }

        private static Texture2D CreateDeepSpaceNebulaPanorama(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1); // 0 = nadir, 0.5 = horizon, 1 = zenith
                float elev = (v - 0.5f) * 2f; // -1..+1
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float ang = u * Mathf.PI * 2f;
                    // Seamless horizontal Perlin sampling via circular (cos, sin) coordinates!
                    float cx = Mathf.Cos(ang) * 1.8f + 4.2f;
                    float cz = Mathf.Sin(ang) * 1.8f + 4.2f;

                    // Luminous cosmic twilight space sky (rich indigo zenith + glowing alien horizon)
                    float horizonBand = Mathf.Exp(-Mathf.Abs(elev - 0.03f) * 5.2f);
                    Color sky = Color.Lerp(new Color(0.04f, 0.055f, 0.12f), new Color(0.11f, 0.15f, 0.28f), Mathf.Clamp01(1f - Mathf.Abs(elev)));
                    sky += new Color(0.38f, 0.26f, 0.34f) * horizonBand * 0.85f;

                    // Sweeping galactic Milky Way nebula ribbon tilted across the sky
                    float ribbonCenter = 0.24f + Mathf.Sin(ang + 0.7f) * 0.28f;
                    float ribbonDist = Mathf.Abs(elev - ribbonCenter);
                    float ribbonMask = Mathf.Exp(-ribbonDist * ribbonDist * 14f) * Mathf.SmoothStep(-0.02f, 0.15f, elev);
                    if (ribbonMask > 0.01f)
                    {
                        float neb1 = Mathf.PerlinNoise(cx * 1.6f + elev * 2.2f, cz * 1.6f - elev * 1.4f);
                        float neb2 = Mathf.PerlinNoise(cx * 4.2f + 11f, cz * 4.2f + elev * 5.0f);
                        float cloud = Mathf.Clamp01((neb1 * 0.65f + neb2 * 0.35f - 0.28f) * 1.8f);
                        Color nebCol = Color.Lerp(new Color(0.10f, 0.32f, 0.56f), new Color(0.46f, 0.18f, 0.52f), neb2);
                        nebCol = Color.Lerp(nebCol, new Color(0.75f, 0.42f, 0.24f), Mathf.Clamp01((neb1 - 0.62f) * 3f));
                        sky += nebCol * cloud * ribbonMask * 0.65f;
                    }

                    // Dark below-horizon ground reflection bounce
                    if (elev < 0f)
                        sky = Color.Lerp(sky, new Color(0.04f, 0.035f, 0.05f), Mathf.Clamp01(-elev * 3.5f));

                    pixels[y * w + x] = new Color(sky.r, sky.g, sky.b, 1f);
                }
            }

            // Crisp multi-magnitude starfield (pure pinpoint stars + subtle blue/gold giants!)
            var rng = new System.Random(1337);
            for (int i = 0; i < 1600; i++)
            {
                int sx = rng.Next(0, w);
                int sy = rng.Next(h / 2, h - 2);
                float bright = Mathf.Pow((float)rng.NextDouble(), 3.2f) * 1.4f + 0.18f;
                Color starCol = (i % 7 == 0) ? new Color(0.70f, 0.86f, 1.0f)
                    : ((i % 11 == 0) ? new Color(1.0f, 0.84f, 0.65f) : Color.white);
                int idx = sy * w + sx;
                pixels[idx] = pixels[idx] + starCol * bright;
                // Brighter stars get a tiny soft 1px cross halo
                if (bright > 0.95f && sx > 1 && sx < w - 2 && sy > 1 && sy < h - 2)
                {
                    Color halo = starCol * (bright * 0.35f);
                    pixels[idx - 1] += halo; pixels[idx + 1] += halo;
                    pixels[idx - w] += halo; pixels[idx + w] += halo;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        public static Material CreateCanyonPbrMaterial()
        {
            Texture2D albedo = Resources.Load<Texture2D>("PBR/canyon_albedo");
            Texture2D normal = Resources.Load<Texture2D>("PBR/canyon_normal");
            Texture2D detailNormal = Resources.Load<Texture2D>("PBR/cave_normal");

            Material mat = new Material(Shader.Find("Standard"));
            if (albedo != null)
            {
                albedo.wrapMode = TextureWrapMode.Repeat;
                mat.SetTexture("_MainTex", albedo);
                // Well-lit readable terracotta-slate canyon ground in Linear space
                mat.color = new Color(0.76f, 0.66f, 0.58f);
            }
            else mat.color = new Color(0.62f, 0.48f, 0.38f);

            if (normal != null)
            {
                normal.wrapMode = TextureWrapMode.Repeat;
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", 2.45f);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (detailNormal != null)
            {
                detailNormal.wrapMode = TextureWrapMode.Repeat;
                mat.SetTexture("_DetailNormalMap", detailNormal);
                mat.SetTextureScale("_DetailAlbedoMap", new Vector2(5.5f, 5.5f));
                mat.SetFloat("_DetailNormalMapScale", 1.25f);
                mat.EnableKeyword("_DETAIL_MULX2");
            }
            mat.SetFloat("_Metallic", 0.02f);
            mat.SetFloat("_Glossiness", 0.12f);
            return mat;
        }

        public static Material CreateCaveCliffPbrMaterial(Color tint)
        {
            Texture2D albedo = Resources.Load<Texture2D>("PBR/cave_albedo");
            Texture2D normal = Resources.Load<Texture2D>("PBR/cave_normal");

            Material mat = new Material(Shader.Find("Standard"));
            mat.color = tint * 0.68f;
            if (albedo != null)
            {
                albedo.wrapMode = TextureWrapMode.Repeat;
                mat.SetTexture("_MainTex", albedo);
                mat.SetTextureScale("_MainTex", new Vector2(2f, 2f));
            }
            if (normal != null)
            {
                normal.wrapMode = TextureWrapMode.Repeat;
                mat.SetTexture("_BumpMap", normal);
                mat.SetTextureScale("_BumpMap", new Vector2(2f, 2f));
                mat.SetFloat("_BumpScale", 1.85f);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Metallic", 0.04f);
            mat.SetFloat("_Glossiness", 0.16f);
            return mat;
        }

        public static Material CreateSciFiMetalPbrMaterial(Color tint, float metallic = 0.72f, float smoothness = 0.64f)
        {
            Texture2D albedo = Resources.Load<Texture2D>("PBR/metal_albedo");
            Texture2D normal = Resources.Load<Texture2D>("PBR/metal_normal");

            Material mat = new Material(Shader.Find("Standard"));
            mat.color = tint * 0.76f;
            if (albedo != null)
            {
                albedo.wrapMode = TextureWrapMode.Repeat;
                mat.SetTexture("_MainTex", albedo);
                mat.SetTextureScale("_MainTex", new Vector2(2f, 2f));
            }
            if (normal != null)
            {
                normal.wrapMode = TextureWrapMode.Repeat;
                mat.SetTexture("_BumpMap", normal);
                mat.SetTextureScale("_BumpMap", new Vector2(2f, 2f));
                mat.SetFloat("_BumpScale", 1.35f);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Glossiness", smoothness);
            return mat;
        }

        public static Material CreateCrystalEnergyMaterial(Color tint)
        {
            Texture2D normal = Resources.Load<Texture2D>("PBR/cave_normal");
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = Color.Lerp(tint, Color.white, 0.15f);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", 1.2f);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Metallic", 0.30f);
            mat.SetFloat("_Glossiness", 0.90f);
            mat.EnableKeyword("_EMISSION");
            // HDR emission intensity (> 1.2 triggers clean selective Bloom in ACES!)
            mat.SetColor("_EmissionColor", tint * 1.95f);
            return mat;
        }

        public static Material CreateTranslucentEnergyMaterial(Color tint, float alpha = 0.15f)
        {
            Material mat = new Material(Shader.Find("Standard"));
            mat.SetFloat("_Mode", 3f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
            mat.color = new Color(tint.r, tint.g, tint.b, alpha);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", tint * 0.55f);
            return mat;
        }

        public static void EnhanceKenneyMaterials(GameObject go, Texture2D sharedMetalNormal, Color? emissionTint)
        {
            Texture2D bump = Resources.Load<Texture2D>("PBR/metal_normal") ?? sharedMetalNormal;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                foreach (var mat in r.materials)
                {
                    if (mat == null) continue;
                    if (mat.HasProperty("_BumpMap") && mat.GetTexture("_BumpMap") == null && bump != null)
                    {
                        mat.SetTexture("_BumpMap", bump);
                        mat.SetFloat("_BumpScale", 0.55f);
                        mat.EnableKeyword("_NORMALMAP");
                    }
                    if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.35f);
                    if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.60f);
                    if (emissionTint.HasValue && mat.HasProperty("_EmissionColor"))
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", emissionTint.Value * 0.45f);
                    }
                }
            }
        }

        public static Texture2D CreateSharedMicroNormalMap()
        {
            return Resources.Load<Texture2D>("PBR/metal_normal");
        }

        private static Material CreateMegaPlanetVistaMaterial()
        {
            // High-Detail 1024x512 swirling atmospheric storm planet with baked crescent day/night terminator
            // + glowing cyan atmospheric limb scattering so it looks truly epic looming over the horizon!
            const int w = 1024, h = 512;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            Color[] pixels = new Color[w * h];
            Vector3 sunDir = new Vector3(-0.62f, 0.42f, -0.66f).normalized;

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                float phi = v * Mathf.PI;
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 n = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));

                    float turb = (Mathf.PerlinNoise(u * 10f + 2f, v * 20f + 5f) - 0.5f) * 0.18f
                               + (Mathf.PerlinNoise(u * 28f + 13f, v * 52f + 19f) - 0.5f) * 0.06f;
                    float bandA = 0.5f + 0.5f * Mathf.Sin((v + turb) * 38f);
                    float bandB = 0.5f + 0.5f * Mathf.Cos((v * 1.9f - turb * 1.4f) * 68f);
                    float storm = Mathf.PerlinNoise(u * 16f + 7f, v * 16f + 3f);

                    Color col = Color.Lerp(new Color(0.14f, 0.17f, 0.28f), new Color(0.68f, 0.46f, 0.34f), bandA);
                    col = Color.Lerp(col, new Color(0.46f, 0.54f, 0.72f), bandB * 0.35f);
                    col = Color.Lerp(col, new Color(0.88f, 0.74f, 0.58f), Mathf.SmoothStep(0.65f, 0.88f, storm) * 0.45f);

                    // Dramatic solar crescent terminator + atmospheric blue rim scatter
                    float ndotl = Vector3.Dot(n, sunDir);
                    float dayLit = Mathf.SmoothStep(-0.18f, 0.42f, ndotl);
                    float terminatorGlow = Mathf.Exp(-Mathf.Abs(ndotl) * 10f) * 0.22f;
                    Color lit = col * (0.04f + 0.96f * dayLit) + new Color(0.28f, 0.56f, 0.92f) * terminatorGlow;
                    pixels[y * w + x] = new Color(lit.r, lit.g, lit.b, 1f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();

            // Unlit shader ignores heavy ground fog so the distant megastructure planet stays crisp & majestic!
            Shader unlit = Shader.Find("Unlit/Texture") ?? Shader.Find("Standard");
            Material mat = new Material(unlit);
            mat.SetTexture("_MainTex", tex);
            return mat;
        }

        private static Material CreateCrescentMoonMaterial()
        {
            const int w = 512, h = 256;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            Color[] pixels = new Color[w * h];
            Vector3 sunDir = new Vector3(-0.62f, 0.42f, -0.66f).normalized;
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                float phi = v * Mathf.PI;
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 n = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                    float maria = Mathf.PerlinNoise(u * 7f + 3f, v * 7f + 1f);
                    float craters = Mathf.PerlinNoise(u * 26f + 9f, v * 26f + 4f);
                    Color baseCol = Color.Lerp(new Color(0.22f, 0.26f, 0.34f), new Color(0.70f, 0.75f, 0.84f), maria * 0.65f + craters * 0.35f);
                    float lit = 0.05f + 0.95f * Mathf.SmoothStep(-0.12f, 0.38f, Vector3.Dot(n, sunDir));
                    pixels[y * w + x] = new Color(baseCol.r * lit, baseCol.g * lit, baseCol.b * lit, 1f);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            Shader unlit = Shader.Find("Unlit/Texture") ?? Shader.Find("Standard");
            Material mat = new Material(unlit);
            mat.SetTexture("_MainTex", tex);
            return mat;
        }

        private static Material CreatePlanetaryRingMaterial()
        {
            const int sz = 256;
            Texture2D tex = new Texture2D(sz, 4, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int x = 0; x < sz; x++)
            {
                float r = x / (float)(sz - 1);
                float edgeFade = Mathf.Sin(r * Mathf.PI);
                float cassini = (r > 0.56f && r < 0.64f) ? 0.04f : 1.0f;
                float ringlets = 0.50f + 0.50f * Mathf.Sin(r * 85f) * Mathf.Cos(r * 21f);
                float alpha = Mathf.Clamp01(edgeFade * cassini * ringlets * 0.44f);
                Color c = Color.Lerp(new Color(0.36f, 0.44f, 0.60f, alpha), new Color(0.76f, 0.64f, 0.54f, alpha), ringlets);
                for (int y = 0; y < 4; y++) tex.SetPixel(x, y, c);
            }
            tex.Apply();
            Shader unlitAlpha = Shader.Find("Unlit/Transparent") ?? Shader.Find("Standard");
            Material mat = new Material(unlitAlpha);
            mat.SetTexture("_MainTex", tex);
            return mat;
        }

        private static Mesh CreateHighResSphereMesh(int lonSegs, int latSegs)
        {
            int vertCount = (lonSegs + 1) * (latSegs + 1);
            Vector3[] verts = new Vector3[vertCount];
            Vector3[] norms = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            int[] tris = new int[lonSegs * latSegs * 6];

            int vIdx = 0;
            for (int y = 0; y <= latSegs; y++)
            {
                float v = y / (float)latSegs;
                float phi = v * Mathf.PI;
                for (int x = 0; x <= lonSegs; x++)
                {
                    float u = x / (float)lonSegs;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 n = new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(theta),
                        Mathf.Cos(phi),
                        Mathf.Sin(phi) * Mathf.Sin(theta)
                    );
                    verts[vIdx] = n * 0.5f;
                    norms[vIdx] = n;
                    uvs[vIdx] = new Vector2(u, v);
                    vIdx++;
                }
            }
            int tIdx = 0;
            int stride = lonSegs + 1;
            for (int y = 0; y < latSegs; y++)
            {
                for (int x = 0; x < lonSegs; x++)
                {
                    int i0 = y * stride + x;
                    int i1 = i0 + 1;
                    int i2 = (y + 1) * stride + x;
                    int i3 = i2 + 1;
                    tris[tIdx++] = i0; tris[tIdx++] = i1; tris[tIdx++] = i2;
                    tris[tIdx++] = i1; tris[tIdx++] = i3; tris[tIdx++] = i2;
                }
            }
            var mesh = new Mesh { name = "HighResPlanetSphere" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreatePlanetaryRingDiscMesh(int segs, float innerR, float outerR)
        {
            // Double-sided flat ring disc with U = radial coordinate (0..1)
            int halfVerts = (segs + 1) * 2;
            Vector3[] verts = new Vector3[halfVerts * 2];
            Vector3[] norms = new Vector3[halfVerts * 2];
            Vector2[] uvs = new Vector2[halfVerts * 2];
            int[] tris = new int[segs * 12];

            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                Vector3 pIn = new Vector3(c * innerR, 0f, s * innerR);
                Vector3 pOut = new Vector3(c * outerR, 0f, s * outerR);

                int top = i * 2;
                verts[top] = pIn; verts[top + 1] = pOut;
                norms[top] = Vector3.up; norms[top + 1] = Vector3.up;
                uvs[top] = new Vector2(0f, 0.5f); uvs[top + 1] = new Vector2(1f, 0.5f);

                int bot = halfVerts + i * 2;
                verts[bot] = pIn; verts[bot + 1] = pOut;
                norms[bot] = Vector3.down; norms[bot + 1] = Vector3.down;
                uvs[bot] = new Vector2(0f, 0.5f); uvs[bot + 1] = new Vector2(1f, 0.5f);
            }

            int t = 0;
            for (int i = 0; i < segs; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                tris[t++] = a; tris[t++] = c; tris[t++] = b;
                tris[t++] = b; tris[t++] = c; tris[t++] = d;

                int ba = halfVerts + i * 2, bb = ba + 1, bc = ba + 2, bd = ba + 3;
                tris[t++] = ba; tris[t++] = bb; tris[t++] = bc;
                tris[t++] = bb; tris[t++] = bd; tris[t++] = bc;
            }
            var mesh = new Mesh { name = "HighResPlanetaryRing" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
