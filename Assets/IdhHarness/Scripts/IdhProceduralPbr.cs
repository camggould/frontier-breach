using UnityEngine;

namespace IdhHarness
{
    /// <summary>
    /// High-Fidelity PBR & Terrain Engine for Frontier Breach v6:
    /// - Real 4K Poly Haven HDRI Skybox (`Skybox/Panoramic` from `Resources/PBR/frontier_skybox.hdr`)
    ///   plus a crisp 3D Ringed Alien Planet & Moon floating high above the horizon!
    /// - Real 2K Photographed Poly Haven PBR Maps (Albedo + Tangent-Space Normal Maps):
    ///   Canyon Rock (`canyon_albedo`/`canyon_normal`), Cave Cliffs (`cave_albedo`/`cave_normal`),
    ///   and Sci-Fi Metal Plate (`metal_albedo`/`metal_normal`).
    /// - Multi-Elevation 112x112 Sculpted Canyon Terrain (NOT a flat plane!):
    ///   Elevated North Armory Ridge (+5.0m), Sunken East Crystal Grotto (-3.0m),
    ///   Elevated West Citadel Cliff (+4.0m), Sunken South Sanctum Crater (-3.2m),
    ///   and undulating canyon ridges & sloped ramps throughout!
    /// </summary>
    public static class IdhProceduralPbr
    {
        public const float WorldHalfSize = 118f;
        public const int GridResolution = 112;

        // Multi-elevation Wing plazas so the world has genuine verticality & topography!
        public static readonly Vector3[] WingPositions = new Vector3[]
        {
            new Vector3(0f, 5.0f, 68f),    // North: Elevated Armory Bunker (+5.0m ridge)
            new Vector3(68f, -2.8f, 0f),   // East:  Sunken Crystal Cavern (-2.8m grotto)
            new Vector3(-68f, 4.0f, 0f),   // West:  Elevated Aeon Citadel (+4.0m fortress cliff)
            new Vector3(0f, -3.0f, -68f),  // South: Sunken Sanctum Vault (-3.0m crater chamber)
        };

