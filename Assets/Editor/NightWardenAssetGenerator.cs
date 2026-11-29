#if UNITY_EDITOR
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using NightWarden.Player;
using NightWarden.SLAM;
using NightWarden.UI;
using NightWarden.Audio;
using NightWarden.AI;
using NightWarden.Environment;

namespace NightWarden.EditorTools
{
    /// <summary>
    /// AAA Tactical Vigilante visual generator and lighting setup for Night Warden: Echo Protocol.
    /// Creates realistic PBR materials, normal maps, cowl and segmented armor pieces,
    /// dynamic cape sway, cinematic moonlight, cyan rim light, post-processing volume,
    /// and wet rain city atmosphere.
    /// </summary>
    public static class NightWardenAssetGenerator
    {
        private const string TexturesPath = "Assets/Textures";
        private const string MaterialsPath = "Assets/Materials";
        private const string ResTexturesPath = "Assets/Resources/Textures";
        private const string ResMaterialsPath = "Assets/Resources/Materials";
        private const string SettingsPath = "Assets/Settings";

        [MenuItem("Night Warden/Generate Tactical Vigilante & Cinematic Lighting", false, 1)]
        public static void GenerateAllVisuals()
        {
            EnsureDirectories();
            GenerateNormalMaps();
            GenerateParticleTextures();
            CreateTacticalMaterials();
            ConfigureShadowDistance(40f);
            CreateGlobalVolumeProfile();
            BuildTacticalVigilanteAndLightingInActiveScene();
            SetupOminousSoundtrack();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=#00e5ff><b>[Night Warden]</b> Tactical Vigilante visual overhaul and cinematic lighting setup complete!</color>");
        }

        private static void EnsureDirectories()
        {
            if (!Directory.Exists(TexturesPath)) Directory.CreateDirectory(TexturesPath);
            if (!Directory.Exists(MaterialsPath)) Directory.CreateDirectory(MaterialsPath);
            if (!Directory.Exists(ResTexturesPath)) Directory.CreateDirectory(ResTexturesPath);
            if (!Directory.Exists(ResMaterialsPath)) Directory.CreateDirectory(ResMaterialsPath);
            if (!Directory.Exists(SettingsPath)) Directory.CreateDirectory(SettingsPath);
        }

        public static void GenerateNormalMaps()
        {
            string weavePath = Path.Combine(TexturesPath, "T_TacticalWeave_Normal.png");
            if (!File.Exists(weavePath))
            {
                Texture2D weaveTex = CreateCarbonWeaveNormalTexture(256, 256);
                byte[] bytes = weaveTex.EncodeToPNG();
                File.WriteAllBytes(weavePath, bytes);
                AssetDatabase.ImportAsset(weavePath);
                ConfigureAsNormalMap(weavePath);
            }

            string platePath = Path.Combine(TexturesPath, "T_ArmorPlate_Normal.png");
            if (!File.Exists(platePath))
            {
                Texture2D plateTex = CreateArmorPlateNormalTexture(256, 256);
                byte[] bytes = plateTex.EncodeToPNG();
                File.WriteAllBytes(platePath, bytes);
                AssetDatabase.ImportAsset(platePath);
                ConfigureAsNormalMap(platePath);
            }

            string asphaltPath = Path.Combine(TexturesPath, "T_Asphalt_Normal.png");
            if (!File.Exists(asphaltPath))
            {
                Texture2D asphaltTex = CreateAsphaltNormalTexture(256, 256);
                byte[] bytes = asphaltTex.EncodeToPNG();
                File.WriteAllBytes(asphaltPath, bytes);
                AssetDatabase.ImportAsset(asphaltPath);
                ConfigureAsNormalMap(asphaltPath);
            }
        }

        private static void ConfigureAsNormalMap(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
        }

        private static Texture2D CreateCarbonWeaveNormalTexture(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, true);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width * 32f;
                    float v = (float)y / height * 32f;
                    float pattern = Mathf.Sin(u * Mathf.PI * 2f) * Mathf.Cos(v * Mathf.PI * 2f);

                    float nx = pattern * 0.18f;
                    float ny = -pattern * 0.18f;
                    Vector3 n = new Vector3(nx, ny, 1f).normalized;

                    // Pack into tangent space normal (0..1 range)
                    Color c = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateArmorPlateNormalTexture(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, true);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    float v = (float)y / height;

                    // Beveled border effect around square armor module
                    float edgeDist = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                    float bevel = Mathf.Clamp01(edgeDist * 16f);

                    float dx = (u > 0.5f ? -1f : 1f) * (1f - bevel) * 0.35f;
                    float dy = (v > 0.5f ? -1f : 1f) * (1f - bevel) * 0.35f;
                    Vector3 n = new Vector3(dx, dy, 1f).normalized;

                    Color c = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateAsphaltNormalTexture(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, true);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float scale1 = Mathf.PerlinNoise(x * 0.15f, y * 0.15f);
                    float scale2 = Mathf.PerlinNoise(x * 0.45f + 50f, y * 0.45f + 50f);
                    float h = scale1 * 0.7f + scale2 * 0.3f;

                    float hR = Mathf.PerlinNoise((x + 1) * 0.15f, y * 0.15f);
                    float hU = Mathf.PerlinNoise(x * 0.15f, (y + 1) * 0.15f);

                    float dx = (h - hR) * 1.5f;
                    float dy = (h - hU) * 1.5f;
                    Vector3 n = new Vector3(dx, dy, 1f).normalized;

                    Color c = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        public static void CreateTacticalMaterials()
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Texture2D weaveNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(Path.Combine(TexturesPath, "T_TacticalWeave_Normal.png"));
            Texture2D armorNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(Path.Combine(TexturesPath, "T_ArmorPlate_Normal.png"));
            Texture2D asphaltNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(Path.Combine(TexturesPath, "T_Asphalt_Normal.png"));

            // 1. Tactical Fabric (Charcoal, Smoothness 0.35, Metallic 0.0)
            SaveMaterial("Mat_TacticalFabric.mat", litShader, mat =>
            {
                mat.SetColor("_BaseColor", new Color(0.075f, 0.082f, 0.095f, 1.0f)); // #131518
                mat.SetFloat("_Smoothness", 0.35f);
                mat.SetFloat("_Metallic", 0.0f);
                if (weaveNormal != null)
                {
                    mat.SetTexture("_BumpMap", weaveNormal);
                    mat.SetFloat("_BumpScale", 0.65f);
                    mat.EnableKeyword("_NORMALMAP");
                }
            });

