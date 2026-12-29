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
        public const float WorldHalfSize = 152f;
        public const int GridResolution = 210;

        // Exposed for legacy references — backed directly by IdhCanyonMapLayout!
        public static readonly Vector3[] WingPositions = new Vector3[]
        {
            new Vector3(-92f, 1.8f,  92f),  // NW Diamond: Ironclad Armory
            new Vector3(-46f, 0.6f,  56f),  // NW Circle:  Crystal Grotto
            new Vector3(-30f, 0.8f, -104f), // S Pentagon: Aeon Citadel
            new Vector3( 68f, -1.2f, -46f), // SE Hexagon: Sunken Sanctum
        };

        public static float SampleTerrainHeight(float x, float z, Vector3[] sectorPositions)
        {
            // Exact SDF of the interconnected Hub + Corridors + 7 Outer Rooms!
            float sdf = IdhCanyonMapLayout.EvaluateWalkableSdf(x, z, out float floorY);

            // Subtle natural rocky ground undulation inside walkable corridors & rooms
            float floorNoise = (Mathf.PerlinNoise(x * 0.055f + 17.2f, z * 0.055f + 9.4f) - 0.50f) * 0.65f;
            float centerFlat = Mathf.SmoothStep(0f, -6f, sdf); // Extra smooth near room centers/corridor spines
            float h = floorY + floorNoise * (1f - centerFlat * 0.65f);

            if (sdf > 0f)
            {
                // Natural stepped canyon mesa bank rising over 11m to a FLAT-TOPPED +12.5m plateau!
                // NEVER stretches infinitely into the sky — keeps the 360-deg space nebula & ringed planet wide open!
                float bankT = Mathf.Clamp01(sdf / 11.5f);
                float smoothBank = bankT * bankT * (3f - 2f * bankT);
                // Subtle natural canyon rock terrace shelf halfway up the mesa bank
                float terrace = smoothBank + Mathf.Sin(smoothBank * Mathf.PI * 2f) * 0.055f;
                float mesaTopUndulation = (Mathf.PerlinNoise(x * 0.032f + 4.1f, z * 0.032f + 8.7f) - 0.45f) * 2.8f;
                h += terrace * (IdhCanyonMapLayout.MesaHeight + mesaTopUndulation);
            }

            return h;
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
            // 1. Real 4K UHD NASA SVS Deep Star Map (4096x2048 Milky Way & Gaia starfield), with procedural fallback!
            Shader panoShader = Shader.Find("Skybox/Panoramic");
            if (panoShader != null)
            {
                Texture2D spaceTex = Resources.Load<Texture2D>("PBR/space_skybox_4k") ?? CreateDeepSpaceNebulaPanorama(1024, 512);
                Material skyMat = new Material(panoShader);
                skyMat.SetTexture("_MainTex", spaceTex);
                skyMat.SetFloat("_Exposure", 1.55f);
                skyMat.SetFloat("_Rotation", 24f);
                skyMat.SetColor("_Tint", new Color(0.86f, 0.90f, 1.00f, 1f));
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
            Texture2D groundAlb = Resources.Load<Texture2D>("PBR/canyon_albedo");
            Texture2D groundNorm = Resources.Load<Texture2D>("PBR/canyon_normal");
            Texture2D cliffAlb = Resources.Load<Texture2D>("PBR/cave_albedo");
            Texture2D cliffNorm = Resources.Load<Texture2D>("PBR/cave_normal");

            // AAA Triplanar Slope-Blended Canyon Shader:
            // - Flat floors: Dual-scale anti-tiled rocky gravel with macro-entropy breakup
            // - Sloped walls: Vertical sedimentary cliff rock with ZERO UV stretching!
            Shader triShader = Shader.Find("IdhHarness/TriplanarCanyonPbr");
            if (triShader != null)
            {
                Material triMat = new Material(triShader);
                if (groundAlb != null) { groundAlb.wrapMode = TextureWrapMode.Repeat; triMat.SetTexture("_GroundAlbedo", groundAlb); }
                if (groundNorm != null) { groundNorm.wrapMode = TextureWrapMode.Repeat; triMat.SetTexture("_GroundNormal", groundNorm); }
                if (cliffAlb != null) { cliffAlb.wrapMode = TextureWrapMode.Repeat; triMat.SetTexture("_CliffAlbedo", cliffAlb); }
                if (cliffNorm != null) { cliffNorm.wrapMode = TextureWrapMode.Repeat; triMat.SetTexture("_CliffNormal", cliffNorm); }
                triMat.SetColor("_GroundTint", new Color(0.76f, 0.65f, 0.56f, 1f));
                triMat.SetColor("_CliffTint", new Color(0.50f, 0.42f, 0.39f, 1f));
                triMat.SetFloat("_GroundScale", 0.088f);
                triMat.SetFloat("_CliffScale", 0.072f);
                triMat.SetFloat("_BumpStrength", 1.95f);
                triMat.SetFloat("_SlopeThreshold", 0.78f);
                triMat.SetFloat("_SlopeBlend", 0.16f);
                triMat.SetFloat("_Glossiness", 0.14f);
                return triMat;
            }

            Material mat = new Material(Shader.Find("Standard"));
            if (groundAlb != null)
            {
                groundAlb.wrapMode = TextureWrapMode.Repeat;
                mat.SetTexture("_MainTex", groundAlb);
                mat.color = new Color(0.76f, 0.66f, 0.58f);
            }
            else mat.color = new Color(0.62f, 0.48f, 0.38f);
            if (groundNorm != null)
            {
                groundNorm.wrapMode = TextureWrapMode.Repeat;
                mat.SetTexture("_BumpMap", groundNorm);
                mat.SetFloat("_BumpScale", 2.45f);
                mat.EnableKeyword("_NORMALMAP");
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
            // Real 4K NASA Hubble OPAL Jupiter Map (`4096x2048`) using Fog-Off crescent/atmospheric rim shader!
            // Immune to canyon distance fog so it NEVER turns gray at 840m!
            Texture2D tex = Resources.Load<Texture2D>("PBR/planet_gasgiant_4k");
            Shader sh = Shader.Find("IdhHarness/SkyPlanetNoFog") ?? Shader.Find("Standard");
            Material mat = new Material(sh);
            if (tex != null) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_Tint")) mat.SetColor("_Tint", new Color(1.00f, 0.96f, 0.92f, 1f));
            if (mat.HasProperty("_RimColor")) mat.SetColor("_RimColor", new Color(0.34f, 0.68f, 1.00f, 1f));
            if (mat.HasProperty("_RimIntensity")) mat.SetFloat("_RimIntensity", 0.65f);
            if (mat.HasProperty("_SunDir")) mat.SetVector("_SunDir", new Vector4(-0.62f, 0.45f, -0.64f, 0f));
            return mat;
        }

        private static Material CreateCrescentMoonMaterial()
        {
            // Real 4K NASA LRO CGI Moon Map (`4096x2048`) with Fog-Off crisp cratered crescent shading!
            Texture2D tex = Resources.Load<Texture2D>("PBR/moon_surface_4k");
            Shader sh = Shader.Find("IdhHarness/SkyPlanetNoFog") ?? Shader.Find("Standard");
            Material mat = new Material(sh);
            if (tex != null) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_Tint")) mat.SetColor("_Tint", new Color(0.92f, 0.94f, 0.98f, 1f));
            if (mat.HasProperty("_RimColor")) mat.SetColor("_RimColor", new Color(0.56f, 0.72f, 0.96f, 1f));
            if (mat.HasProperty("_RimIntensity")) mat.SetFloat("_RimIntensity", 0.30f);
            if (mat.HasProperty("_SunDir")) mat.SetVector("_SunDir", new Vector4(-0.62f, 0.45f, -0.64f, 0f));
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
                float alpha = Mathf.Clamp01(edgeFade * cassini * ringlets * 0.62f);
                Color c = Color.Lerp(new Color(0.62f, 0.58f, 0.66f, alpha), new Color(0.96f, 0.86f, 0.74f, alpha), ringlets);
                for (int y = 0; y < 4; y++) tex.SetPixel(x, y, c);
            }
            tex.Apply();
            Shader sh = Shader.Find("IdhHarness/SkyRingNoFog") ?? Shader.Find("Standard");
            Material mat = new Material(sh);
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
