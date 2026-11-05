using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using BreakOut08.Core;
using BreakOut08.Environment;
using BreakOut08.Player;
using BreakOut08.Timer;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Builds every floor listed in BuildingConfig from its text layout into the open scene.
    /// Only the "Building" root is cleared and rebuilt; hand-placed objects belong under "Level" and are never touched.
    /// The layouts are validated first; if anything is wrong, nothing in the scene changes.
    /// </summary>
    public static partial class BuildingBuilder
    {
        private const string BuildingRootName = "Building";
        private const string LevelRootName = "Level";
        private const string MainScenePath = "Assets/_Project/Scenes/Main.unity";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string TemplateCameraName = "Main Camera";

        // Rendering layers (URP light layers). Floors cycle through three layers: a lamp never reaches three floors away.
        private const uint DefaultLayer = 1u;
        private const uint YardLayer = 1u << 4;
        private const uint RoofLayer = 1u << 5;
        private const int FloorLayerCount = 3;

        private enum Side { South, North, West, East }

        private static readonly Side[] AllSides = { Side.South, Side.North, Side.West, Side.East };

        private sealed class StairBlock
        {
            public Vector2Int Min;
            public Side? Entry;
        }

        /// <summary>Scene objects and prefabs that generated objects are connected to, and how many clocks/triggers were placed.</summary>
        private sealed class SceneLinks
        {
            public CountdownTimer Timer;
            public GameObject ClockPrefab;
            public GameStateController GameState;
            public GameObject HelicopterPrefab;
            public int Clocks;
            public int Triggers;
            public int Cameras;
            public int Beacons;
            public int Markings;
            public int Signs;
            public int Domes;
            public int Detectors;
            public int Equipment;
            public int Props;
            public int Supplies;
            public int Checkpoints;
            public bool WarnedSupplies;
            public int KeyBoards;
            public bool WarnedKeys;
            public int FloorPlans;
            public int Guards;
            public int Sentries;
            public bool WarnedGuards;
        }

        /// <summary>The rooms of one layout: groups of cells joined by open edges (stair and watchtower blocks excluded).</summary>
        private sealed class RoomMap
        {
            public int[,] Ids;
            public readonly List<List<Vector2Int>> Rooms = new List<List<Vector2Int>>();

            public List<Vector2Int> RoomOf(Vector2Int cell)
            {
                int id = Ids[cell.x, cell.y];
                return id >= 0 ? Rooms[id] : null;
            }
        }

        private sealed class FloorPlan
        {
            public FloorLayout Layout;
            public FloorGrid Grid;
            /// <summary>Floor index whose height this layout uses (0 = B2).</summary>
            public int LevelIndex;
            public bool IsAnnex;
            public bool Outdoor => Layout.Outdoor;
            public readonly List<StairBlock> Towers = new List<StairBlock>();
            public readonly List<StairBlock> StairsUp = new List<StairBlock>();
            public readonly List<StairBlock> StairsArriving = new List<StairBlock>();
            public readonly HashSet<Vector2Int> SpawnRoom = new HashSet<Vector2Int>();
        }

        [MenuItem("BreakOut08/Phase 3/Prepare Main Scene")]
        private static void PrepareMainScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != MainScenePath)
            {
                EditorUtility.DisplayDialog("Prepare Main Scene", $"Open {MainScenePath} first.", "OK");
                return;
            }

            // The player prefab has its own camera, so the template camera would only add a second one.
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == TemplateCameraName && root.GetComponent<Camera>() != null)
                {
                    Object.DestroyImmediate(root);
                    Debug.Log($"[BuildingBuilder] Removed the template '{TemplateCameraName}' from {scene.path}.");
                }
            }

            // Temporary test lighting: the interior has no lamps until Phase 5.
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.48f);

            GetOrCreateRoot(scene, BuildingRootName);
            GetOrCreateRoot(scene, LevelRootName);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[BuildingBuilder] Prepared {scene.path}.");
        }

        [MenuItem("BreakOut08/Build Building")]
        public static void BuildBuilding()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[BuildingBuilder] Save the open scene before building into it.");
                return;
            }

            BuildingConfig config = ArchitectureKitBuilder.GetOrCreateConfig();
            var errors = new List<string>();
            var warnings = new List<string>();
            List<FloorPlan> plans = ReadFloors(config, errors, warnings);
            List<FloorPlan> annexes = errors.Count == 0 ? ReadAnnexes(config, plans, errors, warnings) : new List<FloorPlan>();
            if (errors.Count == 0)
                ValidateHelipad(plans, annexes, errors, warnings);

            foreach (string warning in warnings)
                Debug.LogWarning($"[BuildingBuilder] {warning}");
            if (errors.Count > 0)
            {
                foreach (string error in errors)
                    Debug.LogError($"[BuildingBuilder] {error}");
                Debug.LogError("[BuildingBuilder] Build cancelled; the scene was not changed.");
                return;
            }

            if (!ArchitectureKitBuilder.IsKitComplete())
                ArchitectureKitBuilder.BuildKit();
            if (!PropKitBuilder.IsComplete())
                PropKitBuilder.BuildProps();

            Transform building = GetOrCreateRoot(scene, BuildingRootName);
            GetOrCreateRoot(scene, LevelRootName);
            for (int i = building.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(building.GetChild(i).gameObject);
            building.SetPositionAndRotation(config.BuildingOrigin, Quaternion.identity);

            var links = new SceneLinks
            {
                Timer = FindInScene<CountdownTimer>(scene),
                ClockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CountdownSetupMenu.WallClockPrefabPath),
                GameState = FindInScene<GameStateController>(scene),
                HelicopterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EscapeSetupMenu.HelicopterPrefabPath),
            };
            if (links.Timer == null || links.ClockPrefab == null)
                Debug.LogWarning("[BuildingBuilder] No CountdownTimer in the scene or no WallClock prefab; clocks and the start trigger " +
                                 "will be missing or unconnected. Run BreakOut08 > Phase 6 > Set Up Countdown, then build again.");

            var signature = new StringBuilder();
            for (int i = 0; i < plans.Count; i++)
            {
                FloorPlan below = i > 0 ? plans[i - 1] : null;
                FloorGrid above = i + 1 < plans.Count ? plans[i + 1].Grid : null;
                BuildFloor(building, config, plans[i], below, above, links, signature);
            }
            foreach (FloorPlan annex in annexes)
                BuildFloor(building, config, annex, null, null, links, signature);

            EnsurePlayer(scene, building);
            EnsureLightZoneController(scene, config);
            MeshMerger.SaveIfDirty(MeshMerger.FloorAssetPath);
            // The old occlusion data no longer matches the rebuilt objects; it is baked again with Phase 17 > Bake Occlusion.
            bool hadOcclusion = StaticOcclusionCulling.isRunning || StaticOcclusionCulling.umbraDataSize > 0;
            StaticOcclusionCulling.Clear();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (hadOcclusion)
                Debug.Log("[BuildingBuilder] Occlusion data cleared; run BreakOut08 > Phase 17 > Bake Navigation and Occlusion again.");

            int objectCount = signature.ToString().Split('\n').Length - 1;
            Debug.Log($"[BuildingBuilder] Built {plans.Count} floor(s) and {annexes.Count} extra area(s), {objectCount} pieces and markers, into {scene.path}. " +
                      $"Layout signature: {Fnv1a(signature.ToString()):X8}");
            Debug.Log($"[BuildingBuilder] Placed {links.Clocks} wall clock(s) and {links.Triggers} countdown start trigger(s); " +
                      (links.Timer != null ? $"connected to {links.Timer.name}." : "NOT connected (no CountdownTimer in the scene)."));
            Debug.Log($"[BuildingBuilder] Placed {links.Cameras} security camera(s), {links.Domes} dome camera(s), {links.Detectors} motion detector(s), " +
                      $"{links.Beacons} emergency beacon(s), {links.Equipment} other security fitting(s), {links.Markings} floor marking(s), {links.Signs} sign(s) and {links.Props} prop(s).");
            Debug.Log($"[BuildingBuilder] Placed {links.Supplies} supply pickup(s), {links.Checkpoints} checkpoint(s), {links.KeyBoards} key board(s), {links.FloorPlans} floor plan(s) and {links.Guards} guard spot(s) ({links.Sentries} sentries).");
        }

        // ---------------------------------------------------------------- Reading and validation

        private static List<FloorPlan> ReadFloors(BuildingConfig config, List<string> errors, List<string> warnings)
        {
            var plans = new List<FloorPlan>();
            if (config.Floors.Count == 0)
            {
                errors.Add("BuildingConfig has no floors. Add FloorLayout assets to its Floors list (bottom to top).");
                return plans;
            }

            var ids = new HashSet<string>();
            for (int i = 0; i < config.Floors.Count; i++)
            {
                FloorLayout layout = config.Floors[i];
                if (layout == null || layout.LayoutText == null)
                {
                    errors.Add($"Floor {i} in BuildingConfig has no FloorLayout, or its FloorLayout has no layout text.");
                    continue;
                }
                if (!ids.Add(layout.FloorId))
                    errors.Add($"Floor ID '{layout.FloorId}' is used by more than one floor.");

                FloorGrid grid = FloorLayoutParser.Parse(layout.LayoutText.text, layout.LayoutText.name, errors);
                if (grid != null)
                    plans.Add(new FloorPlan { Layout = layout, Grid = grid, LevelIndex = i });
            }
            if (errors.Count > 0)
                return plans;

            FloorGrid first = plans[0].Grid;
            foreach (FloorPlan plan in plans)
            {
                if (plan.Grid.Width != first.Width || plan.Grid.Depth != first.Depth)
                    errors.Add($"{plan.Layout.FloorId} is {plan.Grid.Width} x {plan.Grid.Depth} cells but {plans[0].Layout.FloorId} is " +
                               $"{first.Width} x {first.Depth}. All floors must use the same grid size.");
            }
            if (errors.Count > 0)
                return plans;

            foreach (FloorPlan plan in plans)
                ValidateFloor(plan, errors, warnings);
            if (errors.Count > 0)
                return plans;

            ValidateStairs(plans, errors, warnings);
            ValidateSpawn(plans, errors, warnings);
            return plans;
        }

        /// <summary>Reads the extra areas (e.g. the G4 yard): any grid size, no stairs and no spawn.</summary>
        private static List<FloorPlan> ReadAnnexes(BuildingConfig config, List<FloorPlan> floors, List<string> errors, List<string> warnings)
        {
            var annexes = new List<FloorPlan>();
            var ids = new HashSet<string>();
            foreach (FloorPlan floor in floors)
                ids.Add(floor.Layout.FloorId);

            for (int i = 0; i < config.Annexes.Count; i++)
            {
                BuildingConfig.Annex annex = config.Annexes[i];
                FloorLayout layout = annex?.layout;
                if (layout == null || layout.LayoutText == null)
                {
                    errors.Add($"Extra area {i} in BuildingConfig has no FloorLayout, or its FloorLayout has no layout text.");
                    continue;
                }
                if (!ids.Add(layout.FloorId))
                    errors.Add($"Floor ID '{layout.FloorId}' is used more than once.");
                if (annex.floorIndex >= floors.Count)
                    warnings.Add($"{layout.FloorId}: its floor index {annex.floorIndex} is above the highest floor built so far.");

                FloorGrid grid = FloorLayoutParser.Parse(layout.LayoutText.text, layout.LayoutText.name, errors);
                if (grid == null)
                    continue;
                var plan = new FloorPlan { Layout = layout, Grid = grid, LevelIndex = annex.floorIndex, IsAnnex = true };
                ValidateFloor(plan, errors, warnings);
                if (plan.StairsUp.Count > 0 || plan.StairsArriving.Count > 0)
                    errors.Add($"{layout.FloorId}: extra areas cannot contain stairs ('U' or 'V').");
                for (int z = 0; z < grid.Depth; z++)
                    for (int x = 0; x < grid.Width; x++)
                        if (grid.Cells[x, z] == FloorLayoutParser.Spawn)
                            errors.Add($"{layout.FloorId}: extra areas cannot contain the 'P' spawn.");
                if (ExitEdges(grid).GetEnumerator().MoveNext())
                    errors.Add($"{layout.FloorId}: extra areas cannot contain the 'E' spawn exit.");
                annexes.Add(plan);
            }
            return annexes;
        }

        /// <summary>At most one 'X' helipad in the building, with open floor on the 3 x 3 cells it covers.</summary>
        private static void ValidateHelipad(List<FloorPlan> floors, List<FloorPlan> annexes, List<string> errors, List<string> warnings)
        {
            int count = 0;
            foreach (FloorPlan plan in floors.Concat(annexes))
            {
                FloorGrid grid = plan.Grid;
                for (int z = 0; z < grid.Depth; z++)
                {
                    for (int x = 0; x < grid.Width; x++)
                    {
                        if (grid.Cells[x, z] != FloorLayoutParser.Helipad)
                            continue;
                        count++;
                        for (int dz = -1; dz <= 1; dz++)
                        {
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                bool open = grid.Cell(x + dx, z + dz) == FloorLayoutParser.Floor || (dx == 0 && dz == 0);
                                if (!open)
                                    errors.Add($"{plan.Layout.FloorId}: the helipad at ({x}, {z}) needs plain floor ('.') on the 8 cells around it.");
                            }
                        }
                    }
                }
            }
            if (count > 1)
                errors.Add($"There are {count} 'X' helipads; the building needs at most one.");
            else if (count == 0)
                warnings.Add("No 'X' helipad yet, so the escape cannot be triggered.");
        }

        private static void ValidateFloor(FloorPlan plan, List<string> errors, List<string> warnings)
        {
            FloorGrid grid = plan.Grid;
            string id = plan.Layout.FloorId;
            foreach ((Vector2Int cell, string type, int line) in grid.RoomTypes)
            {
                if (!IsRoomCell(grid, cell.x, cell.y))
                    errors.Add($"{id} line {line}: '@room {cell.x} {cell.y}' is not a floor cell of a room.");
                if (!IsKnownRoomType(type))
                    errors.Add($"{id} line {line}: unknown room type '{type}'. Known: {string.Join(", ", KnownRoomTypes)}.");
            }
            plan.StairsUp.AddRange(FindStairBlocks(grid, FloorLayoutParser.StairUp, id, errors));
            plan.StairsArriving.AddRange(FindStairBlocks(grid, FloorLayoutParser.StairArrival, id, errors));
            foreach (StairBlock tower in FindStairBlocks(grid, FloorLayoutParser.Tower, id, errors))
            {
                if (tower.Entry.HasValue)
                    plan.Towers.Add(tower);
                else
                    errors.Add($"{id}: the watchtower at ({tower.Min.x}, {tower.Min.y}) needs a doorway on one side.");
            }

            for (int zLine = 0; zLine <= grid.Depth; zLine++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    CheckEdge(plan, grid.EdgesAlongX[x, zLine], grid.IsInside(x, zLine - 1), grid.IsInside(x, zLine),
                        $"between cells ({x}, {zLine - 1}) and ({x}, {zLine})", warnings);
                }
            }
            for (int xLine = 0; xLine <= grid.Width; xLine++)
            {
                for (int z = 0; z < grid.Depth; z++)
                {
                    CheckEdge(plan, grid.EdgesAlongZ[xLine, z], grid.IsInside(xLine - 1, z), grid.IsInside(xLine, z),
                        $"between cells ({xLine - 1}, {z}) and ({xLine}, {z})", warnings);
                }
            }
        }

        private static void CheckEdge(FloorPlan plan, char edge, bool insideA, bool insideB, string where, List<string> warnings)
        {
            string id = plan.Layout.FloorId;
            // Outdoor areas (bridges, yard edges) are open to the outside on purpose.
            if (edge == FloorLayoutParser.Open && insideA != insideB && !plan.Outdoor)
                warnings.Add($"{id}: open edge to the outside {where}; the player can walk off the floor there.");
            if (edge == FloorLayoutParser.Window && plan.Layout.Underground)
                warnings.Add($"{id}: window {where} on an underground floor.");
        }

        private static List<StairBlock> FindStairBlocks(FloorGrid grid, char marker, string floorId, List<string> errors)
        {
            var blocks = new List<StairBlock>();
            var visited = new bool[grid.Width, grid.Depth];
            for (int z = 0; z < grid.Depth; z++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    if (visited[x, z] || grid.Cells[x, z] != marker)
                        continue;

                    List<Vector2Int> cells = FloodFill(grid, new Vector2Int(x, z), visited, (current, next) => grid.Cell(next.x, next.y) == marker);
                    Vector2Int min = cells[0];
                    foreach (Vector2Int cell in cells)
                        min = Vector2Int.Min(min, cell);

                    bool isSquare = cells.Count == 4 && cells.TrueForAll(c => c.x - min.x <= 1 && c.y - min.y <= 1);
                    if (!isSquare)
                    {
                        errors.Add($"{floorId}: the '{marker}' cells at ({x}, {z}) must form exactly one 2 x 2 block.");
                        continue;
                    }

                    bool interiorOpen = grid.EdgesAlongX[min.x, min.y + 1] == FloorLayoutParser.Open
                                        && grid.EdgesAlongX[min.x + 1, min.y + 1] == FloorLayoutParser.Open
                                        && grid.EdgesAlongZ[min.x + 1, min.y] == FloorLayoutParser.Open
                                        && grid.EdgesAlongZ[min.x + 1, min.y + 1] == FloorLayoutParser.Open;
                    if (!interiorOpen)
                    {
                        errors.Add($"{floorId}: the '{marker}' block at ({min.x}, {min.y}) must have no walls inside it.");
                        continue;
                    }

                    Side? entry = null;
                    string problem = null;
                    foreach (Side side in AllSides)
                    {
                        GetBlockSideEdges(grid, min, side, out char first, out char second);
                        if (first == FloorLayoutParser.Open || second == FloorLayoutParser.Open)
                        {
                            problem = $"its {side} side has an open edge; enclose it with walls and doorways";
                            break;
                        }
                        if (FloorLayoutParser.IsDoor(first) || FloorLayoutParser.IsDoor(second))
                        {
                            if (entry.HasValue)
                            {
                                problem = $"it has doorways on more than one side ({entry.Value} and {side}); use one side only";
                                break;
                            }
                            entry = side;
                        }
                    }

                    if (problem != null)
                        errors.Add($"{floorId}: the '{marker}' block at ({min.x}, {min.y}) is invalid: {problem}.");
                    else
                        blocks.Add(new StairBlock { Min = min, Entry = entry });
                }
            }
            return blocks;
        }

        private static void ValidateStairs(List<FloorPlan> plans, List<string> errors, List<string> warnings)
        {
            for (int i = 0; i < plans.Count; i++)
            {
                string id = plans[i].Layout.FloorId;
                foreach (StairBlock up in plans[i].StairsUp)
                {
                    if (!up.Entry.HasValue)
                    {
                        errors.Add($"{id}: the stair up at ({up.Min.x}, {up.Min.y}) needs a 'G' gate on one side.");
                        continue;
                    }
                    GetBlockSideEdges(plans[i].Grid, up.Min, up.Entry.Value, out char first, out char second);
                    bool gated = (first == FloorLayoutParser.StairGate || second == FloorLayoutParser.StairGate)
                                 && first != FloorLayoutParser.Door && first != FloorLayoutParser.SpawnExit
                                 && second != FloorLayoutParser.Door && second != FloorLayoutParser.SpawnExit;
                    if (!gated)
                        errors.Add($"{id}: the entrance of the stair up at ({up.Min.x}, {up.Min.y}) must be a 'G' gate, not a doorway.");
                    if (i == plans.Count - 1)
                    {
                        warnings.Add($"{id}: the stair up at ({up.Min.x}, {up.Min.y}) ends at the ceiling until the floor above is added.");
                        continue;
                    }

                    StairBlock arrival = plans[i + 1].StairsArriving.Find(block => block.Min == up.Min);
                    string nextId = plans[i + 1].Layout.FloorId;
                    if (arrival == null)
                        errors.Add($"{id}: the stair up at ({up.Min.x}, {up.Min.y}) needs a 'V' block at the same cells on {nextId}.");
                    else if (arrival.Entry.HasValue && arrival.Entry != up.Entry)
                        errors.Add($"{nextId}: the doorway of the 'V' block at ({up.Min.x}, {up.Min.y}) must be on the {up.Entry} side, like the stair below it.");
                }

                foreach (StairBlock arrival in plans[i].StairsArriving)
                {
                    if (i == 0 || plans[i - 1].StairsUp.Find(block => block.Min == arrival.Min) == null)
                        errors.Add($"{id}: the 'V' block at ({arrival.Min.x}, {arrival.Min.y}) has no 'U' block below it.");
                }
            }
        }

        private static void ValidateSpawn(List<FloorPlan> plans, List<string> errors, List<string> warnings)
        {
            int spawnCount = 0;
            foreach (FloorPlan plan in plans)
            {
                FloorGrid grid = plan.Grid;
                for (int z = 0; z < grid.Depth; z++)
                {
                    for (int x = 0; x < grid.Width; x++)
                    {
                        if (grid.Cells[x, z] != FloorLayoutParser.Spawn)
                            continue;
                        spawnCount++;
                        var visited = new bool[grid.Width, grid.Depth];
                        List<Vector2Int> room = FloodFill(grid, new Vector2Int(x, z), visited,
                            (current, next) => grid.IsInside(next.x, next.y) && EdgeBetween(grid, current, next) == FloorLayoutParser.Open);
                        plan.SpawnRoom.UnionWith(room);
                    }
                }

                int exitCount = 0;
                foreach ((Vector2Int a, Vector2Int b) in ExitEdges(grid))
                {
                    exitCount++;
                    if (plan.SpawnRoom.Contains(a) == plan.SpawnRoom.Contains(b))
                        errors.Add($"{plan.Layout.FloorId}: the 'E' exit between cells ({a.x}, {a.y}) and ({b.x}, {b.y}) must lead out of the spawn room.");
                }
                if (plan.SpawnRoom.Count > 0 && exitCount == 0)
                    warnings.Add($"{plan.Layout.FloorId}: the spawn room has no 'E' exit, so the countdown start has no marker.");
            }

            if (spawnCount > 1)
                errors.Add($"There are {spawnCount} 'P' spawn cells; the building needs exactly one.");
            else if (spawnCount == 0)
                warnings.Add("No floor has a 'P' spawn cell.");
        }

        // ---------------------------------------------------------------- Construction

        /// <summary>
        /// Builds one layout: a floor of the building, or an extra area (outdoor: yard walls and gateways, floodlights,
        /// no roof). <paramref name="below"/> is the floor underneath (for arriving stairs); <paramref name="above"/> decides
        /// where roof slabs go.
        /// </summary>
        private static void BuildFloor(Transform building, BuildingConfig config, FloorPlan plan, FloorPlan below, FloorGrid above, SceneLinks links, StringBuilder signature)
        {
            FloorGrid grid = plan.Grid;
            float cell = config.CellSize;
            Vector2Int offset = plan.Layout.CellOffset;

            Transform floor = BlockoutGeometry.Group(building, $"Floor_{plan.Layout.FloorId}");
            floor.localPosition = new Vector3(offset.x * cell, plan.LevelIndex * config.FloorHeight, offset.y * cell);

            Transform slabs = BlockoutGeometry.Group(floor, "Floor");
            for (int z = 0; z < grid.Depth; z++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    char contents = grid.Cells[x, z];
                    if (contents == FloorLayoutParser.Outside || contents == FloorLayoutParser.StairUp
                        || contents == FloorLayoutParser.StairArrival || contents == FloorLayoutParser.Tower)
                        continue;
                    Place(slabs, ArchitectureKitBuilder.FloorSlab, CellCentre(x, z, cell), 0f, signature);
                }
            }

            Transform stairs = BlockoutGeometry.Group(floor, "Stairs");
            foreach (StairBlock up in plan.StairsUp)
                PlaceStair(stairs, ArchitectureKitBuilder.StairCoreBottom, up.Min, up.Entry.Value, cell, signature);
            foreach (StairBlock arrival in plan.StairsArriving)
            {
                Side entry = below.StairsUp.Find(block => block.Min == arrival.Min).Entry.Value;
                PlaceStair(stairs, ArchitectureKitBuilder.StairCoreTop, arrival.Min, entry, cell, signature);
            }
            foreach (StairBlock tower in plan.Towers)
                PlaceStair(stairs, ArchitectureKitBuilder.Watchtower, tower.Min, tower.Entry.Value, cell, signature);

            HashSet<Vector2Int> covered = plan.Outdoor ? CoveredCells(grid) : null;
            Transform lamps = BlockoutGeometry.Group(floor, "Lamps");
            Transform props = BlockoutGeometry.Group(floor, "Props");
            for (int z = 0; z < grid.Depth; z++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    char contents = grid.Cells[x, z];
                    if (contents == FloorLayoutParser.Lamp)
                    {
                        bool floodlight = plan.Outdoor && !covered.Contains(new Vector2Int(x, z));
                        Place(lamps, floodlight ? ArchitectureKitBuilder.Floodlight : ArchitectureKitBuilder.CeilingLamp, CellCentre(x, z, cell), 0f, signature);
                    }
                    else if (contents == FloorLayoutParser.Cover)
                        Place(props, ArchitectureKitBuilder.CoverBlock, CellCentre(x, z, cell), 0f, signature);
                    else if (contents == FloorLayoutParser.Helipad)
                        BuildExtraction(floor, grid, x, z, cell, links, signature);
                }
            }

            RoomMap rooms = FindRooms(grid);
            List<DoorSlot> doors = BuildWalls(floor, grid, cell, plan.Outdoor, rooms, signature);
            SetUpGates(floor, plan.Layout.FloorId, links, signature);
            if (!plan.Outdoor)
                BuildCeiling(floor, config, grid, above, signature);
            else
                BuildCoveredRoofs(floor, config, covered, signature);
            BuildMarkers(floor, plan, config, links, signature);
            PlaceWeaponRack(floor, plan, config, signature);
            BuildCameras(floor, plan, config, rooms, covered, links, signature);
            var usedSlots = new HashSet<(Vector2Int, Vector2Int)>();
            if (!plan.Outdoor)
            {
                BuildDomes(floor, plan, config, rooms, links, signature);
                PlaceKeyBoards(floor, plan, config, rooms, usedSlots, links, signature);
                BuildBeacons(floor, plan, config, rooms, usedSlots, links, signature);
                BuildEquipment(floor, plan, config, rooms, doors, usedSlots, links, signature);
            }
            BuildOutdoorSecurity(floor, plan, config, links, signature);
            BuildMarkings(floor, plan, config, rooms, links, signature);
            BuildSigns(floor, plan, config, links, signature);
            BuildWarnings(floor, plan, config, rooms, covered, usedSlots, links, signature);
            if (!plan.Outdoor)
            {
                Furnish(floor, plan, config, rooms, usedSlots, links, signature);
                PlaceSupplies(floor, plan, config, rooms, usedSlots, links, signature);
                PlaceFloorPlan(floor, plan, config, rooms, usedSlots, links, signature);
                PlaceGuards(floor, plan, config, rooms, links, signature);
            }
            BuildCheckpoints(floor, plan, config, rooms, links, signature);
            AssignLighting(floor, plan);
        }

        private static uint FloorLayer(int level)
        {
            return 1u << (1 + ((level % FloorLayerCount) + FloorLayerCount) % FloorLayerCount);
        }

        /// <summary>
        /// Lamps light only their own floor: without shadows they would otherwise shine through slabs onto the walls of
        /// the floors above and below. Slabs also take the floor below's lamps (they are its ceiling), and stair cores
        /// take both floors they join. Everything keeps the Default layer, which the moonlight uses.
        /// Also lists the floor's lights for LightZoneController.
        /// </summary>
        private static void AssignLighting(Transform floor, FloorPlan plan)
        {
            int level = plan.LevelIndex;
            uint own = plan.IsAnnex ? YardLayer : plan.Outdoor ? RoofLayer : FloorLayer(level);
            SetRendererLayers(floor, DefaultLayer | own);
            if (!plan.IsAnnex)
            {
                Transform slabs = floor.Find("Floor");
                if (slabs != null)
                    SetRendererLayers(slabs, DefaultLayer | own | FloorLayer(level - 1));
                Transform stairs = floor.Find("Stairs");
                if (stairs != null)
                {
                    foreach (Transform core in stairs)
                    {
                        if (core.name == ArchitectureKitBuilder.StairCoreBottom)
                            SetRendererLayers(core, DefaultLayer | own | FloorLayer(level + 1));
                        else if (core.name == ArchitectureKitBuilder.StairCoreTop)
                            SetRendererLayers(core, DefaultLayer | own | FloorLayer(level - 1));
                    }
                }
            }

            Light[] lights = floor.GetComponentsInChildren<Light>(true);
            // Searchlights also light the Default layer, so their beams reach the terrain and the outside of the building.
            foreach (Light floorLight in lights)
                floorLight.GetUniversalAdditionalLightData().renderingLayers = floorLight.GetComponentInParent<SecurityCamera>() != null ? own | DefaultLayer : own;

            var zone = floor.gameObject.AddComponent<FloorLights>();
            var serialized = new SerializedObject(zone);
            serialized.FindProperty("levelIndex").intValue = level;
            SerializedProperty list = serialized.FindProperty("lights");
            list.arraySize = lights.Length;
            for (int i = 0; i < lights.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = lights[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetRendererLayers(Transform root, uint mask)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                renderer.renderingLayerMask = mask;
        }

        private static void EnsureLightZoneController(Scene scene, BuildingConfig config)
        {
            var controller = FindInScene<LightZoneController>(scene);
            if (controller == null)
            {
                Transform level = GetOrCreateRoot(scene, LevelRootName);
                Transform systems = level.Find("Systems");
                if (systems == null)
                    systems = BlockoutGeometry.Group(level, "Systems");
                controller = new GameObject(nameof(LightZoneController)).AddComponent<LightZoneController>();
                controller.transform.SetParent(systems, false);
                Debug.Log("[BuildingBuilder] Added Level/Systems/LightZoneController.");
            }
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("building").objectReferenceValue = config;
            Light moon = RenderSettings.sun;
            if (moon == null)
                moon = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).FirstOrDefault(l => l.type == LightType.Directional);
            serialized.FindProperty("moonlight").objectReferenceValue = moon;
            FloorLayout first = config.Floors.FirstOrDefault(f => f != null);
            if (first != null)
            {
                FloorGrid grid = FloorLayoutParser.Parse(first.LayoutText.text, first.FloorId, new List<string>());
                if (grid != null)
                    serialized.FindProperty("footprint").vector2Value = new Vector2(grid.Width, grid.Depth) * config.CellSize;
            }
            int roof = config.Floors.ToList().FindIndex(f => f != null && f.Outdoor);
            serialized.FindProperty("roofLevel").intValue = roof >= 0 ? roof : config.Floors.Count;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <returns>Every door placed (indoor doorways and the spawn exit), for fittings beside them.</returns>
        private static List<DoorSlot> BuildWalls(Transform floor, FloorGrid grid, float cell, bool outdoor, RoomMap rooms, StringBuilder signature)
        {
            Transform walls = BlockoutGeometry.Group(floor, "Walls");
            var doors = new List<DoorSlot>();
            var wallVertices = new HashSet<Vector2Int>();
            var parapetVertices = new HashSet<Vector2Int>();

            // Walls face their exterior side (local +Z) toward the outside where there is one.
            // Railings get no corner posts; parapets get low ones unless a full wall also ends there.
            void AddVertices(char edge, Vector2Int a, Vector2Int b)
            {
                if (edge == FloorLayoutParser.Railing)
                    return;
                HashSet<Vector2Int> set = edge == FloorLayoutParser.Parapet ? parapetVertices : wallVertices;
                set.Add(a);
                set.Add(b);
            }

            for (int zLine = 0; zLine <= grid.Depth; zLine++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    char edge = grid.EdgesAlongX[x, zLine];
                    if (edge == FloorLayoutParser.Open)
                        continue;
                    bool insideSouth = grid.IsInside(x, zLine - 1);
                    bool insideNorth = grid.IsInside(x, zLine);
                    float rotation = insideNorth && !insideSouth ? 180f : 0f;
                    // Stair gates swing towards their local +Z: point it away from the stair block, into the room.
                    if (edge == FloorLayoutParser.StairGate)
                        rotation = grid.Cell(x, zLine - 1) == FloorLayoutParser.StairUp ? 0f : 180f;
                    else if (HasDoorLeaf(edge, outdoor))
                    {
                        bool north = OpensTowardsSecond(grid, rooms, new Vector2Int(x, zLine - 1), new Vector2Int(x, zLine));
                        rotation = north ? 0f : 180f;
                        doors.Add(new DoorSlot { Position = new Vector3((x + 0.5f) * cell, 0f, zLine * cell), Rotation = rotation, Front = new Vector2Int(x, north ? zLine : zLine - 1) });
                    }
                    Place(walls, PieceFor(edge, outdoor, insideSouth != insideNorth), new Vector3((x + 0.5f) * cell, 0f, zLine * cell), rotation, signature);
                    AddVertices(edge, new Vector2Int(x, zLine), new Vector2Int(x + 1, zLine));
                }
            }
            for (int xLine = 0; xLine <= grid.Width; xLine++)
            {
                for (int z = 0; z < grid.Depth; z++)
                {
                    char edge = grid.EdgesAlongZ[xLine, z];
                    if (edge == FloorLayoutParser.Open)
                        continue;
                    bool insideWest = grid.IsInside(xLine - 1, z);
                    bool insideEast = grid.IsInside(xLine, z);
                    float rotation = insideEast && !insideWest ? 270f : 90f;
                    if (edge == FloorLayoutParser.StairGate)
                        rotation = grid.Cell(xLine - 1, z) == FloorLayoutParser.StairUp ? 90f : 270f;
                    else if (HasDoorLeaf(edge, outdoor))
                    {
                        bool east = OpensTowardsSecond(grid, rooms, new Vector2Int(xLine - 1, z), new Vector2Int(xLine, z));
                        rotation = east ? 90f : 270f;
                        doors.Add(new DoorSlot { Position = new Vector3(xLine * cell, 0f, (z + 0.5f) * cell), Rotation = rotation, Front = new Vector2Int(east ? xLine : xLine - 1, z) });
                    }
                    Place(walls, PieceFor(edge, outdoor, insideWest != insideEast), new Vector3(xLine * cell, 0f, (z + 0.5f) * cell), rotation, signature);
                    AddVertices(edge, new Vector2Int(xLine, z), new Vector2Int(xLine, z + 1));
                }
            }

            // Posts that touch the outside are plain exterior concrete, so the painted band never shows outside.
            Transform corners = BlockoutGeometry.Group(floor, "Corners");
            if (outdoor)
            {
                PlaceCorners(corners, wallVertices, ArchitectureKitBuilder.WallYardCorner, cell, signature);
            }
            else
            {
                var exteriorVertices = new HashSet<Vector2Int>(wallVertices.Where(vertex => TouchesOutside(grid, vertex)));
                wallVertices.ExceptWith(exteriorVertices);
                PlaceCorners(corners, wallVertices, ArchitectureKitBuilder.WallCorner, cell, signature);
                PlaceCorners(corners, exteriorVertices, ArchitectureKitBuilder.WallCornerExterior, cell, signature);
            }
            parapetVertices.ExceptWith(wallVertices);
            PlaceCorners(corners, parapetVertices, ArchitectureKitBuilder.WallParapetCorner, cell, signature);
            return doors;
        }

        private static bool TouchesOutside(FloorGrid grid, Vector2Int vertex)
        {
            return !grid.IsInside(vertex.x - 1, vertex.y - 1) || !grid.IsInside(vertex.x, vertex.y - 1)
                || !grid.IsInside(vertex.x - 1, vertex.y) || !grid.IsInside(vertex.x, vertex.y);
        }

        private static bool HasDoorLeaf(char edge, bool outdoor)
        {
            return !outdoor && (edge == FloorLayoutParser.Door || edge == FloorLayoutParser.SpawnExit);
        }

        /// <summary>
        /// Doors open out of the smaller room into the corridor or larger room. Out of a stairwell they open into the
        /// room; in an exterior wall, outwards. True when the door between <paramref name="first"/> and
        /// <paramref name="second"/> opens towards the second cell (ties do too, so the result is always the same).
        /// </summary>
        private static bool OpensTowardsSecond(FloorGrid grid, RoomMap rooms, Vector2Int first, Vector2Int second)
        {
            return SwingSpace(grid, rooms, second) >= SwingSpace(grid, rooms, first);
        }

        private static int SwingSpace(FloorGrid grid, RoomMap rooms, Vector2Int cell)
        {
            if (!grid.IsInside(cell.x, cell.y))
                return int.MaxValue;
            List<Vector2Int> room = rooms.RoomOf(cell);
            return room != null ? room.Count : 0;
        }

        private static RoomMap FindRooms(FloorGrid grid)
        {
            var map = new RoomMap { Ids = new int[grid.Width, grid.Depth] };
            var visited = new bool[grid.Width, grid.Depth];
            for (int z = 0; z < grid.Depth; z++)
                for (int x = 0; x < grid.Width; x++)
                    map.Ids[x, z] = -1;

            for (int z = 0; z < grid.Depth; z++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    if (visited[x, z] || !IsRoomCell(grid, x, z))
                        continue;
                    List<Vector2Int> room = FloodFill(grid, new Vector2Int(x, z), visited,
                        (current, next) => IsRoomCell(grid, next.x, next.y) && EdgeBetween(grid, current, next) == FloorLayoutParser.Open);
                    foreach (Vector2Int roomCell in room)
                        map.Ids[roomCell.x, roomCell.y] = map.Rooms.Count;
                    map.Rooms.Add(room);
                }
            }
            return map;
        }

        private static void PlaceCorners(Transform parent, HashSet<Vector2Int> vertices, string piece, float cell, StringBuilder signature)
        {
            var sorted = new List<Vector2Int>(vertices);
            sorted.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
            foreach (Vector2Int vertex in sorted)
                Place(parent, piece, new Vector3(vertex.x * cell, 0f, vertex.y * cell), 0f, signature);
        }

        /// <summary>
        /// On outdoor floors: the cells that get a roof. These are stair blocks ('U', 'V') and every room (cells joined by
        /// open edges) that contains an 'H' cell, e.g. a stair house on the roof. Lamps in them are ceiling lamps.
        /// </summary>
        private static HashSet<Vector2Int> CoveredCells(FloorGrid grid)
        {
            var covered = new HashSet<Vector2Int>();
            var visited = new bool[grid.Width, grid.Depth];
            for (int z = 0; z < grid.Depth; z++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    char contents = grid.Cells[x, z];
                    if (contents == FloorLayoutParser.StairUp || contents == FloorLayoutParser.StairArrival)
                        covered.Add(new Vector2Int(x, z));
                    if (contents != FloorLayoutParser.Covered || visited[x, z])
                        continue;
                    covered.UnionWith(FloodFill(grid, new Vector2Int(x, z), visited,
                        (current, next) => IsRoomCell(grid, next.x, next.y) && EdgeBetween(grid, current, next) == FloorLayoutParser.Open));
                }
            }
            return covered;
        }

        private static void BuildCoveredRoofs(Transform floor, BuildingConfig config, HashSet<Vector2Int> covered, StringBuilder signature)
        {
            var sorted = new List<Vector2Int>(covered);
            sorted.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
            Transform roofs = BlockoutGeometry.Group(floor, "Ceiling");
            foreach (Vector2Int cell in sorted)
                Place(roofs, ArchitectureKitBuilder.FloorSlab, CellCentre(cell.x, cell.y, config.CellSize) + Vector3.up * config.FloorHeight, 0f, signature);
        }

        /// <summary>Helipad, the waiting helicopter (nose pointing away from the building) and the extraction trigger.</summary>
        private static void BuildExtraction(Transform floor, FloorGrid grid, int x, int z, float cell, SceneLinks links, StringBuilder signature)
        {
            Transform group = BlockoutGeometry.Group(floor, "Extraction");
            Vector3 centre = CellCentre(x, z, cell);
            Place(group, ArchitectureKitBuilder.Helipad, centre, 0f, signature);

            Vector3 away = centre - new Vector3(grid.Width * cell * 0.5f, 0f, grid.Depth * cell * 0.5f);
            float heading = away.sqrMagnitude > 0.01f ? Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg : 0f;
            if (links.HelicopterPrefab != null)
            {
                var helicopter = (GameObject)PrefabUtility.InstantiatePrefab(links.HelicopterPrefab, group);
                helicopter.transform.SetLocalPositionAndRotation(centre + Vector3.up * 0.06f, Quaternion.Euler(0f, heading, 0f));
                AppendSignature(signature, group, links.HelicopterPrefab.name, centre, heading);
            }
            else
            {
                Debug.LogWarning("[BuildingBuilder] No helicopter prefab yet; run BreakOut08 > Phase 9 > Set Up Escape, then build again.");
            }

            var zoneObject = new GameObject(nameof(ExtractionZone));
            zoneObject.transform.SetParent(group, false);
            zoneObject.transform.localPosition = centre;
            var box = zoneObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 1.5f, 0f);
            box.size = new Vector3(cell * 2.4f, 3f, cell * 2.4f);
            var zone = zoneObject.AddComponent<ExtractionZone>();
            var serialized = new SerializedObject(zone);
            serialized.FindProperty("gameState").objectReferenceValue = links.GameState;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (links.GameState == null)
                Debug.LogWarning("[BuildingBuilder] No GameStateController in the scene; the extraction trigger is not connected (Phase 7 > Set Up Game Over and Debug).");
            AppendSignature(signature, group, zoneObject.name, centre, 0f);
        }

        /// <summary>Adds roof slabs over every cell that has no floor above it.</summary>
        private static void BuildCeiling(Transform floor, BuildingConfig config, FloorGrid grid, FloorGrid above, StringBuilder signature)
        {
            Transform ceiling = BlockoutGeometry.Group(floor, "Ceiling");
            for (int z = 0; z < grid.Depth; z++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    if (!grid.IsInside(x, z) || (above != null && above.IsInside(x, z)))
                        continue;
                    Place(ceiling, ArchitectureKitBuilder.FloorSlab, CellCentre(x, z, config.CellSize) + Vector3.up * config.FloorHeight, 0f, signature);
                }
            }
        }

        private static void BuildMarkers(Transform floor, FloorPlan plan, BuildingConfig config, SceneLinks links, StringBuilder signature)
        {
            FloorGrid grid = plan.Grid;
            float cell = config.CellSize;
            Transform markers = BlockoutGeometry.Group(floor, "Markers");
            Transform clocks = BlockoutGeometry.Group(floor, "Clocks");

            Vector3? firstExit = null;
            foreach ((Vector2Int a, Vector2Int b) in ExitEdges(grid))
            {
                // a and b are neighbouring cells; the marker faces from the spawn room to the outside.
                Vector2Int inside = plan.SpawnRoom.Contains(a) ? a : b;
                Vector2Int outside = inside == a ? b : a;
                Vector3 position = (CellCentre(a.x, a.y, cell) + CellCentre(b.x, b.y, cell)) * 0.5f;
                Vector3 outward = CellCentre(outside.x, outside.y, cell) - CellCentre(inside.x, inside.y, cell);
                AddMarker(markers, LayoutMarkerType.TimerStart, position, Quaternion.LookRotation(outward), signature);
                AddStartTrigger(markers, position, Quaternion.LookRotation(outward), config, links, signature);
                if (!firstExit.HasValue)
                    firstExit = position;
            }

            for (int z = 0; z < grid.Depth; z++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    Vector3 centre = CellCentre(x, z, cell);
                    switch (grid.Cells[x, z])
                    {
                        case FloorLayoutParser.Spawn:
                            Quaternion facing = firstExit.HasValue ? Quaternion.LookRotation(firstExit.Value - centre) : Quaternion.identity;
                            AddMarker(markers, LayoutMarkerType.PlayerSpawn, centre, facing, signature);
                            break;
                        case FloorLayoutParser.WeaponArea:
                            AddMarker(markers, LayoutMarkerType.WeaponSelection, centre, Quaternion.identity, signature);
                            break;
                        case FloorLayoutParser.Clock:
                            AddMarker(markers, LayoutMarkerType.WallClock, centre, Quaternion.identity, signature);
                            PlaceClock(clocks, grid, x, z, config, plan.Outdoor, links, signature);
                            break;
                    }
                }
            }
        }

        /// <summary>
        /// The weapon rack (Phase 14) against the solid wall shared by the 'R' cells (the spawn room's weapon area),
        /// centred along them and facing into the room. Skipped with a warning until Set Up Weapons has made it.
        /// </summary>
        private static void PlaceWeaponRack(Transform floor, FloorPlan plan, BuildingConfig config, StringBuilder signature)
        {
            FloorGrid grid = plan.Grid;
            var cells = new List<Vector2Int>();
            for (int z = 0; z < grid.Depth; z++)
                for (int x = 0; x < grid.Width; x++)
                    if (grid.Cells[x, z] == FloorLayoutParser.WeaponArea)
                        cells.Add(new Vector2Int(x, z));
            if (cells.Count == 0)
                return;

            Vector2Int? wall = null;
            foreach (Vector2Int direction in WallDirections)
            {
                if (cells.All(c => EdgeBetween(grid, c, c + direction) == FloorLayoutParser.Wall))
                {
                    wall = direction;
                    break;
                }
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WeaponSetupMenu.RackPrefabPath);
            if (!wall.HasValue || prefab == null)
            {
                Debug.LogWarning(prefab == null
                    ? "[BuildingBuilder] No weapon rack yet; run BreakOut08 > Phase 14 > Set Up Weapons."
                    : $"[BuildingBuilder] {plan.Layout.FloorId}: the 'R' cells share no solid wall; no weapon rack placed.");
                return;
            }

            Vector3 position = Vector3.zero;
            foreach (Vector2Int cell in cells)
                position += SlotMiddle(cell, wall.Value, config.CellSize);
            position /= cells.Count;
            float rotation = YawFor(-wall.Value);
            Transform group = BlockoutGeometry.Group(floor, "Weapon_Rack");
            var rack = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
            rack.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, rotation, 0f));
            AppendSignature(signature, group, prefab.name, position, rotation);
        }

        /// <summary>
        /// Mounts a wall clock in a 'K' cell, on the solid wall of that cell that faces most towards the middle of its
        /// room (a room is a group of cells joined by open edges), so the clock is seen from across the room.
        /// </summary>
        private static void PlaceClock(Transform parent, FloorGrid grid, int x, int z, BuildingConfig config, bool outdoor, SceneLinks links, StringBuilder signature)
        {
            if (links.ClockPrefab == null)
                return;

            var cell = new Vector2Int(x, z);
            List<Vector2Int> room = FloodFill(grid, cell, new bool[grid.Width, grid.Depth],
                (current, next) => IsRoomCell(grid, next.x, next.y) && EdgeBetween(grid, current, next) == FloorLayoutParser.Open);
            Vector2 middle = Vector2.zero;
            foreach (Vector2Int roomCell in room)
                middle += roomCell;
            Vector2 towardsMiddle = middle / room.Count - cell;

            Vector2Int? bestWall = null;
            float bestScore = float.MinValue;
            foreach (Vector2Int direction in new[] { Vector2Int.down, Vector2Int.up, Vector2Int.left, Vector2Int.right })
            {
                if (EdgeBetween(grid, cell, cell + direction) != FloorLayoutParser.Wall)
                    continue;
                // The clock on this wall faces away from it, i.e. along -direction.
                float score = Vector2.Dot(-(Vector2)direction, towardsMiddle);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestWall = direction;
                }
            }

            if (bestWall.HasValue)
                MountOnWall(parent, cell, bestWall.Value, config, outdoor, links, signature);
            else
                Debug.LogWarning($"[BuildingBuilder] The 'K' cell ({x}, {z}) has no solid wall; no clock placed there.");
        }

        private static bool IsRoomCell(FloorGrid grid, int x, int z)
        {
            char contents = grid.Cell(x, z);
            return contents != FloorLayoutParser.Outside && contents != FloorLayoutParser.StairUp
                && contents != FloorLayoutParser.StairArrival && contents != FloorLayoutParser.Tower;
        }

        /// <summary>Mounts a clock on the wall on the given side of a cell, facing into the cell.</summary>
        private static void MountOnWall(Transform parent, Vector2Int cell, Vector2Int direction, BuildingConfig config, bool outdoor, SceneLinks links, StringBuilder signature)
        {
            float size = config.CellSize;
            float wallThickness = outdoor ? config.YardWallThickness : config.WallThickness;
            float inset = size * 0.5f - wallThickness * 0.5f - 0.005f;
            Vector3 position = CellCentre(cell.x, cell.y, size) + new Vector3(direction.x, 0f, direction.y) * inset;
            float rotation = direction == Vector2Int.down ? 0f : direction == Vector2Int.up ? 180f : direction == Vector2Int.left ? 90f : 270f;
            MountClock(parent, position, rotation, links, signature);
        }

        private static void MountClock(Transform parent, Vector3 localPosition, float rotationY, SceneLinks links, StringBuilder signature)
        {
            var clock = (GameObject)PrefabUtility.InstantiatePrefab(links.ClockPrefab, parent);
            clock.transform.SetLocalPositionAndRotation(localPosition, Quaternion.Euler(0f, rotationY, 0f));
            var serialized = new SerializedObject(clock.GetComponent<WallClockDisplay>());
            serialized.FindProperty("timer").objectReferenceValue = links.Timer;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            links.Clocks++;
            AppendSignature(signature, parent, links.ClockPrefab.name, localPosition, rotationY);
        }

        /// <summary>Trigger volume just outside the spawn exit; the player walking through it starts the countdown.</summary>
        private static void AddStartTrigger(Transform parent, Vector3 localPosition, Quaternion rotation, BuildingConfig config, SceneLinks links, StringBuilder signature)
        {
            var triggerObject = new GameObject(nameof(CountdownStartTrigger));
            triggerObject.transform.SetParent(parent, false);
            triggerObject.transform.SetLocalPositionAndRotation(localPosition, rotation);
            var box = triggerObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, config.DoorHeight * 0.5f, 0.8f);
            box.size = new Vector3(config.DoorWidth + 0.4f, config.DoorHeight, 1f);
            var trigger = triggerObject.AddComponent<CountdownStartTrigger>();
            var serialized = new SerializedObject(trigger);
            serialized.FindProperty("timer").objectReferenceValue = links.Timer;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            links.Triggers++;
            AppendSignature(signature, parent, triggerObject.name, localPosition, rotation.eulerAngles.y);
        }

        // ---------------------------------------------------------------- Security, markings and signs (Phase 11)

        private static readonly Vector2Int[] CornerSigns = { new Vector2Int(-1, -1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(1, 1) };
        private static readonly Vector2Int[] WallDirections = { Vector2Int.down, Vector2Int.up, Vector2Int.left, Vector2Int.right };

        /// <summary>A door placed by BuildWalls: its piece position and rotation, and the cell on its local +Z side (where it opens to).</summary>
        private sealed class DoorSlot
        {
            public Vector3 Position;
            public float Rotation;
            public Vector2Int Front;
        }

        /// <summary>
        /// Corner cameras in every room (between two solid walls; one more per CameraCellsPerCamera cells, spread over
        /// the corners furthest apart), a motion detector in a free corner of rooms of MotionDetectorMinRoomCells, and a
        /// camera inside every stairwell, high in the corner beside its doorway. Outdoors they sit high on the yard walls.
        /// </summary>
        private static void BuildCameras(Transform floor, FloorPlan plan, BuildingConfig config, RoomMap rooms, HashSet<Vector2Int> covered, SceneLinks links, StringBuilder signature)
        {
            FloorGrid grid = plan.Grid;
            float cell = config.CellSize;
            float wallThickness = plan.Outdoor ? config.YardWallThickness : config.WallThickness;
            float inset = wallThickness * 0.5f + 0.025f;
            Transform group = BlockoutGeometry.Group(floor, "Cameras");

            (Vector3 position, float yaw) Corner(Vector2Int roomCell, Vector2Int corner)
            {
                bool high = plan.Outdoor && (covered == null || !covered.Contains(roomCell));
                float height = high ? config.YardWallHeight - config.WallHeight : 0f;
                Vector3 position = CellCentre(roomCell.x, roomCell.y, cell)
                                   + new Vector3(corner.x * (cell * 0.5f - inset), height, corner.y * (cell * 0.5f - inset));
                return (position, Mathf.Repeat(Mathf.Atan2(-corner.x, -corner.y) * Mathf.Rad2Deg, 360f));
            }

            foreach (List<Vector2Int> room in rooms.Rooms)
            {
                var corners = new List<(Vector3 position, float yaw)>();
                foreach (Vector2Int roomCell in room)
                {
                    foreach (Vector2Int corner in CornerSigns)
                    {
                        if (EdgeBetween(grid, roomCell, roomCell + new Vector2Int(corner.x, 0)) == FloorLayoutParser.Wall
                            && EdgeBetween(grid, roomCell, roomCell + new Vector2Int(0, corner.y)) == FloorLayoutParser.Wall)
                            corners.Add(Corner(roomCell, corner));
                    }
                }
                if (corners.Count == 0)
                    continue;

                int count = Mathf.Min(config.CameraMaxPerRoom, 1 + (room.Count - 1) / config.CameraCellsPerCamera, corners.Count);
                List<Vector3> points = corners.Select(corner => corner.position).ToList();
                List<int> chosen = SpreadOut(points, RoomMiddle(room, cell), count, false);
                foreach (int i in chosen)
                {
                    Place(group, ArchitectureKitBuilder.SecurityCameraPiece, corners[i].position, corners[i].yaw, signature);
                    links.Cameras++;
                }

                if (room.Count < config.MotionDetectorMinRoomCells)
                    continue;
                int free = FurthestFrom(points, chosen.Select(i => points[i]).ToList(), 3f);
                if (free >= 0)
                {
                    Place(group, ArchitectureKitBuilder.MotionDetector, corners[free].position, corners[free].yaw, signature);
                    links.Detectors++;
                }
            }

            foreach (StairBlock block in plan.StairsUp.Concat(plan.StairsArriving))
            {
                if (!FindEntry(grid, block, out Vector2Int doorHalf, out Vector2Int outside))
                    continue;
                Vector2Int outward = outside - doorHalf;
                Vector2Int other = OtherHalf(block, doorHalf, outward);
                Vector2Int away = other - doorHalf;
                if (EdgeBetween(grid, other, other + outward) != FloorLayoutParser.Wall || EdgeBetween(grid, other, other + away) != FloorLayoutParser.Wall)
                    continue;
                (Vector3 position, float yaw) corner = Corner(other, outward + away);
                Place(group, ArchitectureKitBuilder.SecurityCameraPiece, corner.position, corner.yaw, signature);
                links.Cameras++;
            }
        }

        /// <summary>Ceiling dome (PTZ) cameras in large rooms, one per DomeCellsPerCamera cells, away from the lamps.</summary>
        private static void BuildDomes(Transform floor, FloorPlan plan, BuildingConfig config, RoomMap rooms, SceneLinks links, StringBuilder signature)
        {
            FloorGrid grid = plan.Grid;
            float cell = config.CellSize;
            Transform group = BlockoutGeometry.Group(floor, "Domes");
            foreach (List<Vector2Int> room in rooms.Rooms)
            {
                int count = Mathf.Min(config.DomeMaxPerRoom, room.Count / config.DomeCellsPerCamera);
                if (count == 0)
                    continue;
                List<Vector3> points = room.Where(c => grid.Cells[c.x, c.y] != FloorLayoutParser.Lamp)
                    .Select(c => CellCentre(c.x, c.y, cell)).ToList();
                foreach (int i in SpreadOut(points, RoomMiddle(room, cell), Mathf.Min(count, points.Count), true))
                {
                    Place(group, ArchitectureKitBuilder.SecurityDome, points[i], 0f, signature);
                    links.Domes++;
                }
            }
        }

        /// <summary>
        /// Picks <paramref name="count"/> points spread out: the first nearest to (or furthest from) <paramref name="from"/>,
        /// each next one as far as possible from those already picked.
        /// </summary>
        private static List<int> SpreadOut(List<Vector3> points, Vector3 from, int count, bool nearestFirst)
        {
            var chosen = new List<int>();
            if (points.Count == 0 || count <= 0)
                return chosen;
            int first = 0;
            float best = nearestFirst ? float.MaxValue : -1f;
            for (int i = 0; i < points.Count; i++)
            {
                float distance = FlatDistance(points[i], from);
                if (nearestFirst ? distance < best - 0.001f : distance > best + 0.001f)
                {
                    best = distance;
                    first = i;
                }
            }
            chosen.Add(first);
            while (chosen.Count < count)
            {
                int next = FurthestFrom(points, chosen.Select(i => points[i]).ToList(), 0f);
                if (next < 0 || chosen.Contains(next))
                    break;
                chosen.Add(next);
            }
            return chosen;
        }

        /// <summary>The point furthest from all of <paramref name="taken"/>, if at least <paramref name="minimum"/> m away; else -1.</summary>
        private static int FurthestFrom(List<Vector3> points, List<Vector3> taken, float minimum)
        {
            int best = -1;
            float bestDistance = minimum * minimum + 0.001f;
            for (int i = 0; i < points.Count; i++)
            {
                float nearest = float.MaxValue;
                foreach (Vector3 point in taken)
                    nearest = Mathf.Min(nearest, FlatDistance(points[i], point));
                if (nearest > bestDistance)
                {
                    bestDistance = nearest + 0.001f;
                    best = i;
                }
            }
            return best;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return dx * dx + dz * dz;
        }

        private static Vector3 RoomMiddle(List<Vector2Int> room, float cell)
        {
            Vector3 middle = Vector3.zero;
            foreach (Vector2Int roomCell in room)
                middle += CellCentre(roomCell.x, roomCell.y, cell);
            return middle / room.Count;
        }

        /// <summary>The other cell along the doorway side of a 2 x 2 block.</summary>
        private static Vector2Int OtherHalf(StairBlock block, Vector2Int half, Vector2Int outward)
        {
            if (outward.x != 0)
                return half + (half.y == block.Min.y ? Vector2Int.up : Vector2Int.down);
            return half + (half.x == block.Min.x ? Vector2Int.right : Vector2Int.left);
        }

        /// <summary>A solid wall of the room, not in a clock cell and not taken yet.</summary>
        private static bool IsFreeWall(FloorGrid grid, HashSet<(Vector2Int, Vector2Int)> usedSlots, Vector2Int roomCell, Vector2Int direction)
        {
            return EdgeBetween(grid, roomCell, roomCell + direction) == FloorLayoutParser.Wall
                   && grid.Cells[roomCell.x, roomCell.y] != FloorLayoutParser.Clock
                   && !usedSlots.Contains((roomCell, direction));
        }

        /// <summary>The free wall slot of a room whose middle is nearest to <paramref name="near"/>.</summary>
        private static (Vector2Int cell, Vector2Int direction)? NearestFreeSlot(FloorGrid grid, List<Vector2Int> room, Vector3 near, HashSet<(Vector2Int, Vector2Int)> usedSlots, float cell)
        {
            (Vector2Int, Vector2Int)? best = null;
            float bestDistance = float.MaxValue;
            foreach (Vector2Int roomCell in room)
            {
                foreach (Vector2Int direction in WallDirections)
                {
                    if (!IsFreeWall(grid, usedSlots, roomCell, direction))
                        continue;
                    float distance = FlatDistance(SlotMiddle(roomCell, direction, cell), near);
                    if (distance < bestDistance - 0.001f)
                    {
                        bestDistance = distance;
                        best = (roomCell, direction);
                    }
                }
            }
            return best;
        }

        private static Vector3 SlotMiddle(Vector2Int roomCell, Vector2Int direction, float cell)
        {
            return CellCentre(roomCell.x, roomCell.y, cell) + new Vector3(direction.x, 0f, direction.y) * cell * 0.5f;
        }

        private static void MountPiece(Transform group, string piece, Vector2Int roomCell, Vector2Int direction, BuildingConfig config, StringBuilder signature)
        {
            WallMount(roomCell, direction, config.WallThickness, config.CellSize, out Vector3 position, out float rotation);
            Place(group, piece, position, rotation, signature);
        }

        /// <summary>
        /// Red emergency beacons, at most BeaconsPerFloor: beside every stair entrance (gates up and arrivals alike, so
        /// they never single out the real stairs), then in the two largest rooms. Each goes on the solid wall nearest its
        /// spot, never in a clock cell.
        /// </summary>
        private static void BuildBeacons(Transform floor, FloorPlan plan, BuildingConfig config, RoomMap rooms, HashSet<(Vector2Int, Vector2Int)> usedSlots, SceneLinks links, StringBuilder signature)
        {
            FloorGrid grid = plan.Grid;
            float cell = config.CellSize;
            Transform group = BlockoutGeometry.Group(floor, "Beacons");
            var roomsWithBeacon = new HashSet<int>();
            int placed = 0;

            bool TryPlace(List<Vector2Int> room, Vector3 near)
            {
                (Vector2Int cell, Vector2Int direction)? slot = NearestFreeSlot(grid, room, near, usedSlots, cell);
                if (!slot.HasValue)
                    return false;
                usedSlots.Add(slot.Value);
                MountPiece(group, ArchitectureKitBuilder.EmergencyBeacon, slot.Value.cell, slot.Value.direction, config, signature);
                roomsWithBeacon.Add(rooms.Ids[slot.Value.cell.x, slot.Value.cell.y]);
                links.Beacons++;
                placed++;
                return true;
            }

            foreach (StairBlock block in plan.StairsUp.Concat(plan.StairsArriving))
            {
                if (placed >= config.BeaconsPerFloor)
                    return;
                if (!FindEntry(grid, block, out _, out Vector2Int outside))
                    continue;
                List<Vector2Int> room = rooms.RoomOf(outside);
                if (room != null)
                    TryPlace(room, CellCentre(outside.x, outside.y, cell));
            }

            int extra = 0;
            foreach (int id in LargestRooms(rooms))
            {
                if (placed >= config.BeaconsPerFloor || extra >= 2)
                    return;
                if (!roomsWithBeacon.Contains(id) && TryPlace(rooms.Rooms[id], RoomMiddle(rooms.Rooms[id], cell)))
                    extra++;
            }
        }

        private static List<int> LargestRooms(RoomMap rooms)
        {
            return Enumerable.Range(0, rooms.Rooms.Count).OrderByDescending(id => rooms.Rooms[id].Count).ThenBy(id => id).ToList();
        }

        /// <summary>
        /// Indoor security fittings: an EXIT sign above and an alarm button beside every stair gate (real and dead-end
        /// alike); fire alarm panels and intercoms (alternating) beside the doors into the two largest rooms (corridors and
        /// halls); red warning strobes spread along corridor walls; industrial sirens in the largest rooms.
        /// </summary>
        private static void BuildEquipment(Transform floor, FloorPlan plan, BuildingConfig config, RoomMap rooms, List<DoorSlot> doors, HashSet<(Vector2Int, Vector2Int)> usedSlots, SceneLinks links, StringBuilder signature)
        {
            FloorGrid grid = plan.Grid;
            float cell = config.CellSize;
            Transform group = BlockoutGeometry.Group(floor, "Equipment");

            void Add(string piece, Vector3 position, float rotation)
            {
                Place(group, piece, position, rotation, signature);
                links.Equipment++;
            }

            foreach (StairBlock block in plan.StairsUp)
            {
                if (!FindEntry(grid, block, out Vector2Int gateHalf, out Vector2Int outside))
                    continue;
                Vector2Int outward = outside - gateHalf;
                Vector3 edgeMiddle = (CellCentre(gateHalf.x, gateHalf.y, cell) + CellCentre(outside.x, outside.y, cell)) * 0.5f;
                Add(ArchitectureKitBuilder.ExitSign, edgeMiddle + new Vector3(outward.x, 0f, outward.y) * 0.06f, YawFor(outward));

                Vector2Int other = OtherHalf(block, gateHalf, outward);
                Vector2Int otherOutside = other + outward;
                if (EdgeBetween(grid, other, otherOutside) == FloorLayoutParser.Wall && IsRoomCell(grid, otherOutside.x, otherOutside.y))
                {
                    WallMount(otherOutside, -outward, config.WallThickness, cell, out Vector3 position, out float rotation);
                    Vector2Int towardsGate = gateHalf - other;
                    Add(ArchitectureKitBuilder.AlarmButton, position + new Vector3(towardsGate.x, 0f, towardsGate.y) * 0.95f, rotation);
                }
            }

            var mainRooms = new HashSet<int>(LargestRooms(rooms).Take(2));
            int doorIndex = 0;
            foreach (DoorSlot door in doors)
            {
                if (!grid.IsInside(door.Front.x, door.Front.y) || !mainRooms.Contains(rooms.Ids[door.Front.x, door.Front.y]))
                    continue;
                Vector3 position = door.Position + Quaternion.Euler(0f, door.Rotation, 0f) * new Vector3(1.05f, 0f, config.WallThickness * 0.5f + 0.002f);
                Add(doorIndex % 2 == 0 ? ArchitectureKitBuilder.FireAlarmPanel : ArchitectureKitBuilder.Intercom, position, door.Rotation);
                doorIndex++;
            }

            var corridorSlots = new List<(Vector2Int cell, Vector2Int direction)>();
            foreach (KeyValuePair<Vector2Int, Vector2Int[]> corridor in CorridorCells(grid, rooms))
            {
                foreach (Vector2Int side in corridor.Value)
                {
                    if (IsFreeWall(grid, usedSlots, corridor.Key, side))
                        corridorSlots.Add((corridor.Key, side));
                }
            }
            List<Vector3> slotPoints = corridorSlots.Select(slot => SlotMiddle(slot.cell, slot.direction, cell)).ToList();
            var strobes = new List<Vector3>();
            for (int i = 0; i < config.StrobesPerFloor && slotPoints.Count > 0; i++)
            {
                int pick = strobes.Count == 0 ? 0 : FurthestFrom(slotPoints, strobes, 9f);
                if (pick < 0)
                    break;
                strobes.Add(slotPoints[pick]);
                usedSlots.Add(corridorSlots[pick]);
                MountPiece(group, ArchitectureKitBuilder.WarningStrobe, corridorSlots[pick].cell, corridorSlots[pick].direction, config, signature);
                links.Equipment++;
            }

            foreach (int id in LargestRooms(rooms).Take(config.SirensPerFloor))
            {
                (Vector2Int cell, Vector2Int direction)? slot = NearestFreeSlot(grid, rooms.Rooms[id], RoomMiddle(rooms.Rooms[id], cell), usedSlots, cell);
                if (!slot.HasValue)
                    continue;
                usedSlots.Add(slot.Value);
                MountPiece(group, ArchitectureKitBuilder.Siren, slot.Value.cell, slot.Value.direction, config, signature);
                links.Equipment++;
            }
        }

        /// <summary>Raised vehicle barriers at the yard's gateways; sweeping searchlights on the outer corners of the roof.</summary>
        private static void BuildOutdoorSecurity(Transform floor, FloorPlan plan, BuildingConfig config, SceneLinks links, StringBuilder signature)
        {
            if (!plan.Outdoor)
                return;
            FloorGrid grid = plan.Grid;
            float cell = config.CellSize;
            Transform group = BlockoutGeometry.Group(floor, "Equipment");
            for (int z = 0; z < grid.Depth; z++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    var here = new Vector2Int(x, z);
                    if (!grid.IsInside(x, z))
                        continue;
                    if (plan.IsAnnex)
                    {
                        foreach (Vector2Int next in new[] { here + Vector2Int.right, here + Vector2Int.up })
                        {
                            if (!grid.IsInside(next.x, next.y) || EdgeBetween(grid, here, next) != FloorLayoutParser.Door)
                                continue;
                            Vector3 position = (CellCentre(x, z, cell) + CellCentre(next.x, next.y, cell)) * 0.5f;
                            Place(group, ArchitectureKitBuilder.VehicleBarrier, position, YawFor(next - here), signature);
                            links.Equipment++;
                        }
                        continue;
                    }
                    foreach (Vector2Int corner in CornerSigns)
                    {
                        if (EdgeBetween(grid, here, here + new Vector2Int(corner.x, 0)) != FloorLayoutParser.Parapet
                            || EdgeBetween(grid, here, here + new Vector2Int(0, corner.y)) != FloorLayoutParser.Parapet)
                            continue;
                        const float inset = 0.8f;
                        Vector3 position = CellCentre(x, z, cell) + new Vector3(corner.x * (cell * 0.5f - inset), 0f, corner.y * (cell * 0.5f - inset));
                        Place(group, ArchitectureKitBuilder.Searchlight, position, Mathf.Repeat(Mathf.Atan2(corner.x, corner.y) * Mathf.Rad2Deg, 360f), signature);
                        links.Equipment++;
                    }
                }
            }
        }

        /// <summary>
        /// Hazard stripes in front of every stair gate (on the room side), outside the spawn exit and on both sides of
        /// outdoor gateways; yellow walking lines along the walls of corridors. All markings of a floor are merged into
        /// one mesh per material (FloorMeshes.asset), which keeps the scene small.
        /// </summary>
        private static void BuildMarkings(Transform floor, FloorPlan plan, BuildingConfig config, RoomMap rooms, SceneLinks links, StringBuilder signature)
        {
            FloorGrid grid = plan.Grid;
            float cell = config.CellSize;
            Transform group = BlockoutGeometry.Group(floor, "Markings");
            var batch = new MeshMerger.Batch();

            void Mark(string piece, Vector3 position, float rotation)
            {
                batch.AddObject(ArchitectureKitBuilder.LoadPiece(piece), Matrix4x4.TRS(position, Quaternion.Euler(0f, rotation, 0f), Vector3.one));
                AppendSignature(signature, group, piece, position, rotation);
                links.Markings++;
            }

            void Stripe(Vector2Int from, Vector2Int towards)
            {
                Vector3 position = (CellCentre(from.x, from.y, cell) + CellCentre(towards.x, towards.y, cell)) * 0.5f;
                Mark(ArchitectureKitBuilder.FloorHazard, position, YawFor(towards - from));
            }

            foreach (StairBlock block in plan.StairsUp)
            {
                if (FindEntry(grid, block, out Vector2Int inside, out Vector2Int outside))
                    Stripe(inside, outside);
            }
            foreach ((Vector2Int a, Vector2Int b) in ExitEdges(grid))
            {
                bool aInSpawn = plan.SpawnRoom.Contains(a);
                Stripe(aInSpawn ? a : b, aInSpawn ? b : a);
            }
            if (plan.Outdoor)
            {
                for (int z = 0; z < grid.Depth; z++)
                {
                    for (int x = 0; x < grid.Width; x++)
                    {
                        var here = new Vector2Int(x, z);
                        foreach (Vector2Int next in new[] { here + Vector2Int.right, here + Vector2Int.up })
                        {
                            if (!grid.IsInside(x, z) || !grid.IsInside(next.x, next.y) || EdgeBetween(grid, here, next) != FloorLayoutParser.Door)
                                continue;
                            if (IsRoomCell(grid, next.x, next.y))
                                Stripe(here, next);
                            if (IsRoomCell(grid, x, z))
                                Stripe(next, here);
                        }
                    }
                }
            }
            else
            {
                foreach (KeyValuePair<Vector2Int, Vector2Int[]> corridor in CorridorCells(grid, rooms))
                {
                    Vector2Int roomCell = corridor.Key;
                    foreach (Vector2Int side in corridor.Value)
                    {
                        char edge = EdgeBetween(grid, roomCell, roomCell + side);
                        if (edge != FloorLayoutParser.Wall && edge != FloorLayoutParser.BarsClosed && edge != FloorLayoutParser.BarsOpen && edge != FloorLayoutParser.Window)
                            continue;
                        // Lines along Z sit a fraction higher than lines along X so they do not flicker where they cross.
                        float lift = side.x != 0 ? 0.0005f : 0f;
                        Mark(ArchitectureKitBuilder.FloorLine, SlotMiddle(roomCell, side, cell) + Vector3.up * lift, YawFor(-side));
                    }
                }
            }

            if (!batch.IsEmpty)
                batch.Build(group, MeshMerger.FloorAssetPath, $"Markings_{plan.Layout.FloorId}");
        }

        /// <summary>
        /// Corridor cells (rooms 2-3 cells across and at least 4 cells and twice their width long) and their two long
        /// sides, in a fixed order.
        /// </summary>
        private static List<KeyValuePair<Vector2Int, Vector2Int[]>> CorridorCells(FloorGrid grid, RoomMap rooms)
        {
            var result = new List<KeyValuePair<Vector2Int, Vector2Int[]>>();
            foreach (List<Vector2Int> room in rooms.Rooms)
            {
                var cells = new HashSet<Vector2Int>(room);
                foreach (Vector2Int roomCell in room)
                {
                    int alongX = Run(grid, cells, roomCell, Vector2Int.right);
                    int alongZ = Run(grid, cells, roomCell, Vector2Int.up);
                    if (IsCorridor(alongZ, alongX))
                        result.Add(new KeyValuePair<Vector2Int, Vector2Int[]>(roomCell, new[] { Vector2Int.down, Vector2Int.up }));
                    else if (IsCorridor(alongX, alongZ))
                        result.Add(new KeyValuePair<Vector2Int, Vector2Int[]>(roomCell, new[] { Vector2Int.left, Vector2Int.right }));
                }
            }
            return result;
        }

        private static bool IsCorridor(int across, int along)
        {
            return across >= 2 && across <= 3 && along >= 4 && along >= 2 * across;
        }

        /// <summary>Number of room cells in a straight line through <paramref name="start"/> along an axis, joined by open edges.</summary>
        private static int Run(FloorGrid grid, HashSet<Vector2Int> room, Vector2Int start, Vector2Int axis)
        {
            int count = 1;
            foreach (Vector2Int step in new[] { axis, -axis })
            {
                Vector2Int current = start;
                while (room.Contains(current + step) && EdgeBetween(grid, current, current + step) == FloorLayoutParser.Open)
                {
                    current += step;
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// Stencilled floor-name signs above the doorway of every stair arrival (inside the stairwell, facing the
        /// arriving player, and outside it, facing the room; real and dead-end stairs alike) and inside the spawn exit.
        /// </summary>
        private static void BuildSigns(Transform floor, FloorPlan plan, BuildingConfig config, SceneLinks links, StringBuilder signature)
        {
            FloorGrid grid = plan.Grid;
            float cell = config.CellSize;
            bool any = plan.StairsArriving.Count > 0 || ExitEdges(grid).Any();
            if (!any)
                return;
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            if (font == null)
            {
                Debug.LogWarning("[BuildingBuilder] No TextMeshPro default font (import TMP Essential Resources); floor signs were skipped.");
                return;
            }

            Transform group = BlockoutGeometry.Group(floor, "Signs");
            string text = $"<size=160%>{plan.Layout.FloorId}</size>\n{plan.Layout.DisplayName.ToUpperInvariant()}";
            float wallThickness = plan.Outdoor ? config.YardWallThickness : config.WallThickness;
            float openingTop = plan.Outdoor ? config.YardGateHeight : config.DoorHeight + config.DoorFrameWidth;
            float bottom = openingTop + 0.12f;
            float top = config.WallHeight - 0.1f;

            void Sign(Vector2Int from, Vector2Int towards)
            {
                // Mounted on the wall face on the "towards" side of the edge, facing into that cell.
                Vector3 edgeMiddle = (CellCentre(from.x, from.y, cell) + CellCentre(towards.x, towards.y, cell)) * 0.5f;
                Vector2Int direction = towards - from;
                Vector3 position = edgeMiddle + new Vector3(direction.x, 0f, direction.y) * (wallThickness * 0.5f + 0.01f);
                PlaceSign(group, font, position, YawFor(direction), text, bottom, top, signature);
                links.Signs++;
            }

            foreach (StairBlock block in plan.StairsArriving)
            {
                if (!FindEntry(grid, block, out Vector2Int inside, out Vector2Int outside))
                    continue;
                Sign(outside, inside);
                Sign(inside, outside);
            }
            foreach ((Vector2Int a, Vector2Int b) in ExitEdges(grid))
            {
                bool aInSpawn = plan.SpawnRoom.Contains(a);
                Sign(aInSpawn ? b : a, aInSpawn ? a : b);
            }
        }

        private static void PlaceSign(Transform parent, TMP_FontAsset font, Vector3 position, float rotationY, string text, float bottom, float top, StringBuilder signature)
        {
            var sign = new GameObject("Sign");
            sign.transform.SetParent(parent, false);
            sign.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, rotationY, 0f));
            AddLabel(sign.transform, font, text, new Vector3(0f, (bottom + top) * 0.5f, 0f), new Vector2(2.6f, Mathf.Max(0.3f, top - bottom)), StencilYellow);
            AppendSignature(signature, parent, "Sign", position, rotationY);
        }

        private static readonly Color StencilBlack = new Color(0.05f, 0.05f, 0.05f, 0.92f);
        private static readonly Color StencilWhite = new Color(0.92f, 0.92f, 0.9f, 1f);
        private static readonly Color StencilYellow = new Color(0.95f, 0.74f, 0.08f, 1f);
        private static readonly Color StencilRed = new Color(0.86f, 0.07f, 0.05f, 1f);

        /// <summary>
        /// Stencilled text facing the parent's +Z (TextMeshPro reads from its local -Z side, so it is turned round),
        /// auto-sized to fit <paramref name="size"/> (m).
        /// </summary>
        private static TextMeshPro AddLabel(Transform parent, TMP_FontAsset font, string text, Vector3 centre, Vector2 size, Color colour)
        {
            var textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(parent, false);
            textObject.transform.SetLocalPositionAndRotation(centre, Quaternion.Euler(0f, 180f, 0f));
            var label = textObject.AddComponent<TextMeshPro>();
            label.rectTransform.sizeDelta = size;
            label.font = font;
            label.text = text;
            label.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            label.characterSpacing = 6f;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = 0.2f;
            label.fontSizeMax = 8f;
            label.color = colour;
            label.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return label;
        }

        /// <summary>
        /// Deterrent texts and markings: stencilled warning signs on corridor and hall walls (some on yellow or red
        /// plates), floor stencils in front of every stair gate and in corridors, number plates above prison cells, and
        /// lethal-force warnings on the yard walls and roof stair houses.
        /// </summary>
        private static void BuildWarnings(Transform floor, FloorPlan plan, BuildingConfig config, RoomMap rooms, HashSet<Vector2Int> covered, HashSet<(Vector2Int, Vector2Int)> usedSlots, SceneLinks links, StringBuilder signature)
        {
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            if (font == null)
                return;
            FloorGrid grid = plan.Grid;
            float cell = config.CellSize;
            float wallThickness = plan.Outdoor ? config.YardWallThickness : config.WallThickness;
            Transform group = BlockoutGeometry.Group(floor, "Warnings");
            Material yellowPlate = LoadKitMaterial(ArchitectureKitBuilder.LinePaintMaterial);
            Material redPlate = LoadKitMaterial(ArchitectureKitBuilder.RedPaintMaterial);
            Material darkPlate = LoadKitMaterial(ArchitectureKitBuilder.MetalMaterial);

            Transform Holder(string holderName, Vector3 position, Quaternion rotation)
            {
                var holder = new GameObject(holderName).transform;
                holder.SetParent(group, false);
                holder.SetLocalPositionAndRotation(position, rotation);
                AppendSignature(signature, group, holderName, position, rotation.eulerAngles.y);
                links.Signs++;
                return holder;
            }

            int plainSigns = 0;
            void WallSign(Vector2Int roomCell, Vector2Int direction, string text, float centreY, Vector2 size)
            {
                WallMount(roomCell, direction, wallThickness, cell, out Vector3 position, out float rotation);
                Transform holder = Holder("Warning", position, Quaternion.Euler(0f, rotation, 0f));
                string upper = text.ToUpperInvariant();
                Material plate = upper.StartsWith("WARNING") || upper.StartsWith("STOP") ? yellowPlate
                    : upper.StartsWith("RESTRICTED") || upper.StartsWith("AUTHORIZED") ? redPlate : null;
                // Plain stencils alternate red and yellow, which stand out on the pale walls.
                Color colour = plainSigns++ % 2 == 0 ? StencilRed : StencilYellow;
                if (plate != null)
                {
                    BlockoutGeometry.Box(holder, "Plate", new Vector3(-size.x * 0.5f - 0.06f, centreY - size.y * 0.5f - 0.05f, 0f),
                        new Vector3(size.x * 0.5f + 0.06f, centreY + size.y * 0.5f + 0.05f, 0.015f), plate, false);
                    colour = plate == redPlate ? StencilWhite : StencilBlack;
                }
                AddLabel(holder, font, text.Replace('|', '\n'), new Vector3(0f, centreY, 0.02f), size, colour);
            }

            void FloorText(Vector3 position, Vector2Int readTowards, string text, Vector2 size)
            {
                // Lying flat, readable by someone walking towards readTowards.
                Quaternion rotation = Quaternion.LookRotation(Vector3.down, new Vector3(readTowards.x, 0f, readTowards.y));
                Transform holder = Holder("FloorText", position + Vector3.up * 0.007f, rotation);
                AddLabel(holder, font, text.Replace('|', '\n'), Vector3.zero, size, StencilYellow).transform.localRotation = Quaternion.identity;
            }

            if (plan.Outdoor)
            {
                // Lethal-force warnings, spread over the outdoor walls.
                var slots = new List<(Vector2Int cell, Vector2Int direction)>();
                foreach (List<Vector2Int> room in rooms.Rooms)
                    foreach (Vector2Int roomCell in room)
                        foreach (Vector2Int direction in WallDirections)
                            if ((covered == null || !covered.Contains(roomCell)) && IsFreeWall(grid, usedSlots, roomCell, direction))
                                slots.Add((roomCell, direction));
                List<Vector3> points = slots.Select(slot => SlotMiddle(slot.cell, slot.direction, cell)).ToList();
                var taken = new List<Vector3>();
                for (int i = 0; i < config.OutdoorWarningSigns && points.Count > 0; i++)
                {
                    int pick = taken.Count == 0 ? 0 : FurthestFrom(points, taken, 15f);
                    if (pick < 0)
                        break;
                    taken.Add(points[pick]);
                    usedSlots.Add(slots[pick]);
                    WallSign(slots[pick].cell, slots[pick].direction, config.OutdoorWarningText, 2.4f, new Vector2(2.2f, 0.55f));
                }
                return;
            }

            // Wall warnings in corridors and the two largest rooms, spread out, texts in turn (offset per floor).
            var mainRooms = new HashSet<int>(LargestRooms(rooms).Take(2));
            var candidates = new List<(Vector2Int cell, Vector2Int direction)>();
            var seen = new HashSet<(Vector2Int, Vector2Int)>();
            foreach (KeyValuePair<Vector2Int, Vector2Int[]> corridor in CorridorCells(grid, rooms))
                foreach (Vector2Int side in corridor.Value)
                    if (IsFreeWall(grid, usedSlots, corridor.Key, side) && seen.Add((corridor.Key, side)))
                        candidates.Add((corridor.Key, side));
            foreach (int id in mainRooms)
                foreach (Vector2Int roomCell in rooms.Rooms[id])
                    foreach (Vector2Int direction in WallDirections)
                        if (IsFreeWall(grid, usedSlots, roomCell, direction) && seen.Add((roomCell, direction)))
                            candidates.Add((roomCell, direction));
            List<Vector3> candidatePoints = candidates.Select(slot => SlotMiddle(slot.cell, slot.direction, cell)).ToList();
            var placed = new List<Vector3>();
            int texts = config.WarningTexts.Count;
            for (int i = 0; i < config.WarningSignsPerFloor && texts > 0 && candidatePoints.Count > 0; i++)
            {
                int pick = placed.Count == 0 ? 0 : FurthestFrom(candidatePoints, placed, 9f);
                if (pick < 0)
                    break;
                placed.Add(candidatePoints[pick]);
                usedSlots.Add(candidates[pick]);
                string text = config.WarningTexts[(plan.LevelIndex * 5 + i) % texts];
                WallSign(candidates[pick].cell, candidates[pick].direction, text, 1.95f, new Vector2(2.3f, 0.55f));
            }

            // Floor stencils: in front of every stair gate (beyond the hazard stripes) and in two corridor cells.
            foreach (StairBlock block in plan.StairsUp)
            {
                if (!FindEntry(grid, block, out Vector2Int gateHalf, out Vector2Int outside))
                    continue;
                Vector2Int outward = outside - gateHalf;
                Vector3 edgeMiddle = (CellCentre(gateHalf.x, gateHalf.y, cell) + CellCentre(outside.x, outside.y, cell)) * 0.5f;
                FloorText(edgeMiddle + new Vector3(outward.x, 0f, outward.y) * 1.3f, -outward, config.GateFloorText, new Vector2(2.4f, 0.6f));
            }
            List<KeyValuePair<Vector2Int, Vector2Int[]>> corridors = CorridorCells(grid, rooms);
            List<Vector3> corridorPoints = corridors.Select(c => CellCentre(c.Key.x, c.Key.y, cell)).ToList();
            var stencils = new List<Vector3>();
            for (int i = 0; i < 2 && corridorPoints.Count > 0; i++)
            {
                int pick = stencils.Count == 0 ? 0 : FurthestFrom(corridorPoints, stencils, 12f);
                if (pick < 0)
                    break;
                stencils.Add(corridorPoints[pick]);
                // Read along the corridor (its long sides are corridor.Value).
                Vector2Int[] sides = corridors[pick].Value;
                Vector2Int along = sides[0].x == 0 ? Vector2Int.right : Vector2Int.up;
                FloorText(corridorPoints[pick], along, config.CorridorFloorText, new Vector2(2.4f, 0.6f));
            }

            // Cell numbers: a plate above the bars of every small barred room (a prison cell), on the corridor side.
            int number = 0;
            foreach (List<Vector2Int> room in rooms.Rooms)
            {
                if (room.Count > 2)
                    continue;
                foreach (Vector2Int roomCell in room)
                {
                    Vector2Int? front = null;
                    foreach (Vector2Int direction in WallDirections)
                    {
                        char edge = EdgeBetween(grid, roomCell, roomCell + direction);
                        if ((edge == FloorLayoutParser.BarsClosed || edge == FloorLayoutParser.BarsOpen) && IsRoomCell(grid, roomCell.x + direction.x, roomCell.y + direction.y))
                        {
                            front = direction;
                            break;
                        }
                    }
                    if (!front.HasValue)
                        continue;
                    number++;
                    Vector2Int outward = front.Value;
                    Vector3 position = SlotMiddle(roomCell, outward, cell) + new Vector3(outward.x, 0f, outward.y) * 0.06f;
                    Transform holder = Holder("CellNumber", position, Quaternion.Euler(0f, YawFor(outward), 0f));
                    float y = config.DoorHeight + 0.35f;
                    BlockoutGeometry.Box(holder, "Plate", new Vector3(-0.3f, y - 0.11f, -0.01f), new Vector3(0.3f, y + 0.11f, 0.01f), darkPlate, false);
                    AddLabel(holder, font, $"{plan.Layout.FloorId}-{number:00}", new Vector3(0f, y, 0.015f), new Vector2(0.52f, 0.17f), StencilWhite);
                    break;
                }
            }
        }

        private static Material LoadKitMaterial(string materialName)
        {
            return AssetDatabase.LoadAssetAtPath<Material>($"{ArchitectureKitBuilder.MaterialFolder}/{materialName}.mat");
        }

        /// <summary>The doorway of a 2 x 2 block: the block cell and the cell outside it on either side of that edge.</summary>
        private static bool FindEntry(FloorGrid grid, StairBlock block, out Vector2Int inside, out Vector2Int outside)
        {
            inside = outside = default;
            if (!block.Entry.HasValue)
                return false;
            Vector2Int min = block.Min;
            for (int i = 0; i < 2; i++)
            {
                switch (block.Entry.Value)
                {
                    case Side.South:
                        inside = new Vector2Int(min.x + i, min.y);
                        outside = inside + Vector2Int.down;
                        break;
                    case Side.North:
                        inside = new Vector2Int(min.x + i, min.y + 1);
                        outside = inside + Vector2Int.up;
                        break;
                    case Side.West:
                        inside = new Vector2Int(min.x, min.y + i);
                        outside = inside + Vector2Int.left;
                        break;
                    default:
                        inside = new Vector2Int(min.x + 1, min.y + i);
                        outside = inside + Vector2Int.right;
                        break;
                }
                if (FloorLayoutParser.IsDoor(EdgeBetween(grid, inside, outside)))
                    return true;
            }
            return false;
        }

        /// <summary>Position and rotation for something on the wall on the given side of a cell, facing into the cell.</summary>
        private static void WallMount(Vector2Int cell, Vector2Int direction, float wallThickness, float size, out Vector3 position, out float rotation)
        {
            float inset = size * 0.5f - wallThickness * 0.5f - 0.005f;
            position = CellCentre(cell.x, cell.y, size) + new Vector3(direction.x, 0f, direction.y) * inset;
            rotation = YawFor(-direction);
        }

        /// <summary>Y rotation that turns local +Z towards a grid direction.</summary>
        private static float YawFor(Vector2Int direction)
        {
            if (direction == Vector2Int.up) return 0f;
            if (direction == Vector2Int.right) return 90f;
            if (direction == Vector2Int.down) return 180f;
            return 270f;
        }

        private static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T found = root.GetComponentInChildren<T>(true);
                if (found != null)
                    return found;
            }
            return null;
        }

        private static void EnsurePlayer(Scene scene, Transform building)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<FirstPersonController>(true) != null)
                    return;
            }

            LayoutMarker spawn = null;
            foreach (LayoutMarker marker in building.GetComponentsInChildren<LayoutMarker>())
            {
                if (marker.Type == LayoutMarkerType.PlayerSpawn)
                {
                    spawn = marker;
                    break;
                }
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (spawn == null || prefab == null)
                return;

            var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab, GetOrCreateRoot(scene, LevelRootName));
            player.transform.SetPositionAndRotation(spawn.transform.position + Vector3.up * 0.05f, spawn.transform.rotation);
            Debug.Log("[BuildingBuilder] Placed the player at the spawn point under Level. Later rebuilds leave it where it is.");
        }

        // ---------------------------------------------------------------- Helpers

        private static void Place(Transform parent, string pieceName, Vector3 localPosition, float rotationY, StringBuilder signature)
        {
            GameObject prefab = ArchitectureKitBuilder.LoadPiece(pieceName);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.SetLocalPositionAndRotation(localPosition, Quaternion.Euler(0f, rotationY, 0f));
            AppendSignature(signature, parent, pieceName, localPosition, rotationY);
        }

        private static void PlaceStair(Transform parent, string pieceName, Vector2Int min, Side entry, float cell, StringBuilder signature)
        {
            // The core is entered from its local -Z side; rotate it so that side faces the doorway.
            float rotation = entry switch
            {
                Side.South => 0f,
                Side.North => 180f,
                Side.West => 90f,
                _ => 270f,
            };
            Vector3 centre = new Vector3((min.x + 1) * cell, 0f, (min.y + 1) * cell);
            Vector3 pivot = centre + Quaternion.Euler(0f, rotation, 0f) * new Vector3(-cell, 0f, -cell);
            Place(parent, pieceName, pivot, rotation, signature);
        }

        private static void AddMarker(Transform parent, LayoutMarkerType type, Vector3 localPosition, Quaternion rotation, StringBuilder signature)
        {
            var markerObject = new GameObject($"Marker_{type}");
            markerObject.transform.SetParent(parent, false);
            markerObject.transform.SetLocalPositionAndRotation(localPosition, rotation);
            var marker = markerObject.AddComponent<LayoutMarker>();
            var serialized = new SerializedObject(marker);
            serialized.FindProperty("type").enumValueIndex = (int)type;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AppendSignature(signature, parent, markerObject.name, localPosition, rotation.eulerAngles.y);
        }

        private static void AppendSignature(StringBuilder signature, Transform parent, string itemName, Vector3 position, float rotationY)
        {
            signature.Append(parent.parent.name).Append('|').Append(itemName).Append('|')
                .Append(position.ToString("F2", CultureInfo.InvariantCulture)).Append('|')
                .Append(Mathf.RoundToInt(rotationY)).Append('\n');
        }

        /// <param name="exterior">The edge lies between the building and the outside (its +Z side faces outward).</param>
        private static string PieceFor(char edge, bool outdoor, bool exterior)
        {
            switch (edge)
            {
                case FloorLayoutParser.Door:
                    if (outdoor)
                        return ArchitectureKitBuilder.WallYardDoor;
                    return exterior ? ArchitectureKitBuilder.WallDoorExterior : ArchitectureKitBuilder.WallDoor;
                case FloorLayoutParser.SpawnExit:
                    return ArchitectureKitBuilder.WallDoor;
                case FloorLayoutParser.Window:
                    return ArchitectureKitBuilder.WallWindow;
                case FloorLayoutParser.BarsClosed:
                    return ArchitectureKitBuilder.WallCellBars;
                case FloorLayoutParser.BarsOpen:
                    return ArchitectureKitBuilder.WallCellBarsOpen;
                case FloorLayoutParser.StairGate:
                    return ArchitectureKitBuilder.WallStairGate;
                case FloorLayoutParser.Railing:
                    return ArchitectureKitBuilder.WallRailing;
                case FloorLayoutParser.Parapet:
                    return ArchitectureKitBuilder.WallParapet;
                default:
                    if (outdoor)
                        return ArchitectureKitBuilder.WallYard;
                    return exterior ? ArchitectureKitBuilder.WallSolidExterior : ArchitectureKitBuilder.WallSolid;
            }
        }

        private static Vector3 CellCentre(int x, int z, float cell)
        {
            return new Vector3((x + 0.5f) * cell, 0f, (z + 0.5f) * cell);
        }

        private static void GetBlockSideEdges(FloorGrid grid, Vector2Int min, Side side, out char first, out char second)
        {
            switch (side)
            {
                case Side.South:
                    first = grid.EdgesAlongX[min.x, min.y];
                    second = grid.EdgesAlongX[min.x + 1, min.y];
                    break;
                case Side.North:
                    first = grid.EdgesAlongX[min.x, min.y + 2];
                    second = grid.EdgesAlongX[min.x + 1, min.y + 2];
                    break;
                case Side.West:
                    first = grid.EdgesAlongZ[min.x, min.y];
                    second = grid.EdgesAlongZ[min.x, min.y + 1];
                    break;
                default:
                    first = grid.EdgesAlongZ[min.x + 2, min.y];
                    second = grid.EdgesAlongZ[min.x + 2, min.y + 1];
                    break;
            }
        }

        /// <summary>The edge between two neighbouring cells.</summary>
        private static char EdgeBetween(FloorGrid grid, Vector2Int a, Vector2Int b)
        {
            if (b.x == a.x + 1) return grid.EdgesAlongZ[b.x, a.y];
            if (b.x == a.x - 1) return grid.EdgesAlongZ[a.x, a.y];
            if (b.y == a.y + 1) return grid.EdgesAlongX[a.x, b.y];
            return grid.EdgesAlongX[a.x, a.y];
        }

        /// <summary>Every 'E' edge, as the pair of cells on either side of it.</summary>
        private static IEnumerable<(Vector2Int, Vector2Int)> ExitEdges(FloorGrid grid)
        {
            for (int zLine = 1; zLine < grid.Depth; zLine++)
                for (int x = 0; x < grid.Width; x++)
                    if (grid.EdgesAlongX[x, zLine] == FloorLayoutParser.SpawnExit)
                        yield return (new Vector2Int(x, zLine - 1), new Vector2Int(x, zLine));
            for (int xLine = 1; xLine < grid.Width; xLine++)
                for (int z = 0; z < grid.Depth; z++)
                    if (grid.EdgesAlongZ[xLine, z] == FloorLayoutParser.SpawnExit)
                        yield return (new Vector2Int(xLine - 1, z), new Vector2Int(xLine, z));
        }

        private static List<Vector2Int> FloodFill(FloorGrid grid, Vector2Int start, bool[,] visited, System.Func<Vector2Int, Vector2Int, bool> canStep)
        {
            var result = new List<Vector2Int>();
            var queue = new Queue<Vector2Int>();
            visited[start.x, start.y] = true;
            queue.Enqueue(start);
            Vector2Int[] directions = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                result.Add(current);
                foreach (Vector2Int direction in directions)
                {
                    Vector2Int next = current + direction;
                    if (next.x < 0 || next.y < 0 || next.x >= grid.Width || next.y >= grid.Depth || visited[next.x, next.y])
                        continue;
                    if (!canStep(current, next))
                        continue;
                    visited[next.x, next.y] = true;
                    queue.Enqueue(next);
                }
            }
            return result;
        }

        internal static Transform GetOrCreateRoot(Scene scene, string rootName)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == rootName)
                    return root.transform;
            }
            var created = new GameObject(rootName);
            SceneManager.MoveGameObjectToScene(created, scene);
            return created.transform;
        }

        private static uint Fnv1a(string text)
        {
            uint hash = 2166136261;
            foreach (char character in text)
            {
                hash ^= character;
                hash *= 16777619;
            }
            return hash;
        }
    }
}