            // 2. Armor Plates (Dark Matte Slate, Smoothness 0.60, Metallic 0.50)
            SaveMaterial("Mat_ArmorPlates.mat", litShader, mat =>
            {
                mat.SetColor("_BaseColor", new Color(0.095f, 0.106f, 0.125f, 1.0f)); // #181B20
                mat.SetFloat("_Smoothness", 0.60f);
                mat.SetFloat("_Metallic", 0.50f);
                if (armorNormal != null)
                {
                    mat.SetTexture("_BumpMap", armorNormal);
                    mat.SetFloat("_BumpScale", 0.85f);
                    mat.EnableKeyword("_NORMALMAP");
                }
            });

            // 3. Utility Belt & Buckles (Classic Tactical Gold/Bronze, Smoothness 0.75, Metallic 0.85)
            SaveMaterial("Mat_UtilityBeltBuckles.mat", litShader, mat =>
            {
                mat.SetColor("_BaseColor", new Color(0.42f, 0.35f, 0.18f, 1.0f)); // Tactical gold/brass
                mat.SetFloat("_Smoothness", 0.75f);
                mat.SetFloat("_Metallic", 0.85f);
            });

            // 4. Cowl Eye Lenses (Emissive Angular White Glow)
            SaveMaterial("Mat_EyeLenses.mat", litShader, mat =>
            {
                mat.SetColor("_BaseColor", new Color(0.92f, 0.96f, 1.0f, 1.0f));
                mat.SetFloat("_Smoothness", 0.90f);
                mat.SetFloat("_Metallic", 0.1f);
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(1.8f, 2.2f, 2.6f) * 1.5f); // Ice cold emissive glow
            });

            // 5. Vigilante Cape (Double-sided dark fabric, subtle sheen)
            SaveMaterial("Mat_VigilanteCape.mat", litShader, mat =>
            {
                mat.SetColor("_BaseColor", new Color(0.055f, 0.062f, 0.075f, 1.0f)); // Midnight charcoal
                mat.SetFloat("_Smoothness", 0.35f);
                mat.SetFloat("_Metallic", 0.05f);
                mat.SetFloat("_Cull", 0f); // Double-sided rendering
                if (weaveNormal != null)
                {
                    mat.SetTexture("_BumpMap", weaveNormal);
                    mat.SetFloat("_BumpScale", 0.5f);
                    mat.EnableKeyword("_NORMALMAP");
                }
            });

            // 6. Wet Asphalt Ground (High smoothness for rain puddle reflections)
            SaveMaterial("Mat_WetAsphalt.mat", litShader, mat =>
            {
                mat.SetColor("_BaseColor", new Color(0.045f, 0.052f, 0.065f, 1.0f));
                mat.SetFloat("_Smoothness", 0.85f);
                mat.SetFloat("_Metallic", 0.15f);
                if (asphaltNormal != null)
                {
                    mat.SetTexture("_BumpMap", asphaltNormal);
                    mat.SetFloat("_BumpScale", 1.0f);
                    mat.EnableKeyword("_NORMALMAP");
                }
            });

