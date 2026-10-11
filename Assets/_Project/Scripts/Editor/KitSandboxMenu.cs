using System.Collections.Generic;
using BreakOut08.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Creates the Sandbox_Kit test scene: a three-storey, 4 x 4 cell test building made only from kit prefab
    /// instances, so re-running Build Architecture Kit updates it. An existing scene is never overwritten.
    ///
    /// Plan of every storey (cells are 3 m, x to the right, z up):
    ///   z 6-12: Room B (windows)  | stair core (2 x 2 cells)
    ///   z 3-6 : Room A            | corridor (window at the end)
    ///   z 0-3 : Room A            | closed cell | open cell
    /// </summary>
    public static class KitSandboxMenu
    {
        private const string ScenePath = "Assets/_Project/Scenes/Sandbox_Kit.unity";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string GroundMaterialFolder = "Assets/_Project/Materials/Sandbox";
        private const int StoreyCount = 3;
        private const int CellsX = 4;
        private const int CellsZ = 4;
        private static readonly Vector2Int StairCoreCell = new Vector2Int(2, 2);

        private enum Side { South, North, West, East }

        private readonly struct WallSpec
        {
            public readonly Vector2Int Cell;
            public readonly Side Side;
            public readonly string Piece;

            public WallSpec(int x, int z, Side side, string piece)
            {
                Cell = new Vector2Int(x, z);
                Side = side;
                Piece = piece;
            }
        }

        private static readonly WallSpec[] WallPlan =
        {
            // Exterior.
            new WallSpec(0, 0, Side.South, ArchitectureKitBuilder.WallWindow),
            new WallSpec(1, 0, Side.South, ArchitectureKitBuilder.WallSolid),
            new WallSpec(2, 0, Side.South, ArchitectureKitBuilder.WallSolid),
            new WallSpec(3, 0, Side.South, ArchitectureKitBuilder.WallSolid),
            new WallSpec(0, 3, Side.North, ArchitectureKitBuilder.WallWindow),
            new WallSpec(1, 3, Side.North, ArchitectureKitBuilder.WallWindow),
            new WallSpec(2, 3, Side.North, ArchitectureKitBuilder.WallSolid),
            new WallSpec(3, 3, Side.North, ArchitectureKitBuilder.WallSolid),
            new WallSpec(0, 0, Side.West, ArchitectureKitBuilder.WallSolid),
            new WallSpec(0, 1, Side.West, ArchitectureKitBuilder.WallWindow),
            new WallSpec(0, 2, Side.West, ArchitectureKitBuilder.WallWindow),
            new WallSpec(0, 3, Side.West, ArchitectureKitBuilder.WallWindow),
            new WallSpec(3, 0, Side.East, ArchitectureKitBuilder.WallSolid),
            new WallSpec(3, 1, Side.East, ArchitectureKitBuilder.WallWindow),
            new WallSpec(3, 2, Side.East, ArchitectureKitBuilder.WallSolid),
            new WallSpec(3, 3, Side.East, ArchitectureKitBuilder.WallSolid),

            // Interior: Room A and Room B against the cells, corridor and stair core.
            new WallSpec(1, 0, Side.East, ArchitectureKitBuilder.WallSolid),
            new WallSpec(1, 1, Side.East, ArchitectureKitBuilder.WallDoor),
            new WallSpec(1, 2, Side.East, ArchitectureKitBuilder.WallSolid),
            new WallSpec(1, 3, Side.East, ArchitectureKitBuilder.WallSolid),

            // Cells: dividing wall and barred fronts facing the corridor.
            new WallSpec(2, 0, Side.East, ArchitectureKitBuilder.WallSolid),
            new WallSpec(2, 0, Side.North, ArchitectureKitBuilder.WallCellBars),
            new WallSpec(3, 0, Side.North, ArchitectureKitBuilder.WallCellBarsOpen),

            // Room A to Room B, and corridor to the stair core entry.
            new WallSpec(0, 1, Side.North, ArchitectureKitBuilder.WallDoor),
            new WallSpec(1, 1, Side.North, ArchitectureKitBuilder.WallSolid),
            new WallSpec(2, 1, Side.North, ArchitectureKitBuilder.WallDoor),
            new WallSpec(3, 1, Side.North, ArchitectureKitBuilder.WallSolid),
        };

        [MenuItem("BreakOut08/Phase 2/Build Kit Sandbox")]
        private static void BuildKitSandbox()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                Debug.Log($"[KitSandbox] {ScenePath} already exists; skipped. Delete it to rebuild.");
                return;
            }

            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null)
            {
                Debug.LogError($"[KitSandbox] {PlayerPrefabPath} is missing. Run BreakOut08 > Phase 1 > Build Player and Sandbox first.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (ArchitectureKitBuilder.LoadPiece(ArchitectureKitBuilder.StairCoreTop) == null)
                ArchitectureKitBuilder.BuildKit();
            BuildingConfig config = ArchitectureKitBuilder.GetOrCreateConfig();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetUpLighting();

            Transform building = new GameObject("Building").transform;
            for (int storey = 0; storey < StoreyCount; storey++)
                BuildStorey(building, config, storey);
            BuildRoof(building, config);

            Material ground = BlockoutGeometry.GetOrCreateLitMaterial(GroundMaterialFolder, "Sandbox_Floor", new Color(0.25f, 0.25f, 0.27f));
            float extent = CellsX * config.CellSize;
            BlockoutGeometry.Box(null, "Ground", new Vector3(-30f, -1.35f, -30f), new Vector3(extent + 30f, -0.35f, extent + 30f), ground);

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.SetPositionAndRotation(new Vector3(config.CellSize, 0.05f, config.CellSize * 0.66f), Quaternion.identity);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[KitSandbox] Created {ScenePath}");
        }

        private static void SetUpLighting()
        {
            var lightObject = new GameObject("Directional Light");
            var sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Interiors have no lamps yet, so a flat ambient colour keeps them readable for testing.
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.48f);
        }

        private static void BuildStorey(Transform building, BuildingConfig config, int storey)
        {
            float cell = config.CellSize;
            float y = storey * config.FloorHeight;
            Transform root = BlockoutGeometry.Group(building, $"Storey_{storey}");

            Transform slabs = BlockoutGeometry.Group(root, "Floor");
            for (int x = 0; x < CellsX; x++)
            {
                for (int z = 0; z < CellsZ; z++)
                {
                    if (IsStairCoreCell(x, z))
                        continue;
                    Place(slabs, ArchitectureKitBuilder.FloorSlab, new Vector3((x + 0.5f) * cell, y, (z + 0.5f) * cell), 0f);
                }
            }

            string corePiece = storey == 0 ? ArchitectureKitBuilder.StairCoreBottom
                : storey == StoreyCount - 1 ? ArchitectureKitBuilder.StairCoreTop
                : ArchitectureKitBuilder.StairCore;
            Place(root, corePiece, new Vector3(StairCoreCell.x * cell, y, StairCoreCell.y * cell), 0f);

            Transform walls = BlockoutGeometry.Group(root, "Walls");
            var vertices = new HashSet<Vector2Int>();
            foreach (WallSpec wall in WallPlan)
            {
                GetEdge(wall.Cell, wall.Side, out Vector2Int start, out Vector2Int end, out float rotation);
                Vector3 position = new Vector3((start.x + end.x) * 0.5f * cell, y, (start.y + end.y) * 0.5f * cell);
                Place(walls, wall.Piece, position, rotation);
                vertices.Add(start);
                vertices.Add(end);
            }

            Transform corners = BlockoutGeometry.Group(root, "Corners");
            foreach (Vector2Int vertex in vertices)
                Place(corners, ArchitectureKitBuilder.WallCorner, new Vector3(vertex.x * cell, y, vertex.y * cell), 0f);
        }

        private static void BuildRoof(Transform building, BuildingConfig config)
        {
            float cell = config.CellSize;
            float y = StoreyCount * config.FloorHeight;
            Transform roof = BlockoutGeometry.Group(building, "Roof");
            for (int x = 0; x < CellsX; x++)
                for (int z = 0; z < CellsZ; z++)
                    Place(roof, ArchitectureKitBuilder.FloorSlab, new Vector3((x + 0.5f) * cell, y, (z + 0.5f) * cell), 0f);
        }

        private static bool IsStairCoreCell(int x, int z)
        {
            return x >= StairCoreCell.x && x < StairCoreCell.x + 2 && z >= StairCoreCell.y && z < StairCoreCell.y + 2;
        }

        /// <summary>Grid vertices of a cell edge, and the Y rotation that points the wall's local +Z away from the cell.</summary>
        private static void GetEdge(Vector2Int cell, Side side, out Vector2Int start, out Vector2Int end, out float rotation)
        {
            switch (side)
            {
                case Side.South:
                    start = cell;
                    end = cell + Vector2Int.right;
                    rotation = 180f;
                    break;
                case Side.North:
                    start = cell + Vector2Int.up;
                    end = cell + Vector2Int.one;
                    rotation = 0f;
                    break;
                case Side.West:
                    start = cell;
                    end = cell + Vector2Int.up;
                    rotation = 270f;
                    break;
                default:
                    start = cell + Vector2Int.right;
                    end = cell + Vector2Int.one;
                    rotation = 90f;
                    break;
            }
        }

        private static void Place(Transform parent, string pieceName, Vector3 position, float rotationY)
        {
            GameObject prefab = ArchitectureKitBuilder.LoadPiece(pieceName);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, rotationY, 0f));
        }
    }
}
