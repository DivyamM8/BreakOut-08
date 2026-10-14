using System.IO;
using BreakOut08.Environment;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Phase 11 one-click setup (BreakOut08 > Phase 11 > Apply Prison Look), run with Main open:
    /// generates tileable prison textures (painted two-tone walls, weathered exterior concrete, jointed floor concrete,
    /// worn steel, hazard stripes) with normal maps from the colours in BuildingConfig, applies them and the colours to
    /// the architecture materials, sets the night look's saturation to 0, then rebuilds the kit and the building.
    /// Re-running it regenerates the textures and resets these materials, so tune colours in BuildingConfig.
    ///
    /// Generated boxes have texture coordinates in metres (BoxMeshLibrary): material tiling is 1 / metres per repeat.
    /// </summary>
    public static class PrisonLookMenu
    {
        private const string TextureFolder = "Assets/_Project/Art/Textures/Prison";
        private const string VolumeProfilePath = "Assets/_Project/Config/Rendering/NightVolumeProfile.asset";

        // Real-world size of one texture repeat (m). Walls repeat every cell horizontally; vertically one repeat covers
        // the whole wall height, so the painted band appears once, at the bottom.
        private const float FloorRepeat = 3f;
        private const float MetalRepeat = 1f;
        private const float HazardRepeat = 0.5f;

        [MenuItem("BreakOut08/Phase 11/Apply Prison Look")]
        private static void Apply()
        {
            BuildingConfig config = ArchitectureKitBuilder.GetOrCreateConfig();
            ArchitectureKitBuilder.EnsureMaterials();
            ApplyMaterials(config);
            ApplyNightSaturation();
            AssetDatabase.SaveAssets();
            Debug.Log("[PrisonLook] Textures and materials applied; night look saturation set to 0.");

            ArchitectureKitBuilder.BuildKit();
            BuildingBuilder.BuildBuilding();
        }

        private static void ApplyMaterials(BuildingConfig config)
        {
            float wallSpan = Mathf.Max(4f, Mathf.Ceil(config.WallHeight));
            float cell = config.CellSize;

            (Texture2D wall, Texture2D wallNormal) = Save("Wall_Interior", 512, 1024, (u, v) => WallInterior(config, u, v * wallSpan), 3f);
            (Texture2D exterior, Texture2D exteriorNormal) = Save("Wall_Exterior", 512, 1024, (u, v) => WallExterior(config, u, v), 3f);
            (Texture2D floor, Texture2D floorNormal) = Save("Floor_Concrete", 512, 512, (u, v) => FloorConcrete(config, u * FloorRepeat, v * FloorRepeat), 4f);
            (Texture2D metal, Texture2D metalNormal) = Save("Metal_Worn", 256, 256, (u, v) => WornMetal(u, v), 1.5f);
            (Texture2D hazard, Texture2D hazardNormal) = Save("Hazard_Stripes", 256, 256, (u, v) => HazardStripes(u, v), 1f);

            var cellTiling = new Vector2(1f / cell, 1f / wallSpan);
            SetSurface(ArchitectureKitBuilder.WallMaterial, wall, wallNormal, cellTiling, Color.white, 0f, 0.14f);
            SetSurface(ArchitectureKitBuilder.ExteriorMaterial, exterior, exteriorNormal, new Vector2(1f / cell, 1f / 4f), Color.white, 0f, 0.06f);
            SetSurface(ArchitectureKitBuilder.FloorMaterial, floor, floorNormal, Vector2.one / FloorRepeat, Color.white, 0f, 0.22f);
            SetSurface(ArchitectureKitBuilder.MetalMaterial, metal, metalNormal, Vector2.one / MetalRepeat, config.SteelColor * 0.75f, 0.7f, 0.42f);
            SetSurface(ArchitectureKitBuilder.DoorMaterial, metal, metalNormal, Vector2.one / MetalRepeat, config.SteelColor, 0.6f, 0.36f);
            SetSurface(ArchitectureKitBuilder.HazardMaterial, hazard, hazardNormal, Vector2.one / HazardRepeat, Color.white, 0f, 0.3f);
            SetSurface(ArchitectureKitBuilder.LinePaintMaterial, null, floorNormal, Vector2.one / FloorRepeat, new Color(0.8f, 0.62f, 0.08f), 0f, 0.3f);
            SetEmission(ArchitectureKitBuilder.LampMaterial, new Color(0.9f, 0.95f, 1f), new Color(2f, 2.3f, 2.7f));
            SetEmission(ArchitectureKitBuilder.BeaconMaterial, new Color(0.6f, 0.02f, 0.01f), new Color(10f, 0.1f, 0.05f));
            SetEmission(ArchitectureKitBuilder.BeaconGlassMaterial, new Color(0.85f, 0.05f, 0.03f, 0.45f), new Color(0.8f, 0.01f, 0.005f));
        }

        private static void ApplyNightSaturation()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null || !profile.TryGet(out ColorAdjustments colour))
            {
                Debug.LogWarning($"[PrisonLook] No colour adjustments in {VolumeProfilePath}; run Phase 5 > Apply Night Setup first.");
                return;
            }
            colour.saturation.Override(0f);
            EditorUtility.SetDirty(colour);
            EditorUtility.SetDirty(profile);
        }

        // ---------------------------------------------------------------- Materials

        private static Material LoadMaterial(string materialName)
        {
            return AssetDatabase.LoadAssetAtPath<Material>($"{ArchitectureKitBuilder.MaterialFolder}/{materialName}.mat");
        }

        private static void SetSurface(string materialName, Texture2D albedo, Texture2D normal, Vector2 tiling, Color color, float metallic, float smoothness)
        {
            Material material = LoadMaterial(materialName);
            if (material == null)
                return;
            material.SetTexture("_BaseMap", albedo);
            material.SetTexture("_MainTex", albedo);
            material.SetTextureScale("_BaseMap", tiling);
            material.SetTextureScale("_MainTex", tiling);
            material.SetColor("_BaseColor", color);
            material.SetColor("_Color", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 1f);
            if (normal != null)
                material.EnableKeyword("_NORMALMAP");
            else
                material.DisableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(material);
        }

        private static void SetEmission(string materialName, Color baseColor, Color emission)
        {
            Material material = LoadMaterial(materialName);
            if (material == null)
                return;
            material.SetColor("_BaseColor", baseColor);
            material.SetColor("_EmissionColor", emission);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(material);
        }

        // ---------------------------------------------------------------- Texture files

        /// <summary>Colour and height (0..1) of one texel, from texture coordinates in 0..1.</summary>
        private delegate (Color colour, float height) Texel(float u, float v);

        /// <summary>Writes a colour PNG and a normal-map PNG (from the height) and imports them.</summary>
        private static (Texture2D, Texture2D) Save(string textureName, int width, int height, Texel texel, float bumpStrength)
        {
            var colours = new Color[width * height];
            var heights = new float[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    (Color colour, float h) = texel((x + 0.5f) / width, (y + 0.5f) / height);
                    colour.a = 1f;
                    colours[y * width + x] = colour;
                    heights[y * width + x] = h;
                }
            }

            var normals = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float left = heights[y * width + (x + width - 1) % width];
                    float right = heights[y * width + (x + 1) % width];
                    float down = heights[(y + height - 1) % height * width + x];
                    float up = heights[(y + 1) % height * width + x];
                    var normal = new Vector3((left - right) * bumpStrength, (down - up) * bumpStrength, 1f).normalized;
                    normals[y * width + x] = new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f, normal.z * 0.5f + 0.5f, 1f);
                }
            }

            BlockoutGeometry.EnsureFolder(TextureFolder);
            Texture2D albedo = WritePng($"{TextureFolder}/{textureName}.png", width, height, colours, false);
            Texture2D normalMap = WritePng($"{TextureFolder}/{textureName}_Normal.png", width, height, normals, true);
            return (albedo, normalMap);
        }

        private static Texture2D WritePng(string path, int width, int height, Color[] pixels, bool isNormalMap)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, isNormalMap);
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), path), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = isNormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !isNormalMap;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---------------------------------------------------------------- Surfaces

        /// <summary>Interior wall: pale painted concrete above a dark painted band with a trim line. y in metres.</summary>
        private static (Color, float) WallInterior(BuildingConfig config, float u, float y)
        {
            float v = y / Mathf.Max(4f, Mathf.Ceil(config.WallHeight));
            float mottle = Fbm(u, v, 3, 4, 4, 11);
            float fine = Fbm(u, v, 48, 64, 3, 12);
            float stains = Smooth(0.62f, 0.8f, Fbm(u, v, 4, 6, 4, 13));
            float band = config.BandHeight;
            const float trim = 0.04f;

            if (y < band - trim)
            {
                // Band: smoother paint, scuffed near the floor, a few chips showing the concrete underneath.
                float chips = Smooth(0.74f, 0.78f, Fbm(u, v, 24, 32, 3, 14));
                float scuff = y < 0.3f ? (1f - y / 0.3f) * Fbm(u, v, 40, 8, 3, 15) * 0.35f : 0f;
                Color paint = config.BandPaintColor * (0.94f + 0.08f * mottle + 0.04f * fine) * (1f - scuff);
                Color concrete = config.WallPaintColor * (0.8f + 0.15f * fine);
                return (Color.Lerp(paint, concrete, chips), 0.6f + 0.05f * fine - 0.35f * chips);
            }
            if (y < band)
                return (config.BandTrimColor * (0.95f + 0.1f * fine), 0.75f);

            float pits = Smooth(0.8f, 0.86f, Fbm(u, v, 96, 128, 2, 16));
            Color wall = config.WallPaintColor * (0.9f + 0.1f * mottle + 0.06f * fine) * (1f - 0.12f * stains) * (1f - 0.3f * pits);
            return (wall, 0.5f + 0.12f * fine + 0.06f * mottle - 0.4f * pits);
        }

        /// <summary>Exterior concrete: weathered, with vertical rain streaks and darker patches.</summary>
        private static (Color, float) WallExterior(BuildingConfig config, float u, float v)
        {
            float mottle = Fbm(u, v, 3, 4, 4, 21);
            float fine = Fbm(u, v, 48, 64, 3, 22);
            float streaks = Smooth(0.5f, 0.85f, Fbm(u, v, 40, 3, 3, 23));
            float patches = Smooth(0.55f, 0.8f, Fbm(u, v, 5, 6, 4, 24));
            float pits = Smooth(0.8f, 0.86f, Fbm(u, v, 96, 128, 2, 25));
            Color colour = config.ExteriorConcreteColor * (0.86f + 0.14f * mottle + 0.08f * fine) * (1f - 0.18f * streaks) * (1f - 0.15f * patches) * (1f - 0.3f * pits);
            return (colour, 0.5f + 0.18f * fine + 0.1f * mottle - 0.45f * pits);
        }

        /// <summary>Floor concrete with joint lines; x and z in metres.</summary>
        private static (Color, float) FloorConcrete(BuildingConfig config, float x, float z)
        {
            float u = x / FloorRepeat;
            float v = z / FloorRepeat;
            float mottle = Fbm(u, v, 4, 4, 4, 31);
            float fine = Fbm(u, v, 64, 64, 3, 32);
            float stains = Smooth(0.6f, 0.82f, Fbm(u, v, 5, 5, 4, 33));
            float spacing = config.FloorJointSpacing;
            float jointX = Mathf.Abs(Mathf.Repeat(x + spacing * 0.5f, spacing) - spacing * 0.5f);
            float jointZ = Mathf.Abs(Mathf.Repeat(z + spacing * 0.5f, spacing) - spacing * 0.5f);
            float joint = 1f - Smooth(0.006f, 0.014f, Mathf.Min(jointX, jointZ));
            Color colour = config.FloorConcreteColor * (0.88f + 0.14f * mottle + 0.08f * fine) * (1f - 0.25f * stains) * (1f - 0.45f * joint);
            return (colour, 0.5f + 0.1f * fine - 0.5f * joint);
        }

        /// <summary>Worn steel (near white; the material colour tints it): brushed streaks, scratches and grime.</summary>
        private static (Color, float) WornMetal(float u, float v)
        {
            float brushed = Fbm(u, v, 4, 96, 3, 41);
            float scratches = Smooth(0.78f, 0.82f, Fbm(u, v, 64, 8, 2, 42));
            float grime = Smooth(0.55f, 0.8f, Fbm(u, v, 3, 3, 4, 43));
            float value = (0.86f + 0.1f * brushed + 0.08f * scratches) * (1f - 0.35f * grime);
            return (new Color(value, value, value), 0.5f + 0.05f * brushed - 0.2f * scratches);
        }

        /// <summary>Diagonal yellow and black stripes, scuffed.</summary>
        private static (Color, float) HazardStripes(float u, float v)
        {
            bool yellow = Mathf.Repeat((u + v) * 2f, 1f) < 0.5f;
            float wear = Smooth(0.62f, 0.72f, Fbm(u, v, 8, 8, 4, 51));
            float fine = Fbm(u, v, 32, 32, 3, 52);
            Color paint = yellow ? new Color(0.85f, 0.64f, 0.05f) : new Color(0.06f, 0.06f, 0.06f);
            Color concrete = new Color(0.36f, 0.36f, 0.37f) * (0.85f + 0.2f * fine);
            return (Color.Lerp(paint * (0.92f + 0.1f * fine), concrete, wear * 0.8f), 0.6f - 0.3f * wear);
        }

        // ---------------------------------------------------------------- Tileable noise

        /// <summary>
        /// Fractal value noise in 0..1 that tiles over u, v in 0..1. The base frequencies (cells across the texture) set
        /// the feature size along each axis; each octave doubles them.
        /// </summary>
        private static float Fbm(float u, float v, int frequencyU, int frequencyV, int octaves, int seed)
        {
            float sum = 0f;
            float amplitude = 1f;
            float total = 0f;
            for (int octave = 0; octave < octaves; octave++)
            {
                int fu = frequencyU << octave;
                int fv = frequencyV << octave;
                sum += ValueNoise(u * fu, v * fv, fu, fv, seed * 31 + octave) * amplitude;
                total += amplitude;
                amplitude *= 0.5f;
            }
            return sum / total;
        }

        private static float ValueNoise(float x, float y, int periodX, int periodY, int seed)
        {
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float fx = x - x0;
            float fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int xa = Wrap(x0, periodX);
            int xb = Wrap(x0 + 1, periodX);
            int ya = Wrap(y0, periodY);
            int yb = Wrap(y0 + 1, periodY);
            float bottom = Mathf.Lerp(Hash(xa, ya, seed), Hash(xb, ya, seed), fx);
            float top = Mathf.Lerp(Hash(xa, yb, seed), Hash(xb, yb, seed), fx);
            return Mathf.Lerp(bottom, top, fy);
        }

        /// <summary>0 below <paramref name="edge0"/>, 1 above <paramref name="edge1"/>, smooth in between (shader smoothstep).</summary>
        private static float Smooth(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static int Wrap(int value, int period)
        {
            int result = value % period;
            return result < 0 ? result + period : result;
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 982451653);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }
    }
}