            // 7. URP Particle Materials (Nudish-Magenta Rain, Splashes, Ectoplasm, Victory, PointCloud)
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            Texture2D rainTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Path.Combine(TexturesPath, "Tex_RainStreak.png"));
            Texture2D softTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Path.Combine(ResTexturesPath, "Tex_SoftParticle.png"));

            SaveParticleMaterial(Path.Combine(MaterialsPath, "Mat_RainDrop_NudishMagenta.mat"), particleShader, rainTex, additive: false);
            SaveParticleMaterial(Path.Combine(MaterialsPath, "Mat_RainSplash_NudishMagenta.mat"), particleShader, softTex, additive: false);
            SaveParticleMaterial(Path.Combine(ResMaterialsPath, "Mat_GhostEctoplasmURP.mat"), particleShader, softTex, additive: false);
            SaveParticleMaterial(Path.Combine(ResMaterialsPath, "Mat_CelebrationURP.mat"), particleShader, softTex, additive: true);
            SaveParticleMaterial(Path.Combine(ResMaterialsPath, "Mat_PointCloudURP.mat"), particleShader, softTex, additive: true);
        }

        private static void GenerateParticleTextures()
        {
            string rainPath = Path.Combine(TexturesPath, "Tex_RainStreak.png");
            if (!File.Exists(rainPath))
            {
                Texture2D tex = new Texture2D(32, 128, TextureFormat.RGBA32, true);
                for (int y = 0; y < 128; y++)
                {
                    float ny = (y / 127f) * 2f - 1f;
                    float yAlpha = Mathf.Pow(Mathf.Max(0f, 1f - ny * ny), 1.4f);
                    for (int x = 0; x < 32; x++)
                    {
                        float nx = (x / 31f) * 2f - 1f;
                        float xAlpha = Mathf.Pow(Mathf.Max(0f, 1f - nx * nx), 2.2f);
                        float a = xAlpha * yAlpha;
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                tex.Apply();
                File.WriteAllBytes(rainPath, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(rainPath);
                ConfigureAsParticleSprite(rainPath);
            }

            string softPath = Path.Combine(ResTexturesPath, "Tex_SoftParticle.png");
            if (!File.Exists(softPath))
            {
                Texture2D tex = new Texture2D(64, 64, TextureFormat.RGBA32, true);
                for (int y = 0; y < 64; y++)
                {
                    float ny = (y / 63f) * 2f - 1f;
                    for (int x = 0; x < 64; x++)
                    {
                        float nx = (x / 63f) * 2f - 1f;
                        float r = Mathf.Sqrt(nx * nx + ny * ny);
                        float a = Mathf.Clamp01(1f - r);
                        a = a * a * (3f - 2f * a);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                tex.Apply();
                File.WriteAllBytes(softPath, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(softPath);
                ConfigureAsParticleSprite(softPath);
            }
        }

        private static void ConfigureAsParticleSprite(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
        }

        private static void SaveParticleMaterial(string path, Shader shader, Texture2D mainTex, bool additive)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = (mat == null);
            if (created) mat = new Material(shader);
            else mat.shader = shader;

            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", additive ? 2f : 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            mat.SetInt("_ZWrite", 0);
            mat.SetColor("_BaseColor", Color.white);
            if (mainTex != null) mat.SetTexture("_BaseMap", mainTex);
            mat.renderQueue = 3000;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (additive) mat.EnableKeyword("_BLENDMODE_ADD");
            else mat.DisableKeyword("_BLENDMODE_ADD");

            if (created) AssetDatabase.CreateAsset(mat, path);
            else EditorUtility.SetDirty(mat);
        }

        private static void SaveMaterial(string fileName, Shader shader, System.Action<Material> configure)
        {
            string path = Path.Combine(MaterialsPath, fileName);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                configure(mat);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
                configure(mat);
                EditorUtility.SetDirty(mat);
            }
        }

        public static void ConfigureShadowDistance(float distance)
        {
            string[] rpPaths = { "Assets/Settings/PC_RPAsset.asset", "Assets/Settings/Mobile_RPAsset.asset" };
            foreach (string assetPath in rpPaths)
            {
                var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
                if (urpAsset != null)
                {
                    urpAsset.shadowDistance = distance;
                    EditorUtility.SetDirty(urpAsset);
                }
            }
        }

        public static void CreateGlobalVolumeProfile()
        {
            string profilePath = Path.Combine(SettingsPath, "NightWardenVolumeProfile.asset");
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            // 1. Bloom
            var bloom = GetOrAddVolumeComponent<Bloom>(profile, profilePath);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.9f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.5f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.7f;

            // 2. Vignette
            var vignette = GetOrAddVolumeComponent<Vignette>(profile, profilePath);
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.35f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.4f;

            // 3. Film Grain
            var filmGrain = GetOrAddVolumeComponent<FilmGrain>(profile, profilePath);
            filmGrain.type.overrideState = true;
            filmGrain.type.value = FilmGrainLookup.Thin1;
            filmGrain.intensity.overrideState = true;
            filmGrain.intensity.value = 0.15f;

            // 4. Color Adjustments
            var colorAdjust = GetOrAddVolumeComponent<ColorAdjustments>(profile, profilePath);
            colorAdjust.saturation.overrideState = true;
            colorAdjust.saturation.value = -15f; // Slight gritty desaturation
            colorAdjust.colorFilter.overrideState = true;
            colorAdjust.colorFilter.value = new Color(0.85f, 0.92f, 1.0f); // Cold blue-teal tint
            colorAdjust.contrast.overrideState = true;
            colorAdjust.contrast.value = 12f;

            // 5. Tonemapping
            var tonemapping = GetOrAddVolumeComponent<Tonemapping>(profile, profilePath);
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.ACES;

            // 6. Depth of Field
            var dof = GetOrAddVolumeComponent<DepthOfField>(profile, profilePath);
            dof.mode.overrideState = true;
            dof.mode.value = DepthOfFieldMode.Gaussian;
            dof.gaussianStart.overrideState = true;
            dof.gaussianStart.value = 14f;
            dof.gaussianEnd.overrideState = true;
            dof.gaussianEnd.value = 45f;

            // 7. Motion Blur
            var motionBlur = GetOrAddVolumeComponent<MotionBlur>(profile, profilePath);
            motionBlur.mode.overrideState = true;
            motionBlur.mode.value = MotionBlurMode.CameraAndObjects;
            motionBlur.intensity.overrideState = true;
            motionBlur.intensity.value = 0.18f;
            motionBlur.quality.overrideState = true;
            motionBlur.quality.value = MotionBlurQuality.Low;

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        private static T GetOrAddVolumeComponent<T>(VolumeProfile profile, string assetPath) where T : VolumeComponent
        {
            if (profile.TryGet<T>(out var comp) && comp != null) return comp;
            comp = profile.Add<T>(true);
            AssetDatabase.AddObjectToAsset(comp, assetPath);
            return comp;
        }

        public static void BuildTacticalVigilanteAndLightingInActiveScene()
        {
            // Load Materials
            Material matFabric = AssetDatabase.LoadAssetAtPath<Material>(Path.Combine(MaterialsPath, "Mat_TacticalFabric.mat"));
            Material matArmor = AssetDatabase.LoadAssetAtPath<Material>(Path.Combine(MaterialsPath, "Mat_ArmorPlates.mat"));
            Material matBuckles = AssetDatabase.LoadAssetAtPath<Material>(Path.Combine(MaterialsPath, "Mat_UtilityBeltBuckles.mat"));
            Material matEyes = AssetDatabase.LoadAssetAtPath<Material>(Path.Combine(MaterialsPath, "Mat_EyeLenses.mat"));
            Material matCape = AssetDatabase.LoadAssetAtPath<Material>(Path.Combine(MaterialsPath, "Mat_VigilanteCape.mat"));
            Material matWetAsphalt = AssetDatabase.LoadAssetAtPath<Material>(Path.Combine(MaterialsPath, "Mat_WetAsphalt.mat"));

            // 1. Atmosphere: RenderSettings Fog
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.045f, 0.065f, 0.10f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.025f, 0.038f, 0.065f);
            RenderSettings.fogDensity = 0.018f; // Tuned for better medium-range district readability

            // 2. Moonlight Directional Light
            GameObject moonObj = GameObject.Find("Directional_Moonlight");
            if (moonObj == null) moonObj = new GameObject("Directional_Moonlight");
            var moonLight = moonObj.GetComponent<Light>();
            if (moonLight == null) moonLight = moonObj.AddComponent<Light>();
            moonLight.type = LightType.Directional;
            moonLight.color = new Color(0.50f, 0.70f, 0.96f); // Cold blue moonlight
            moonLight.intensity = 0.42f; // Increased slightly so buildings and streets are legible
            moonLight.shadows = LightShadows.Soft;
            moonLight.shadowNormalBias = 0.4f;
            moonObj.transform.rotation = Quaternion.Euler(52f, -32f, 0f);

            // 3. Update Street Ground Material to Wet Asphalt
            GameObject ground = GameObject.Find("Street_Ground");
            if (ground != null && matWetAsphalt != null)
            {
                ground.GetComponent<MeshRenderer>().sharedMaterial = matWetAsphalt;
            }

            // 4. Global Volume
            GameObject volObj = GameObject.Find("Global_PostProcessingVolume");
            if (volObj == null) volObj = new GameObject("Global_PostProcessingVolume");
            var volume = volObj.GetComponent<Volume>();
            if (volume == null) volume = volObj.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Path.Combine(SettingsPath, "NightWardenVolumeProfile.asset"));

            // 5. Reflection Probe
            GameObject probeObj = GameObject.Find("District_ReflectionProbe");
            if (probeObj == null) probeObj = new GameObject("District_ReflectionProbe");
            var refProbe = probeObj.GetComponent<ReflectionProbe>();
            if (refProbe == null) refProbe = probeObj.AddComponent<ReflectionProbe>();
            refProbe.mode = ReflectionProbeMode.Baked;
            refProbe.boxProjection = true;
            refProbe.size = new Vector3(120f, 30f, 120f);
            refProbe.center = new Vector3(0f, 10f, 0f);
            refProbe.intensity = 0.65f;

            // 6. Light Probes for Dynamic Player & Guard Shading
            GameObject probeGroupObj = GameObject.Find("District_LightProbeGroup");
            if (probeGroupObj == null)
            {
                probeGroupObj = new GameObject("District_LightProbeGroup");
                var lpg = probeGroupObj.AddComponent<LightProbeGroup>();
                List<Vector3> probePositions = new List<Vector3>();
                for (float x = -35f; x <= 35f; x += 14f)
                {
                    for (float z = -45f; z <= 45f; z += 15f)
                    {
                        probePositions.Add(new Vector3(x, 0.5f, z));
                        probePositions.Add(new Vector3(x, 2.5f, z));
                    }
                }
                lpg.probePositions = probePositions.ToArray();
            }

            // 7. Player Character Overhaul
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null)
            {
                // CRUCIAL: Set Player to Layer 2 ("Ignore Raycast") so Echo Pulse never hits player
                SetLayerRecursively(playerObj, 2);

                // Configure EchoPulse hitLayers to explicitly ignore Layer 2
                var pulse = playerObj.GetComponent<EchoPulse>();
                if (pulse != null)
                {
                    var hitLayersProp = typeof(EchoPulse).GetField("hitLayers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    int maskWithoutPlayer = ~((1 << 2) | (1 << 3)); // Ignore Raycast & Water
                    hitLayersProp?.SetValue(pulse, (LayerMask)maskWithoutPlayer);
                }

                // Remove existing simple capsule body if present
                Transform oldBody = playerObj.transform.Find("Vigilante_Body");
                if (oldBody != null) Object.DestroyImmediate(oldBody.gameObject);

                Transform oldRig = playerObj.transform.Find("Vigilante_VisualRig");
                if (oldRig != null) Object.DestroyImmediate(oldRig.gameObject);

                Transform oldCape = playerObj.transform.Find("Vigilante_Cape");
                if (oldCape != null) Object.DestroyImmediate(oldCape.gameObject);

                Transform oldRim = playerObj.transform.Find("Player_RimLight");
                if (oldRim != null) Object.DestroyImmediate(oldRim.gameObject);

                Transform oldSonar = playerObj.transform.Find("Player_CowlSonarLight");
                if (oldSonar != null) Object.DestroyImmediate(oldSonar.gameObject);

                // Configure Player CharacterController for reduced, nimble vigilante scale
                var charCtrl = playerObj.GetComponent<CharacterController>();
                if (charCtrl != null)
                {
                    charCtrl.height = 1.55f;
                    charCtrl.radius = 0.32f;
                    charCtrl.center = Vector3.up * 0.775f;
                }

                // Build New Grounded Tactical Vigilante Visual Rig (Scaled down to 0.82)
                GameObject rigRoot = new GameObject("Vigilante_VisualRig");
                rigRoot.transform.SetParent(playerObj.transform, false);
                rigRoot.transform.localPosition = Vector3.zero;
                rigRoot.transform.localRotation = Quaternion.identity;
                rigRoot.transform.localScale = Vector3.one * 0.82f; // Reduced size as requested!

                // --- Base Body / Under-suit (Dark Tactical Fabric) ---
                GameObject torso = CreateVisualChild("Torso_Base", rigRoot.transform, PrimitiveType.Cube, 
                    new Vector3(0f, 1.15f, 0f), new Vector3(0.48f, 0.65f, 0.28f), matFabric);

                GameObject pelvis = CreateVisualChild("Pelvis_Base", rigRoot.transform, PrimitiveType.Cube, 
                    new Vector3(0f, 0.85f, 0f), new Vector3(0.44f, 0.22f, 0.26f), matFabric);

                // --- Segmented Chest Armor Plate (Smoothness 0.6, Metallic 0.5) ---
                GameObject chestPlate = CreateVisualChild("Armor_ChestPlate", torso.transform, PrimitiveType.Cube,
                    new Vector3(0f, 0.12f, 0.14f), new Vector3(0.46f, 0.32f, 0.08f), matArmor);

                // --- Armored Bat Emblem (Layered across Pectoral Armor) ---
                GameObject batEmblem = CreateVisualChild("Armor_BatEmblem_Center", chestPlate.transform, PrimitiveType.Cube,
                    new Vector3(0f, 0.03f, 0.055f), new Vector3(0.09f, 0.16f, 0.03f), matArmor);
                CreateVisualChild("Bat_Emblem_Ears", batEmblem.transform, PrimitiveType.Cube,
                    new Vector3(0f, 0.58f, 0f), new Vector3(0.55f, 0.35f, 0.55f), matArmor);

                GameObject wingL1 = CreateVisualChild("Bat_Wing_L1", batEmblem.transform, PrimitiveType.Cube,
                    new Vector3(-1.4f, 0.12f, 0f), new Vector3(1.8f, 0.65f, 0.8f), matArmor);
                wingL1.transform.localRotation = Quaternion.Euler(0f, 0f, 16f);

                GameObject wingL2 = CreateVisualChild("Bat_Wing_L2", batEmblem.transform, PrimitiveType.Cube,
                    new Vector3(-2.6f, 0.35f, 0f), new Vector3(1.5f, 0.45f, 0.7f), matArmor);
                wingL2.transform.localRotation = Quaternion.Euler(0f, 0f, 32f);

                GameObject wingR1 = CreateVisualChild("Bat_Wing_R1", batEmblem.transform, PrimitiveType.Cube,
                    new Vector3(1.4f, 0.12f, 0f), new Vector3(1.8f, 0.65f, 0.8f), matArmor);
                wingR1.transform.localRotation = Quaternion.Euler(0f, 0f, -16f);

                GameObject wingR2 = CreateVisualChild("Bat_Wing_R2", batEmblem.transform, PrimitiveType.Cube,
                    new Vector3(2.6f, 0.35f, 0f), new Vector3(1.5f, 0.45f, 0.7f), matArmor);
                wingR2.transform.localRotation = Quaternion.Euler(0f, 0f, -32f);

                GameObject abPlate1 = CreateVisualChild("Armor_AbPlate_Upper", torso.transform, PrimitiveType.Cube,
                    new Vector3(0f, -0.10f, 0.13f), new Vector3(0.38f, 0.10f, 0.07f), matArmor);

                GameObject abPlate2 = CreateVisualChild("Armor_AbPlate_Lower", torso.transform, PrimitiveType.Cube,
                    new Vector3(0f, -0.22f, 0.12f), new Vector3(0.34f, 0.09f, 0.06f), matArmor);

                GameObject backPlate = CreateVisualChild("Armor_BackPlate", torso.transform, PrimitiveType.Cube,
                    new Vector3(0f, 0.08f, -0.14f), new Vector3(0.44f, 0.40f, 0.07f), matArmor);

                // Tactical Shoulder Pauldrons
                GameObject shoulderL = CreateVisualChild("Armor_Shoulder_L", torso.transform, PrimitiveType.Cube,
                    new Vector3(-0.31f, 0.24f, 0f), new Vector3(0.18f, 0.12f, 0.22f), matArmor);
                shoulderL.transform.localRotation = Quaternion.Euler(0f, 0f, 20f);

                GameObject shoulderR = CreateVisualChild("Armor_Shoulder_R", torso.transform, PrimitiveType.Cube,
                    new Vector3(0.31f, 0.24f, 0f), new Vector3(0.18f, 0.12f, 0.22f), matArmor);
                shoulderR.transform.localRotation = Quaternion.Euler(0f, 0f, -20f);

                // --- Utility Belt ---
                GameObject belt = CreateVisualChild("UtilityBelt_Strap", rigRoot.transform, PrimitiveType.Cube,
                    new Vector3(0f, 0.88f, 0f), new Vector3(0.48f, 0.09f, 0.30f), matBuckles);

                GameObject buckle = CreateVisualChild("Belt_Buckle_Center", belt.transform, PrimitiveType.Cube,
                    new Vector3(0f, 0f, 0.16f), new Vector3(0.12f, 0.09f, 0.04f), matBuckles);

                // Tactical Pouches on Belt
                CreateVisualChild("Pouch_FL", belt.transform, PrimitiveType.Cube, new Vector3(-0.16f, 0f, 0.15f), new Vector3(0.08f, 0.11f, 0.06f), matArmor);
                CreateVisualChild("Pouch_FR", belt.transform, PrimitiveType.Cube, new Vector3(0.16f, 0f, 0.15f), new Vector3(0.08f, 0.11f, 0.06f), matArmor);
                CreateVisualChild("Pouch_SideL", belt.transform, PrimitiveType.Cube, new Vector3(-0.25f, 0f, 0f), new Vector3(0.06f, 0.11f, 0.10f), matArmor);
                CreateVisualChild("Pouch_SideR", belt.transform, PrimitiveType.Cube, new Vector3(0.25f, 0f, 0f), new Vector3(0.06f, 0.11f, 0.10f), matArmor);

                // Cylindrical Smoke Canisters on Rear/Side of Belt
                CreateVisualChild("Belt_Canister_L", belt.transform, PrimitiveType.Cylinder,
                    new Vector3(-0.18f, -0.01f, -0.14f), new Vector3(0.055f, 0.07f, 0.055f), matBuckles);
                CreateVisualChild("Belt_Canister_R", belt.transform, PrimitiveType.Cylinder,
                    new Vector3(0.18f, -0.01f, -0.14f), new Vector3(0.055f, 0.07f, 0.055f), matBuckles);

                // --- Arms & Bracers with 3 Serrated Bat Blade Fins ---
                GameObject armL = CreateVisualChild("Arm_Upper_L", rigRoot.transform, PrimitiveType.Capsule,
                    new Vector3(-0.35f, 1.20f, 0f), new Vector3(0.14f, 0.24f, 0.14f), matFabric);
                GameObject forearmL = CreateVisualChild("Forearm_L", rigRoot.transform, PrimitiveType.Capsule,
                    new Vector3(-0.35f, 0.88f, 0.04f), new Vector3(0.13f, 0.22f, 0.13f), matFabric);
                GameObject bracerL = CreateVisualChild("Bracer_Armor_L", forearmL.transform, PrimitiveType.Cube,
                    new Vector3(-0.06f, 0f, 0f), new Vector3(0.06f, 0.26f, 0.15f), matArmor);

                // 3 Bat Blade Fins on Left Forearm
                CreateVisualChild("Bat_Fin_L1", bracerL.transform, PrimitiveType.Cube,
                    new Vector3(-0.06f, 0.08f, -0.06f), new Vector3(0.018f, 0.055f, 0.12f), matArmor)
                    .transform.localRotation = Quaternion.Euler(-25f, 0f, 0f);
                CreateVisualChild("Bat_Fin_L2", bracerL.transform, PrimitiveType.Cube,
                    new Vector3(-0.06f, 0.0f, -0.06f), new Vector3(0.018f, 0.055f, 0.14f), matArmor)
                    .transform.localRotation = Quaternion.Euler(-25f, 0f, 0f);
                CreateVisualChild("Bat_Fin_L3", bracerL.transform, PrimitiveType.Cube,
                    new Vector3(-0.06f, -0.08f, -0.06f), new Vector3(0.018f, 0.055f, 0.12f), matArmor)
                    .transform.localRotation = Quaternion.Euler(-25f, 0f, 0f);

                GameObject armR = CreateVisualChild("Arm_Upper_R", rigRoot.transform, PrimitiveType.Capsule,
                    new Vector3(0.35f, 1.20f, 0f), new Vector3(0.14f, 0.24f, 0.14f), matFabric);
                GameObject forearmR = CreateVisualChild("Forearm_R", rigRoot.transform, PrimitiveType.Capsule,
                    new Vector3(0.35f, 0.88f, 0.04f), new Vector3(0.13f, 0.22f, 0.13f), matFabric);
                GameObject bracerR = CreateVisualChild("Bracer_Armor_R", forearmR.transform, PrimitiveType.Cube,
                    new Vector3(0.06f, 0f, 0f), new Vector3(0.06f, 0.26f, 0.15f), matArmor);

                // 3 Bat Blade Fins on Right Forearm
                CreateVisualChild("Bat_Fin_R1", bracerR.transform, PrimitiveType.Cube,
                    new Vector3(0.06f, 0.08f, -0.06f), new Vector3(0.018f, 0.055f, 0.12f), matArmor)
                    .transform.localRotation = Quaternion.Euler(-25f, 0f, 0f);
                CreateVisualChild("Bat_Fin_R2", bracerR.transform, PrimitiveType.Cube,
                    new Vector3(0.06f, 0.0f, -0.06f), new Vector3(0.018f, 0.055f, 0.14f), matArmor)
                    .transform.localRotation = Quaternion.Euler(-25f, 0f, 0f);
                CreateVisualChild("Bat_Fin_R3", bracerR.transform, PrimitiveType.Cube,
                    new Vector3(0.06f, -0.08f, -0.06f), new Vector3(0.018f, 0.055f, 0.12f), matArmor)
                    .transform.localRotation = Quaternion.Euler(-25f, 0f, 0f);

                // Tactical Gloves
                CreateVisualChild("Glove_L", forearmL.transform, PrimitiveType.Cube, new Vector3(0f, -0.22f, 0f), new Vector3(0.11f, 0.13f, 0.09f), matArmor);
                CreateVisualChild("Glove_R", forearmR.transform, PrimitiveType.Cube, new Vector3(0f, -0.22f, 0f), new Vector3(0.11f, 0.13f, 0.09f), matArmor);

                // --- Legs & Combat Boots ---
                GameObject thighL = CreateVisualChild("Thigh_L", rigRoot.transform, PrimitiveType.Capsule,
                    new Vector3(-0.16f, 0.62f, 0f), new Vector3(0.16f, 0.26f, 0.16f), matFabric);
                GameObject calfL = CreateVisualChild("Calf_L", rigRoot.transform, PrimitiveType.Capsule,
                    new Vector3(-0.16f, 0.28f, 0f), new Vector3(0.15f, 0.24f, 0.15f), matFabric);
                CreateVisualChild("KneeGuard_L", calfL.transform, PrimitiveType.Cube, new Vector3(0f, 0.12f, 0.08f), new Vector3(0.14f, 0.10f, 0.05f), matArmor);
                CreateVisualChild("CombatBoot_L", calfL.transform, PrimitiveType.Cube, new Vector3(0f, -0.24f, 0.05f), new Vector3(0.15f, 0.14f, 0.26f), matArmor);

                GameObject thighR = CreateVisualChild("Thigh_R", rigRoot.transform, PrimitiveType.Capsule,
                    new Vector3(0.16f, 0.62f, 0f), new Vector3(0.16f, 0.26f, 0.16f), matFabric);
                GameObject calfR = CreateVisualChild("Calf_R", rigRoot.transform, PrimitiveType.Capsule,
                    new Vector3(0.16f, 0.28f, 0f), new Vector3(0.15f, 0.24f, 0.15f), matFabric);
                CreateVisualChild("KneeGuard_R", calfR.transform, PrimitiveType.Cube, new Vector3(0f, 0.12f, 0.08f), new Vector3(0.14f, 0.10f, 0.05f), matArmor);
                CreateVisualChild("CombatBoot_R", calfR.transform, PrimitiveType.Cube, new Vector3(0f, -0.24f, 0.05f), new Vector3(0.15f, 0.14f, 0.26f), matArmor);

                // --- Full Batman Cowl with Sculpted Brow & Pointed Ears ---
                GameObject cowlHead = CreateVisualChild("Cowl_Head", rigRoot.transform, PrimitiveType.Cube,
                    new Vector3(0f, 1.62f, 0.02f), new Vector3(0.26f, 0.28f, 0.26f), matArmor);

                // Sleek Sharp Batman Cowl Ears (Pointed, angled backward)
                GameObject earL = CreateVisualChild("Cowl_Ear_L", cowlHead.transform, PrimitiveType.Cube,
                    new Vector3(-0.09f, 0.24f, -0.04f), new Vector3(0.042f, 0.28f, 0.048f), matArmor);
                earL.transform.localRotation = Quaternion.Euler(14f, -4f, 16f);

                GameObject earR = CreateVisualChild("Cowl_Ear_R", cowlHead.transform, PrimitiveType.Cube,
                    new Vector3(0.09f, 0.24f, -0.04f), new Vector3(0.042f, 0.28f, 0.048f), matArmor);
                earR.transform.localRotation = Quaternion.Euler(14f, 4f, -16f);

                // Nose Bridge & Brow Guard
                CreateVisualChild("Cowl_NoseBridge", cowlHead.transform, PrimitiveType.Cube,
                    new Vector3(0f, 0.02f, 0.145f), new Vector3(0.045f, 0.09f, 0.035f), matArmor);

                // Jaw / Chin Guard
                CreateVisualChild("Cowl_ChinGuard", cowlHead.transform, PrimitiveType.Cube,
                    new Vector3(0f, -0.12f, 0.09f), new Vector3(0.18f, 0.10f, 0.08f), matArmor);

                // Angular Emissive White Eye Lenses
                GameObject eyeL = CreateVisualChild("Cowl_EyeLens_L", cowlHead.transform, PrimitiveType.Cube,
                    new Vector3(-0.065f, 0.02f, 0.132f), new Vector3(0.065f, 0.026f, 0.015f), matEyes);
                eyeL.transform.localRotation = Quaternion.Euler(0f, 0f, -12f); // Sharp stylized downward-slant

                GameObject eyeR = CreateVisualChild("Cowl_EyeLens_R", cowlHead.transform, PrimitiveType.Cube,
                    new Vector3(0.065f, 0.02f, 0.132f), new Vector3(0.065f, 0.026f, 0.015f), matEyes);
                eyeR.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);

                // --- 4-Segment Tactical Bone-Chain Cape with CapeSway Physics ---
                BuildDynamicCape(rigRoot.transform, matCape);

                // --- Faint Warm-Cyan Rim Light (Follows Player for Silhouette Separation) ---
                GameObject rimLightObj = new GameObject("Player_RimLight");
                rimLightObj.transform.SetParent(playerObj.transform, false);
                rimLightObj.transform.localPosition = new Vector3(0f, 1.85f, -1.5f);
                rimLightObj.transform.localRotation = Quaternion.Euler(38f, 0f, 0f);

                var rimLight = rimLightObj.AddComponent<Light>();
                rimLight.type = LightType.Spot;
                rimLight.color = new Color(0.28f, 0.88f, 0.95f); // Warm-cyan / vibrant stealth teal
                rimLight.intensity = 0.45f;
                rimLight.range = 4.5f;
                rimLight.spotAngle = 68f;
                rimLight.innerSpotAngle = 35f;
                rimLight.shadows = LightShadows.None;

                // --- Passive Cowl Sonar / Visor Ambient Light (Allows close-range vision without pitch black blindness) ---
                GameObject sonarLightObj = new GameObject("Player_CowlSonarLight");
                sonarLightObj.transform.SetParent(playerObj.transform, false);
                sonarLightObj.transform.localPosition = new Vector3(0f, 1.1f, 0.35f);
                var sonarLight = sonarLightObj.AddComponent<Light>();
                sonarLight.type = LightType.Point;
                sonarLight.color = new Color(0.40f, 0.70f, 0.92f); // Dark subtle cowl blue-cyan
                sonarLight.intensity = 0.55f;
                sonarLight.range = 9.0f;
                sonarLight.shadows = LightShadows.None;

                // Ensure all created children are set to Ignore Raycast layer (Layer 2)
                SetLayerRecursively(rigRoot, 2);
                SetLayerRecursively(rimLightObj, 2);
                SetLayerRecursively(sonarLightObj, 2);
            }

            // 8. ThirdPersonCamera Follow Tuning & URP Post-Processing Activation
            GameObject camObj = GameObject.FindWithTag("MainCamera");
            if (camObj != null)
            {
                var uacd = camObj.GetComponent<UniversalAdditionalCameraData>();
                if (uacd == null) uacd = camObj.AddComponent<UniversalAdditionalCameraData>();
                uacd.renderPostProcessing = true;
                uacd.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                EditorUtility.SetDirty(uacd);

                var camFollow = camObj.GetComponent<ThirdPersonCameraFollow>();
                if (camFollow != null)
                {
                    var offsetField = typeof(ThirdPersonCameraFollow).GetField("targetOffset", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    offsetField?.SetValue(camFollow, new Vector3(0.25f, 1.35f, 0f));

                    var distField = typeof(ThirdPersonCameraFollow).GetField("defaultDistance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    distField?.SetValue(camFollow, 3.5f);
                }
            }

            // 9. Transform Actual Security Guards into Eerie Spectral Ghosts (Skip Waypoint folders!)
            GameObject guardsParent = GameObject.Find("--- ARMED_GUARDS ---");
            if (guardsParent != null)
            {
                foreach (Transform child in guardsParent.transform)
                {
                    if (child.GetComponent<GuardAI>() != null)
                    {
                        if (child.GetComponent<GhostVisuals>() == null)
                        {
                            child.gameObject.AddComponent<GhostVisuals>();
                        }
                    }
                    else
                    {
                        var strayGhost = child.GetComponent<GhostVisuals>();
                        if (strayGhost != null) Object.DestroyImmediate(strayGhost);
                    }
                }
            }

            // 10. Objective Waypoint Tracker on HUD Canvas (Makes mission easy to navigate)
            GameObject canvasObj = GameObject.Find("Canvas_NightWardenHUD");
            if (canvasObj != null)
            {
                var tracker = canvasObj.GetComponent<ObjectiveWaypointTracker>();
                if (tracker == null) canvasObj.AddComponent<ObjectiveWaypointTracker>();
            }

            // 11. Rain Particles (Following Main Camera) & Ground Splashes
            SetupAtmosphericRainAndSplashes();
        }

        private static GameObject CreateVisualChild(string name, Transform parent, PrimitiveType primType, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject obj = GameObject.CreatePrimitive(primType);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = localScale;
            Object.DestroyImmediate(obj.GetComponent<Collider>());
            if (mat != null) obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return obj;
        }

        private static void BuildDynamicCape(Transform visualRigParent, Material capeMat)
        {
            GameObject capeRoot = new GameObject("Vigilante_Cape");
            capeRoot.transform.SetParent(visualRigParent, false);
            capeRoot.transform.localPosition = new Vector3(0f, 1.42f, -0.16f); // Upper back / shoulder line

            var sway = capeRoot.AddComponent<CapeSway>();

            List<Transform> segments = new List<Transform>();
            Transform currentParent = capeRoot.transform;

            // 4 Segment bone-chain ending at mid-calf (total drop ~1.15m)
            float[] segmentLengths = new float[] { 0.28f, 0.30f, 0.30f, 0.26f };
            float[] widths = new float[] { 0.54f, 0.64f, 0.74f, 0.82f }; // Flare slightly outward toward calf

            for (int i = 0; i < 4; i++)
            {
                GameObject segObj = new GameObject($"Cape_Segment_{i}");
                segObj.transform.SetParent(currentParent, false);
                segObj.transform.localPosition = (i == 0) ? Vector3.zero : new Vector3(0f, -segmentLengths[i - 1], 0f);

                // Visual mesh for this segment
                GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                visual.name = $"Visual_Mesh_{i}";
                visual.transform.SetParent(segObj.transform, false);
                visual.transform.localPosition = new Vector3(0f, -segmentLengths[i] * 0.5f, -0.005f);
                visual.transform.localScale = new Vector3(widths[i], segmentLengths[i], 0.015f); // Thin double-sided sheet
                Object.DestroyImmediate(visual.GetComponent<Collider>());
                visual.GetComponent<MeshRenderer>().sharedMaterial = capeMat;

                segments.Add(segObj.transform);
                currentParent = segObj.transform;
            }

            // Add 5 Scalloped Bat-Wing Points at Cape Hem
            Transform lastSeg = segments[segments.Count - 1];
            float[] batPointX = new float[] { -0.34f, -0.17f, 0f, 0.17f, 0.34f };
            for (int p = 0; p < batPointX.Length; p++)
            {
                GameObject point = GameObject.CreatePrimitive(PrimitiveType.Cube);
                point.name = $"Bat_CapePoint_{p}";
                point.transform.SetParent(lastSeg, false);
                point.transform.localPosition = new Vector3(batPointX[p], -segmentLengths[3] - 0.04f, 0f);
                point.transform.localRotation = Quaternion.Euler(0f, 0f, (p % 2 == 0) ? 22f : -22f);
                point.transform.localScale = new Vector3(0.08f, 0.10f, 0.015f);
                Object.DestroyImmediate(point.GetComponent<Collider>());
                point.GetComponent<MeshRenderer>().sharedMaterial = capeMat;
            }

            sway.SetCapeSegments(segments);
        }

        private static void SetupAtmosphericRainAndSplashes()
        {
            // Clean old rain systems
            GameObject oldRain = GameObject.Find("Environment_RainSystem");
            if (oldRain != null) Object.DestroyImmediate(oldRain);

            GameObject envParent = GameObject.Find("--- DISTRICT_ENVIRONMENT ---");
            GameObject rainObj = GameObject.Find("Camera_RainSystem");
            if (rainObj == null)
            {
                rainObj = new GameObject("Camera_RainSystem");
            }

            // Place in world space under District Environment (not camera-pitched) with RainFollowCamera
            if (envParent != null) rainObj.transform.SetParent(envParent.transform, true);
            else rainObj.transform.SetParent(null, true);

            rainObj.transform.position = new Vector3(0f, 14f, -34f);
            rainObj.transform.rotation = Quaternion.Euler(84f, 12f, 0f);

            if (rainObj.GetComponent<RainFollowCamera>() == null)
            {
                rainObj.AddComponent<RainFollowCamera>();
            }

            var ps = rainObj.GetComponent<ParticleSystem>();
            if (ps == null) ps = rainObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            // Soft muted nudish-magenta rain gradient
            Color nudeMagentaLight = new Color(0.87f, 0.54f, 0.68f, 0.54f); // Dusty rose-nude blush
            Color nudeMagentaDeep  = new Color(0.75f, 0.42f, 0.58f, 0.40f); // Moody mauve-magenta

            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.maxParticles = 3000;
            main.startSpeed = 24f;
            main.startLifetime = 0.85f;
            main.startSize = 0.036f;
            main.startColor = new ParticleSystem.MinMaxGradient(nudeMagentaLight, nudeMagentaDeep);
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 1600;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(32f, 28f, 1f);

            var psr = rainObj.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Stretch;
            psr.lengthScale = 2.4f;
            psr.velocityScale = 0.045f;
            Material matRainDrop = AssetDatabase.LoadAssetAtPath<Material>(Path.Combine(MaterialsPath, "Mat_RainDrop_NudishMagenta.mat"));
            if (matRainDrop != null) psr.sharedMaterial = matRainDrop;
            SetLayerRecursively(rainObj, 2); // Ignore Raycast
            ps.Play();

            // Ground Rain Splashes (Parented to Player to restrict performance cost to immediate vicinity)
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null)
            {
                GameObject splashObj = GameObject.Find("Player_GroundRainSplashes");
                if (splashObj == null)
                {
                    splashObj = new GameObject("Player_GroundRainSplashes");
                    splashObj.transform.SetParent(playerObj.transform, false);
                }
                splashObj.transform.localPosition = new Vector3(0f, 0.03f, 0f);

                var splashPS = splashObj.GetComponent<ParticleSystem>();
                if (splashPS == null) splashPS = splashObj.AddComponent<ParticleSystem>();
                splashPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var spMain = splashPS.main;
                spMain.playOnAwake = true;
                spMain.loop = true;
                spMain.maxParticles = 140; // Lightweight for Apple Silicon
                spMain.startSpeed = 1.15f;
                spMain.startLifetime = 0.20f;
                spMain.startSize = 0.14f;
                spMain.startColor = new Color(0.86f, 0.54f, 0.68f, 0.44f); // Matching nudish-magenta droplet splash
                spMain.simulationSpace = ParticleSystemSimulationSpace.World;

                var spColorOverLife = splashPS.colorOverLifetime;
                spColorOverLife.enabled = true;
                Gradient spGrad = new Gradient();
                spGrad.SetKeys(
                    new[] { new GradientColorKey(new Color(0.88f, 0.56f, 0.70f), 0f), new GradientColorKey(new Color(0.74f, 0.42f, 0.58f), 1f) },
                    new[] { new GradientAlphaKey(0.45f, 0f), new GradientAlphaKey(0f, 1f) }
                );
                spColorOverLife.color = spGrad;

                var spEmission = splashPS.emission;
                spEmission.rateOverTime = 70;

                var spShape = splashPS.shape;
                spShape.shapeType = ParticleSystemShapeType.Circle;
                spShape.radius = 7.5f; // Localized around player

                var spRenderer = splashObj.GetComponent<ParticleSystemRenderer>();
                spRenderer.renderMode = ParticleSystemRenderMode.Billboard;
                Material matSplash = AssetDatabase.LoadAssetAtPath<Material>(Path.Combine(MaterialsPath, "Mat_RainSplash_NudishMagenta.mat"));
                if (matSplash != null) spRenderer.sharedMaterial = matSplash;

                SetLayerRecursively(splashObj, 2); // Ignore Raycast
                splashPS.Play();
            }
        }

        private static void SetLayerRecursively(GameObject obj, int layer)
        {
            if (obj == null) return;
            obj.layer = layer;
            foreach (Transform child in obj.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }

        public static void SetupOminousSoundtrack()
        {
            GameObject audioObj = GameObject.Find("[Audio_Soundtrack]");
            if (audioObj == null)
            {
                audioObj = new GameObject("[Audio_Soundtrack]");
            }

            var manager = audioObj.GetComponent<OminousSoundtrackManager>();
            if (manager == null) manager = audioObj.AddComponent<OminousSoundtrackManager>();

            string clipPath = "Assets/Resources/Audio/Nirvana_Something_In_The_Way_Instrumental.wav";
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
            if (clip != null)
            {
                var so = new SerializedObject(manager);
                var prop = so.FindProperty("ambientMusicClip");
                if (prop != null)
                {
                    prop.objectReferenceValue = clip;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                manager.SetAudioClip(clip);
                EditorUtility.SetDirty(manager);
            }
            Debug.Log("<color=#34d399><b>[Night Warden]</b> Configured Nirvana - Something In The Way (Instrumental) soundtrack!</color>");
        }
    }
}
#endif
