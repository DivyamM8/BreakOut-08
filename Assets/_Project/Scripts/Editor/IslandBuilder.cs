using System.Collections.Generic;
using System.IO;
using BreakOut08.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Phase 5 exterior tools, both driven by IslandConfig:
    /// - Build Island: shapes the island terrain around the building (holes under the above-ground floors,
    ///   ground at G1 level, the G4 plateau to the north, cliffs to the sea), paints it, and places the ocean.
    /// - Apply Night Setup: moonlight, night sky, fog, ambient light and the night post-processing profile.
    /// Generated objects live under the "Environment" root. Materials, terrain layers and the volume profile are only
    /// created when missing, so hand edits to them are kept.
    /// </summary>
    public static class IslandBuilder
    {
        private const string ConfigPath = "Assets/_Project/Config/IslandConfig.asset";
        private const string TerrainFolder = "Assets/_Project/Art/Terrain";
        private const string TerrainDataPath = TerrainFolder + "/IslandTerrainData.asset";
        private const string MaterialFolder = "Assets/_Project/Materials/Environment";
        private const string VolumeProfilePath = "Assets/_Project/Config/Rendering/NightVolumeProfile.asset";
        private const string EnvironmentRootName = "Environment";
        private const string TerrainName = "Island";
        private const string OceanName = "Ocean";
        private const string MoonlightName = "Moonlight";
        private const float PlateauBuildingSideSlope = 2f;
        private const int LayerTextureSize = 128;

        private enum SplatLayer { Rock, Grass, Dirt }

        private sealed class Footprint
        {
            public Rect Building;
            public readonly HashSet<Vector2Int> AboveGroundCells = new HashSet<Vector2Int>();
            public float CellSize;
            public Vector2 Origin;

            public bool CoversAboveGround(Vector2 point)
            {
                var cell = new Vector2Int(Mathf.FloorToInt((point.x - Origin.x) / CellSize), Mathf.FloorToInt((point.y - Origin.y) / CellSize));
                return AboveGroundCells.Contains(cell);
            }
        }

        // ---------------------------------------------------------------- Build Island

        [MenuItem("BreakOut08/Phase 5/Build Island")]
        private static void BuildIsland()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[IslandBuilder] Save the open scene first.");
                return;
            }

            IslandConfig config = GetOrCreateConfig();
            BuildingConfig building = ArchitectureKitBuilder.GetOrCreateConfig();
            Footprint footprint = ReadFootprint(building, config);
            if (footprint == null)
                return;

            Transform environment = BuildingBuilder.GetOrCreateRoot(scene, EnvironmentRootName);
            Transform oldTerrain = environment.Find(TerrainName);
            if (oldTerrain != null)
            {
                if (!EditorUtility.DisplayDialog("Build Island",
                        "Rebuilding replaces the island terrain, including any hand sculpting or painting. Continue?", "Rebuild", "Cancel"))
                    return;
                Object.DestroyImmediate(oldTerrain.gameObject);
            }

            float groundY = building.BuildingOrigin.y + config.GroundFloorIndex * building.FloorHeight - config.GroundBelowFloor;
            float plateauY = building.BuildingOrigin.y + config.PlateauFloorIndex * building.FloorHeight - config.GroundBelowFloor;
            Vector2 centre = footprint.Building.center + config.IslandCentreOffset;
            Vector3 terrainPosition = new Vector3(Mathf.Round(centre.x - config.TerrainSize * 0.5f), config.TerrainBaseHeight,
                Mathf.Round(centre.y - config.TerrainSize * 0.5f));

            TerrainData data = CreateTerrainData(config, footprint, terrainPosition, centre, groundY, plateauY);
            GameObject terrainObject = Terrain.CreateTerrainGameObject(data);
            terrainObject.name = TerrainName;
            terrainObject.transform.SetParent(environment, false);
            terrainObject.transform.position = terrainPosition;
            var terrain = terrainObject.GetComponent<Terrain>();
            terrain.heightmapPixelError = 4f;
            terrain.basemapDistance = 400f;
            terrain.drawInstanced = true;

            BuildOcean(environment, config, centre);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[IslandBuilder] Built the island ({config.TerrainSize} m terrain, ground at y = {groundY:0.00}, " +
                      $"G4 plateau at y = {plateauY:0.00}, sea at y = {config.SeaLevel:0.0}) into {scene.path}.");
        }

        private static Footprint ReadFootprint(BuildingConfig building, IslandConfig config)
        {
            var errors = new List<string>();
            var footprint = new Footprint
            {
                CellSize = building.CellSize,
                Origin = new Vector2(building.BuildingOrigin.x, building.BuildingOrigin.z),
            };

            int width = 0;
            int depth = 0;
            for (int i = 0; i < building.Floors.Count; i++)
            {
                FloorLayout layout = building.Floors[i];
                if (layout == null || layout.LayoutText == null)
                    continue;
                FloorGrid grid = FloorLayoutParser.Parse(layout.LayoutText.text, layout.LayoutText.name, errors);
                if (grid == null)
                    continue;
                width = Mathf.Max(width, grid.Width);
                depth = Mathf.Max(depth, grid.Depth);
                if (i < config.GroundFloorIndex)
                    continue;
                for (int z = 0; z < grid.Depth; z++)
                    for (int x = 0; x < grid.Width; x++)
                        if (grid.IsInside(x, z))
                            footprint.AboveGroundCells.Add(new Vector2Int(x, z));
            }

            if (errors.Count > 0 || width == 0)
            {
                foreach (string error in errors)
                    Debug.LogError($"[IslandBuilder] {error}");
                Debug.LogError("[IslandBuilder] Could not read the building footprint from BuildingConfig's floors. Fix the layouts first.");
                return null;
            }

            footprint.Building = new Rect(footprint.Origin, new Vector2(width * building.CellSize, depth * building.CellSize));
            return footprint;
        }

        private static TerrainData CreateTerrainData(IslandConfig config, Footprint footprint, Vector3 position, Vector2 centre, float groundY, float plateauY)
        {
            int size = config.TerrainSize;
            int resolution = size + 1;
            var data = new TerrainData
            {
                heightmapResolution = resolution,
                alphamapResolution = Mathf.ClosestPowerOfTwo(size),
                baseMapResolution = 512,
            };
            data.size = new Vector3(size, config.TerrainHeightRange, size);

            float bottom = config.TerrainBaseHeight;
            float top = bottom + config.TerrainHeightRange;
            var heights = new float[resolution, resolution];
            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    var point = new Vector2(position.x + x, position.z + z);
                    heights[z, x] = Mathf.InverseLerp(bottom, top, HeightAt(point, config, footprint, centre, groundY, plateauY));
                }
            }
            data.SetHeights(0, 0, heights);

            // Holes under every cell with a floor at or above ground level, so the terrain never shows inside the building.
            var surface = new bool[size, size];
            int holeCount = 0;
            for (int z = 0; z < size; z++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool hole = footprint.CoversAboveGround(new Vector2(position.x + x + 0.5f, position.z + z + 0.5f));
                    surface[z, x] = !hole;
                    if (hole)
                        holeCount++;
                }
            }
            data.SetHoles(0, 0, surface);

            data.terrainLayers = new[]
            {
                GetOrCreateLayer("Rock", new Color(0.22f, 0.22f, 0.23f), 8f),
                GetOrCreateLayer("Grass", new Color(0.13f, 0.17f, 0.11f), 6f),
                GetOrCreateLayer("Dirt", new Color(0.21f, 0.18f, 0.14f), 5f),
            };
            PaintLayers(data, config, footprint, position);

            BlockoutGeometry.EnsureFolder(TerrainFolder);
            if (AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainDataPath) != null)
                AssetDatabase.DeleteAsset(TerrainDataPath);
            AssetDatabase.CreateAsset(data, TerrainDataPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[IslandBuilder] Terrain data saved to {TerrainDataPath} ({holeCount} hole samples under the building).");
            return data;
        }

        /// <summary>World Y of the island surface at a point.</summary>
        private static float HeightAt(Vector2 point, IslandConfig config, Footprint footprint, Vector2 centre, float groundY, float plateauY)
        {
            Rect building = footprint.Building;

            // Flat ground around the building, rolling hills further out.
            float hillWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(config.PadMargin, config.PadMargin + 40f, DistanceToRect(building, point)));
            float hills = (Mathf.PerlinNoise(point.x * 0.02f + 31.7f, point.y * 0.02f + 12.3f) - 0.35f) * 2f * config.HillHeight;
            float land = groundY + hills * hillWeight;

            // G4 plateau north of the building: steep drop on the building side, gentler slopes elsewhere.
            var plateau = new Rect(building.xMin - config.PlateauSideMargin, building.yMax + config.PlateauGap,
                building.width + 2f * config.PlateauSideMargin, config.PlateauDepth);
            float outsideX = Mathf.Max(plateau.xMin - point.x, 0f, point.x - plateau.xMax) / config.PlateauSlopeWidth;
            float outsideNorth = Mathf.Max(point.y - plateau.yMax, 0f) / config.PlateauSlopeWidth;
            float outsideSouth = Mathf.Max(plateau.yMin - point.y, 0f) / PlateauBuildingSideSlope;
            float plateauDistance = Mathf.Sqrt(outsideX * outsideX + outsideNorth * outsideNorth + outsideSouth * outsideSouth);
            land = Mathf.Lerp(land, plateauY, 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(plateauDistance)));

            // Coastline: an ellipse with a wobbly edge, then cliffs down to the sea and the seabed beyond.
            float nx = (point.x - centre.x) / config.IslandRadiusX;
            float nz = (point.y - centre.y) / config.IslandRadiusZ;
            float radius = Mathf.Sqrt(nx * nx + nz * nz);
            radius *= 1f + (Mathf.PerlinNoise(point.x * 0.012f + 7.1f, point.y * 0.012f + 3.3f) - 0.5f) * 2f * config.CoastNoise;
            float cliffStart = 1f - config.CliffWidth / Mathf.Min(config.IslandRadiusX, config.IslandRadiusZ);
            float shoreline = config.SeaLevel - 1.5f;

            float height;
            if (radius <= cliffStart)
                height = land;
            else if (radius <= 1f)
                height = Mathf.Lerp(land, shoreline, Mathf.Pow(Mathf.SmoothStep(0f, 1f, (radius - cliffStart) / (1f - cliffStart)), 0.6f));
            else
                height = Mathf.Lerp(shoreline, config.SeabedLevel, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((radius - 1f) / 0.25f)));

            return Mathf.Clamp(height, config.TerrainBaseHeight, config.TerrainBaseHeight + config.TerrainHeightRange);
        }

        private static void PaintLayers(TerrainData data, IslandConfig config, Footprint footprint, Vector3 position)
        {
            int resolution = data.alphamapResolution;
            int layerCount = data.terrainLayers.Length;
            float size = data.size.x;
            var maps = new float[resolution, resolution, layerCount];
            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float u = (x + 0.5f) / resolution;
                    float v = (z + 0.5f) / resolution;
                    float steepness = data.GetSteepness(u, v);
                    float height = data.GetInterpolatedHeight(u, v) + position.y;
                    var point = new Vector2(position.x + u * size, position.z + v * size);

                    float rock = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(28f, 40f, steepness));
                    float shore = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(config.SeaLevel + 1f, config.SeaLevel + 6f, height));
                    float yard = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(config.PadMargin * 0.4f, config.PadMargin, DistanceToRect(footprint.Building, point)));
                    float dirt = Mathf.Max(shore, yard * 0.85f) * (1f - rock);
                    float grass = Mathf.Max(0f, 1f - rock - dirt);

                    maps[z, x, (int)SplatLayer.Rock] = rock;
                    maps[z, x, (int)SplatLayer.Grass] = grass;
                    maps[z, x, (int)SplatLayer.Dirt] = dirt;
                }
            }
            data.SetAlphamaps(0, 0, maps);
        }

        /// <summary>Loads a terrain layer, or creates it with a generated, seamless placeholder texture.</summary>
        private static TerrainLayer GetOrCreateLayer(string layerName, Color color, float tileSize)
        {
            string layerPath = $"{TerrainFolder}/Layer_{layerName}.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
            if (layer != null)
                return layer;

            string texturePath = $"{TerrainFolder}/Textures/Placeholder_{layerName}.png";
            BlockoutGeometry.EnsureFolder($"{TerrainFolder}/Textures");
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath) == null)
            {
                File.WriteAllBytes(texturePath, CreatePlaceholderTexture(color, StableSeed(layerName)).EncodeToPNG());
                AssetDatabase.ImportAsset(texturePath);
            }

            layer = new TerrainLayer
            {
                diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath),
                tileSize = new Vector2(tileSize, tileSize),
            };
            AssetDatabase.CreateAsset(layer, layerPath);
            return layer;
        }

        /// <summary>A tileable noisy texture: integer-frequency waves wrap at the edges, plus per-pixel grain.</summary>
        private static Texture2D CreatePlaceholderTexture(Color color, int seed)
        {
            var random = new System.Random(seed);
            const int waveCount = 6;
            var frequencies = new Vector2[waveCount];
            var phases = new float[waveCount];
            for (int i = 0; i < waveCount; i++)
            {
                frequencies[i] = new Vector2(random.Next(1, 7), random.Next(1, 7)) * (i % 2 == 0 ? 1 : -1);
                phases[i] = (float)random.NextDouble() * Mathf.PI * 2f;
            }

            var texture = new Texture2D(LayerTextureSize, LayerTextureSize, TextureFormat.RGBA32, false);
            for (int y = 0; y < LayerTextureSize; y++)
            {
                for (int x = 0; x < LayerTextureSize; x++)
                {
                    var uv = new Vector2((float)x / LayerTextureSize, (float)y / LayerTextureSize);
                    float noise = 0f;
                    for (int i = 0; i < waveCount; i++)
                        noise += Mathf.Sin(2f * Mathf.PI * Vector2.Dot(frequencies[i], uv) + phases[i]) / (i + 1);
                    float grain = (float)random.NextDouble() - 0.5f;
                    float shade = 1f + noise * 0.12f + grain * 0.18f;
                    texture.SetPixel(x, y, new Color(color.r * shade, color.g * shade, color.b * shade, 1f));
                }
            }
            texture.Apply();
            return texture;
        }

        /// <summary>Replaces only the ocean (keeps the terrain and any hand sculpting).</summary>
        [MenuItem("BreakOut08/Phase 5/Rebuild Ocean")]
        private static void RebuildOcean()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[IslandBuilder] Save the open scene first.");
                return;
            }

            IslandConfig config = GetOrCreateConfig();
            Footprint footprint = ReadFootprint(ArchitectureKitBuilder.GetOrCreateConfig(), config);
            if (footprint == null)
                return;

            Transform environment = BuildingBuilder.GetOrCreateRoot(scene, EnvironmentRootName);
            BuildOcean(environment, config, footprint.Building.center + config.IslandCentreOffset);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[IslandBuilder] Rebuilt the ocean in {scene.path}.");
        }

        /// <summary>
        /// The ocean: an OceanSurface (generated mesh, dense near the island so the shader can form waves) with the
        /// Ocean material, centred on the island at sea level.
        /// </summary>
        private static void BuildOcean(Transform environment, IslandConfig config, Vector2 centre)
        {
            Transform oldOcean = environment.Find(OceanName);
            if (oldOcean != null)
                Object.DestroyImmediate(oldOcean.gameObject);

            var ocean = new GameObject(OceanName, typeof(MeshFilter), typeof(MeshRenderer));
            ocean.transform.SetParent(environment, false);
            ocean.transform.position = new Vector3(centre.x, config.SeaLevel, centre.y);
            var renderer = ocean.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = GetOrCreateShaderMaterial("Ocean", "BreakOut08/Ocean");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            // Not static: the mesh is generated when the scene loads, after static batching would run.
            ocean.AddComponent<OceanSurface>();
        }

        // ---------------------------------------------------------------- Apply Night Setup

        [MenuItem("BreakOut08/Phase 5/Apply Night Setup")]
        private static void ApplyNightSetup()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[IslandBuilder] Save the open scene first.");
                return;
            }

            IslandConfig config = GetOrCreateConfig();

            Light moon = FindDirectionalLight(scene);
            if (moon == null)
            {
                moon = new GameObject(MoonlightName).AddComponent<Light>();
                moon.type = LightType.Directional;
            }
            moon.gameObject.name = MoonlightName;
            moon.transform.rotation = Quaternion.Euler(config.MoonRotation);
            moon.color = config.MoonColor;
            moon.intensity = config.MoonIntensity;
            moon.shadows = LightShadows.Soft;
            RenderSettings.sun = moon;

            // The night sky draws the moon in the moonlight's direction; its horizon matches the fog.
            Material sky = GetOrCreateShaderMaterial("NightSky", "BreakOut08/NightSky");
            sky.SetColor("_HorizonColor", config.FogColor);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = config.FogColor;
            RenderSettings.fogDensity = config.FogDensity;

            // Replaces the temporary flat test light from Phase 3; the interior is lit by ceiling lamps.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = config.AmbientSky;
            RenderSettings.ambientEquatorColor = config.AmbientEquator;
            RenderSettings.ambientGroundColor = config.AmbientGround;
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.5f;
            DynamicGI.UpdateEnvironment();

            Volume volume = FindVolume(scene);
            if (volume == null)
            {
                volume = new GameObject("Global Volume").AddComponent<Volume>();
                volume.isGlobal = true;
            }
            volume.sharedProfile = GetOrCreateNightProfile();

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[IslandBuilder] Applied the night setup to {scene.path}.");
        }

        private static VolumeProfile GetOrCreateNightProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile != null)
                return profile;

            BlockoutGeometry.EnsureFolder(Path.GetDirectoryName(VolumeProfilePath).Replace('\\', '/'));
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);

            AddOverride<Tonemapping>(profile).mode.Override(TonemappingMode.ACES);
            var bloom = AddOverride<Bloom>(profile);
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.6f);
            var vignette = AddOverride<Vignette>(profile);
            vignette.intensity.Override(0.25f);
            vignette.smoothness.Override(0.45f);
            var colour = AddOverride<ColorAdjustments>(profile);
            colour.postExposure.Override(2f);
            colour.contrast.Override(12f);
            colour.saturation.Override(40f);
            AddOverride<WhiteBalance>(profile).temperature.Override(-12f);

            AssetDatabase.SaveAssets();
            Debug.Log($"[IslandBuilder] Created {VolumeProfilePath}");
            return profile;
        }

        internal static T AddOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T component = profile.Add<T>();
            component.name = typeof(T).Name;
            component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        // ---------------------------------------------------------------- Helpers

        private static IslandConfig GetOrCreateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<IslandConfig>(ConfigPath);
            if (config != null)
                return config;

            config = ScriptableObject.CreateInstance<IslandConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[IslandBuilder] Created {ConfigPath}");
            return config;
        }

        private static Material GetOrCreateShaderMaterial(string materialName, string shaderName)
        {
            string path = $"{MaterialFolder}/{materialName}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            BlockoutGeometry.EnsureFolder(MaterialFolder);
            material = new Material(Shader.Find(shaderName));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Light FindDirectionalLight(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Light light in root.GetComponentsInChildren<Light>(true))
                {
                    if (light.type == LightType.Directional)
                        return light;
                }
            }
            return null;
        }

        private static Volume FindVolume(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Volume volume = root.GetComponentInChildren<Volume>(true);
                if (volume != null && volume.isGlobal)
                    return volume;
            }
            return null;
        }

        private static int StableSeed(string text)
        {
            int seed = 17;
            foreach (char character in text)
                seed = seed * 31 + character;
            return seed;
        }

        private static float DistanceToRect(Rect rect, Vector2 point)
        {
            float dx = Mathf.Max(rect.xMin - point.x, 0f, point.x - rect.xMax);
            float dy = Mathf.Max(rect.yMin - point.y, 0f, point.y - rect.yMax);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }
    }
}
