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

            // Multi-octave alien canyon strata & rolling dunes
            float h = 0f;
            h += (Mathf.PerlinNoise(x * 0.020f + 11.3f, z * 0.020f + 7.1f) - 0.45f) * 9.0f;
            h += (Mathf.PerlinNoise(x * 0.058f + 43.7f, z * 0.058f + 19.4f) - 0.50f) * 2.8f;
            h += (Mathf.PerlinNoise(x * 0.16f + 91.2f, z * 0.16f + 5.8f) - 0.50f) * 0.6f;

            // Dividing inner canyon ridge ring (r ~ 44..64m) that compartmentalizes the map
            // into a Central Basin + 4 Outer Valleys, broken by 4 wide walkable Archway Passes!
            if (distFromCenter > 36f && distFromCenter < 70f)
            {
                float ringT = 1f - Mathf.Abs((distFromCenter - 53f) / 17f);
                ringT = Mathf.Clamp01(ringT);
                float ringSmooth = ringT * ringT * (3f - 2f * ringT);

                // Carve 4 wide smooth passes at Cardinal N/E/W/S angles (0, 90, 180, 270 deg)
                float angle = Mathf.Atan2(z, x); // -PI..PI
                float distToCardinal = Mathf.Abs(Mathf.Sin(angle * 2f)); // 0 at N/E/W/S, 1 at diagonals
                float passMask = Mathf.SmoothStep(0.18f, 0.52f, distToCardinal);

                float crag = 0.72f + 0.56f * Mathf.PerlinNoise(x * 0.065f + 5f, z * 0.065f + 14f);
                h += ringSmooth * passMask * 14.5f * crag;
            }

            // Towering outer canyon boundary cliffs (r > 134m)
            if (distFromCenter > 134f)
            {
                float rimT = Mathf.Clamp01((distFromCenter - 134f) / 38f);
                float ridgeNoise = 0.65f + 0.7f * Mathf.PerlinNoise(x * 0.045f + 3f, z * 0.045f + 8f);
                h += rimT * rimT * 34f * ridgeNoise;
            }

            // Smoothly flatten Central Hub Basin (y = 0)
            float hubBlend = Mathf.Clamp01((distFromCenter - 15.5f) / 11f);
            h *= hubBlend;

            // Smoothly carve the 4 Archway Choke Passes so walking/kiting through them is silky smooth!
            for (int a = 0; a < ArchwayPassPositions.Length; a++)
            {
                h = BlendPlateau(x, z, ArchwayPassPositions[a].x, ArchwayPassPositions[a].z, 11.5f, 22.0f, ArchwayPassPositions[a].y, h);
            }

            // Wide flat plateaus for all 10 Outer Sector Outposts (NO sloped gaps underneath pads!)
            if (sectorPositions != null)
            {
                for (int i = 0; i < sectorPositions.Length; i++)
                {
                    h = BlendPlateau(x, z, sectorPositions[i].x, sectorPositions[i].z, 11.5f, 22.0f, sectorPositions[i].y, h);
                }
            }

            // Wide flat plateaus for all 4 Outer Biome Plazas
            for (int w = 0; w < WingPositions.Length; w++)
            {
                h = BlendPlateau(x, z, WingPositions[w].x, WingPositions[w].z, 16.0f, 30.0f, WingPositions[w].y, h);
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
            Texture2D hdri = Resources.Load<Texture2D>("PBR/frontier_skybox");
            Shader panoShader = Shader.Find("Skybox/Panoramic");

            if (hdri != null && panoShader != null)
            {
                Material skyMat = new Material(panoShader);
                skyMat.SetTexture("_MainTex", hdri);
                // Calibrated for Linear Color Space + ACES Tonemapping (dramatic moody twilight dusk!)
                skyMat.SetFloat("_Exposure", 0.78f);
                skyMat.SetFloat("_Rotation", 34f);
                skyMat.SetColor("_Tint", new Color(0.52f, 0.50f, 0.56f, 1f));
                RenderSettings.skybox = skyMat;
                if (cam != null) cam.clearFlags = CameraClearFlags.Skybox;
                DynamicGI.UpdateEnvironment();
            }

            // High-Resolution Smooth 64x48 Gas Giant (NO low-poly Unity PrimitiveType.Sphere facets!)
            Mesh hiResSphere = CreateHighResSphereMesh(64, 48);
            Mesh hiResRing = CreatePlanetaryRingDiscMesh(96, 1.38f, 2.28f);

            var planetRoot = new GameObject("SkyRingedGasGiant");
            planetRoot.transform.position = new Vector3(260f, 148f, 275f);
            planetRoot.transform.rotation = Quaternion.Euler(24f, -35f, -20f);

            var planet = new GameObject("GasGiantSurface");
            planet.transform.SetParent(planetRoot.transform, false);
            planet.transform.localScale = Vector3.one * 78f;
            planet.AddComponent<MeshFilter>().sharedMesh = hiResSphere;
            var pmr = planet.AddComponent<MeshRenderer>();
            pmr.sharedMaterial = CreateBandPlanetMaterial();
            pmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pmr.receiveShadows = false;

            // Thin translucent concentric atmospheric haze shell around the gas giant
            var atmo = new GameObject("GasGiantAtmosphere");
            atmo.transform.SetParent(planetRoot.transform, false);
            atmo.transform.localScale = Vector3.one * 81.2f;
            atmo.AddComponent<MeshFilter>().sharedMesh = hiResSphere;
            var amr = atmo.AddComponent<MeshRenderer>();
            amr.sharedMaterial = CreateTranslucentEnergyMaterial(new Color(0.42f, 0.62f, 0.96f), 0.09f);
            amr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // True paper-thin 96-segment Saturnian planetary ring with radial Cassini bands!
            var ring = new GameObject("GasGiantRingSystem");
            ring.transform.SetParent(planetRoot.transform, false);
            ring.transform.localScale = Vector3.one * 78f;
            ring.AddComponent<MeshFilter>().sharedMesh = hiResRing;
            var rmr = ring.AddComponent<MeshRenderer>();
            rmr.sharedMaterial = CreatePlanetaryRingMaterial();
            rmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // High-Resolution Smooth Cratered Companion Moon
            var moon = new GameObject("CompanionCrateredMoon");
            moon.transform.position = new Vector3(130f, 178f, 295f);
            moon.transform.localScale = Vector3.one * 21f;
            moon.AddComponent<MeshFilter>().sharedMesh = hiResSphere;
            var mmr = moon.AddComponent<MeshRenderer>();
            mmr.sharedMaterial = CreateCaveCliffPbrMaterial(new Color(0.58f, 0.62f, 0.70f));
            mmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
                // Calibrated darker terracotta-basalt tint for Linear Color Space (zero washed-out glare!)
                mat.color = new Color(0.58f, 0.49f, 0.43f);
            }
            else mat.color = new Color(0.46f, 0.34f, 0.26f);

            if (normal != null)
            {
                normal.wrapMode = TextureWrapMode.Repeat;
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", 1.75f);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (detailNormal != null)
            {
                detailNormal.wrapMode = TextureWrapMode.Repeat;
                mat.SetTexture("_DetailNormalMap", detailNormal);
                mat.SetTextureScale("_DetailAlbedoMap", new Vector2(4.5f, 4.5f));
                mat.SetFloat("_DetailNormalMapScale", 0.55f);
                mat.EnableKeyword("_DETAIL_MULX2");
            }
            mat.SetFloat("_Metallic", 0.02f);
            mat.SetFloat("_Glossiness", 0.14f);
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

        private static Material CreateBandPlanetMaterial()
        {
            const int w = 512, h = 256;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)h;
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float swirl = (Mathf.PerlinNoise(u * 8f, v * 16f) - 0.5f) * 0.16f
                                + (Mathf.PerlinNoise(u * 22f + 4f, v * 40f + 9f) - 0.5f) * 0.05f;
                    float bands = 0.5f + 0.5f * Mathf.Sin((v + swirl) * 34f);
                    float fine = 0.5f + 0.5f * Mathf.Cos((v * 2.1f - swirl) * 62f);
                    Color baseCol = Color.Lerp(new Color(0.32f, 0.18f, 0.16f), new Color(0.72f, 0.54f, 0.40f), bands);
                    baseCol = Color.Lerp(baseCol, new Color(0.54f, 0.44f, 0.48f), fine * 0.25f);
                    tex.SetPixel(x, y, baseCol);
                }
            }
            tex.Apply();
            Material mat = new Material(Shader.Find("Standard"));
            mat.SetTexture("_MainTex", tex);
            mat.SetFloat("_Glossiness", 0.12f);
            mat.SetFloat("_Metallic", 0.0f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.06f, 0.04f, 0.04f));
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
                float cassini = (r > 0.58f && r < 0.66f) ? 0.06f : 1.0f;
                float ringlets = 0.55f + 0.45f * Mathf.Sin(r * 75f) * Mathf.Cos(r * 19f);
                float alpha = Mathf.Clamp01(edgeFade * cassini * ringlets * 0.52f);
                Color c = Color.Lerp(new Color(0.58f, 0.46f, 0.36f, alpha), new Color(0.86f, 0.74f, 0.60f, alpha), ringlets);
                for (int y = 0; y < 4; y++) tex.SetPixel(x, y, c);
            }
            tex.Apply();
            Material mat = CreateTranslucentEnergyMaterial(new Color(0.82f, 0.70f, 0.58f), 1.0f);
            mat.SetTexture("_MainTex", tex);
            mat.SetColor("_EmissionColor", new Color(0.14f, 0.11f, 0.09f));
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