        public static float SampleTerrainHeight(float x, float z, Vector3[] sectorPositions)
        {
            float distFromCenter = Mathf.Sqrt(x * x + z * z);

            // Bold multi-octave alien canyon ridges & valleys (real verticality!)
            float h = 0f;
            h += (Mathf.PerlinNoise(x * 0.026f + 11.3f, z * 0.026f + 7.1f) - 0.45f) * 8.5f;
            h += (Mathf.PerlinNoise(x * 0.072f + 43.7f, z * 0.072f + 19.4f) - 0.50f) * 2.6f;
            h += (Mathf.PerlinNoise(x * 0.19f + 91.2f, z * 0.19f + 5.8f) - 0.50f) * 0.55f;

            // Towering outer canyon walls around far perimeter (r > 84m)
            if (distFromCenter > 84f)
            {
                float rimT = Mathf.Clamp01((distFromCenter - 84f) / 32f);
                float ridgeNoise = 0.65f + 0.7f * Mathf.PerlinNoise(x * 0.055f + 3f, z * 0.055f + 8f);
                h += rimT * rimT * 28f * ridgeNoise;
            }

            // Smoothly blend Central Hub basin (y = 0)
            float hubBlend = Mathf.Clamp01((distFromCenter - 12.5f) / 9f);
            h *= hubBlend;

            // Smoothly blend each of the 10 Sector Safe House plateaus at varied elevations!
            if (sectorPositions != null)
            {
                for (int i = 0; i < sectorPositions.Length; i++)
                {
                    float targetY = sectorPositions[i].y;
                    h = BlendPlateau(x, z, sectorPositions[i].x, sectorPositions[i].z, 9.5f, 18.5f, targetY, h);
                }
            }

            // Smoothly blend all 4 outer Wing plazas (elevated ridges & sunken grottos with natural slopes!)
            for (int w = 0; w < WingPositions.Length; w++)
            {
                h = BlendPlateau(x, z, WingPositions[w].x, WingPositions[w].z, 13.5f, 26.0f, WingPositions[w].y, h);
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
                    uvs[idx] = new Vector2(ix / (float)n * 24f, iz / (float)n * 24f);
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

        /// <summary>
        /// Real 4K GPU Panoramic HDRI Skybox (Poly Haven `frontier_skybox.hdr`) +
        /// crisp 3D physical Ringed Alien Planet & Moon floating high in the sky!
        /// </summary>
        public static void ApplyHighFidelitySkybox(Camera cam)
        {
            Texture2D hdri = Resources.Load<Texture2D>("PBR/frontier_skybox");
            Shader panoShader = Shader.Find("Skybox/Panoramic");

            if (hdri != null && panoShader != null)
            {
                Material skyMat = new Material(panoShader);
                skyMat.SetTexture("_MainTex", hdri);
                skyMat.SetFloat("_Exposure", 1.15f);
                skyMat.SetFloat("_Rotation", 28f);
                skyMat.SetColor("_Tint", new Color(0.56f, 0.54f, 0.56f, 1f));
                RenderSettings.skybox = skyMat;
                if (cam != null) cam.clearFlags = CameraClearFlags.Skybox;
                DynamicGI.UpdateEnvironment();
            }

            // Add a razor-sharp 3D Ringed Alien Gas Giant & Moon high in the sky!
            var planetRoot = new GameObject("SkyRingedGasGiant");
            planetRoot.transform.position = new Vector3(175f, 120f, 195f);
            planetRoot.transform.rotation = Quaternion.Euler(22f, -35f, -18f);

            var planet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(planet.GetComponent<Collider>());
            planet.transform.SetParent(planetRoot.transform, false);
            planet.transform.localScale = Vector3.one * 58f;
            var planetMat = CreateBandPlanetMaterial();
            var pmr = planet.GetComponent<MeshRenderer>();
            pmr.sharedMaterial = planetMat;
            pmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pmr.receiveShadows = false;

            // Crisp 3D Planetary Ring Disc
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.transform.SetParent(planetRoot.transform, false);
            ring.transform.localScale = new Vector3(122f, 0.25f, 122f);
            var ringMat = CreateTranslucentEnergyMaterial(new Color(0.95f, 0.78f, 0.58f), 0.32f);
            var rmr = ring.GetComponent<MeshRenderer>();
            rmr.sharedMaterial = ringMat;
            rmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Companion Moon
            var moon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(moon.GetComponent<Collider>());
            moon.transform.position = new Vector3(95f, 138f, 215f);
            moon.transform.localScale = Vector3.one * 15f;
            var moonMat = CreateCaveCliffPbrMaterial(new Color(0.82f, 0.85f, 0.90f));
            var mmr = moon.GetComponent<MeshRenderer>();
            mmr.sharedMaterial = moonMat;
            mmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public static Material CreateCanyonPbrMaterial()
        {
            Texture2D albedo = Resources.Load<Texture2D>("PBR/canyon_albedo");
            Texture2D normal = Resources.Load<Texture2D>("PBR/canyon_normal");

            Material mat = new Material(Shader.Find("Standard"));
            if (albedo != null)
            {
                albedo.wrapMode = TextureWrapMode.Repeat;
                mat.SetTexture("_MainTex", albedo);
                mat.color = new Color(1.0f, 0.86f, 0.72f); // Warm sunlit alien sandstone tint
            }
            else
            {
                mat.color = new Color(0.76f, 0.52f, 0.34f);
            }

            if (normal != null)
            {
                normal.wrapMode = TextureWrapMode.Repeat;
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", 1.55f);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Metallic", 0.04f);
            mat.SetFloat("_Glossiness", 0.24f);
            return mat;
        }

        public static Material CreateCaveCliffPbrMaterial(Color tint)
        {
            Texture2D albedo = Resources.Load<Texture2D>("PBR/cave_albedo");
            Texture2D normal = Resources.Load<Texture2D>("PBR/cave_normal");

            Material mat = new Material(Shader.Find("Standard"));
            mat.color = tint;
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
                mat.SetFloat("_BumpScale", 1.65f);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Metallic", 0.06f);
            mat.SetFloat("_Glossiness", 0.26f);
            return mat;
        }

        public static Material CreateSciFiMetalPbrMaterial(Color tint, float metallic = 0.72f, float smoothness = 0.64f)
        {
            Texture2D albedo = Resources.Load<Texture2D>("PBR/metal_albedo");
            Texture2D normal = Resources.Load<Texture2D>("PBR/metal_normal");

            Material mat = new Material(Shader.Find("Standard"));
            mat.color = tint;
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
                mat.SetFloat("_BumpScale", 1.25f);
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
            mat.color = Color.Lerp(tint, Color.white, 0.2f);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", 1.2f);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Metallic", 0.35f);
            mat.SetFloat("_Glossiness", 0.90f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", tint * 0.80f);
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
            const int sz = 256;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, true);
            for (int y = 0; y < sz; y++)
            {
                float v = y / (float)sz;
                for (int x = 0; x < sz; x++)
                {
                    float u = x / (float)sz;
                    float swirl = Mathf.PerlinNoise(u * 6f, v * 12f) * 0.14f;
                    float bands = 0.5f + 0.5f * Mathf.Sin((v + swirl) * 28f);
                    Color c = Color.Lerp(new Color(0.66f, 0.32f, 0.24f), new Color(0.96f, 0.80f, 0.60f), bands);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            Material mat = new Material(Shader.Find("Standard"));
            mat.SetTexture("_MainTex", tex);
            mat.SetFloat("_Glossiness", 0.18f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.28f, 0.18f, 0.14f));
            return mat;
        }
    }
}
