using System.Collections.Generic;
using System.Linq;
using System.Text;
using BreakOut08.Environment;
using BreakOut08.Items;
using BreakOut08.Player;
using UnityEditor;
using UnityEngine;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Phase 15: supplies and checkpoints.
    /// - Supplies (medkits, primary and pistol ammunition) go into side rooms by room type, a set number per floor
    ///   (BuildingConfig), spread over different rooms. Each one stands on a low furniture surface (a desk, counter or
    ///   table between 0.4 and 1.3 m) of its room, or on the floor in front of a free wall when there is none.
    /// - A sealed pocket of type "storage" (a "supplies" pocket at the top of a dead-end stair) gets one of each.
    /// - A checkpoint trigger stands in the cell in front of every stair arrival (except arrivals into sealed pockets),
    ///   facing into the room, so the respawn point is the floor's entry.
    /// Nothing goes into the spawn room, corridors or prison cells.
    /// </summary>
    public static partial class BuildingBuilder
    {
        private static readonly string[] MedkitRooms = { "medical", "lab", "storage", "guardroom", "office", "showers", "lounge", "kitchen", "utility", "meeting", "laundry", "warden", "security", "checkpoint", "mess", "armoury", "hall" };
        private static readonly string[] AmmoRooms = { "armoury", "guardroom", "security", "checkpoint", "storage", "warden", "office", "utility", "lounge", "meeting", "laundry", "kitchen", "mess", "medical", "lab", "showers", "hall" };

        private const float SurfaceMin = 0.4f;
        private const float SurfaceMax = 1.3f;

        private static void PlaceSupplies(Transform floor, FloorPlan plan, BuildingConfig config, RoomMap rooms, HashSet<(Vector2Int, Vector2Int)> usedSlots, SceneLinks links, StringBuilder signature)
        {
            FloorGrid grid = plan.Grid;
            float cell = config.CellSize;
            var prefabs = new Dictionary<Pickup.Kind, GameObject>();
            foreach (Pickup.Kind kind in new[] { Pickup.Kind.Medkit, Pickup.Kind.PrimaryAmmo, Pickup.Kind.PistolAmmo })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HealthSetupMenu.PickupPrefabPath(kind));
                if (prefab == null)
                {
                    if (!links.WarnedSupplies)
                        Debug.LogWarning("[BuildingBuilder] No pickup prefabs yet; run BreakOut08 > Phase 15 > Set Up Health.");
                    links.WarnedSupplies = true;
                    return;
                }
                prefabs[kind] = prefab;
            }

            Transform group = BlockoutGeometry.Group(floor, "Supplies");
            Transform props = floor.Find("Props");
            Physics.SyncTransforms();
            string[] types = RoomTypesOf(plan, rooms);
            HashSet<Vector2Int> keepClear = KeepClearCells(plan, rooms);
            var taken = new List<Vector3>();
            var roomUses = new int[rooms.Rooms.Count];

            void Put(Pickup.Kind kind, int roomId)
            {
                if (!FindSupplySpot(floor, grid, rooms.Rooms[roomId], props, keepClear, usedSlots, taken, cell, out Vector3 position, out float rotation))
                    return;
                taken.Add(position);
                roomUses[roomId]++;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[kind], group);
                instance.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, rotation, 0f));
                AppendSignature(signature, group, prefabs[kind].name, position, rotation);
                links.Supplies++;
            }

            var pockets = new HashSet<int>();
            for (int id = 0; id < rooms.Rooms.Count; id++)
            {
                if (!IsPocket(grid, rooms.Rooms[id]))
                    continue;
                pockets.Add(id);
                if (types[id] == "storage")
                {
                    Put(Pickup.Kind.Medkit, id);
                    Put(Pickup.Kind.PrimaryAmmo, id);
                    Put(Pickup.Kind.PistolAmmo, id);
                }
            }

            // The rest by room type: first the best-suited rooms, each room used once before any is used again.
            void Spread(Pickup.Kind kind, int count, string[] preferred)
            {
                List<int> candidates = Enumerable.Range(0, rooms.Rooms.Count)
                    .Where(id => types[id] != null && types[id] != CorridorType && types[id] != CellType && types[id] != "empty" && !pockets.Contains(id))
                    .OrderBy(id => System.Array.IndexOf(preferred, types[id]) < 0 ? preferred.Length : System.Array.IndexOf(preferred, types[id]))
                    .ThenBy(id => id)
                    .ToList();
                for (int placed = 0; placed < count && candidates.Count > 0; placed++)
                {
                    int best = candidates.OrderBy(id => roomUses[id]).ThenBy(candidates.IndexOf).First();
                    int before = links.Supplies;
                    Put(kind, best);
                    if (links.Supplies == before)
                        candidates.Remove(best);
                }
            }

            Spread(Pickup.Kind.Medkit, config.MedkitsOn(plan.LevelIndex), MedkitRooms);
            Spread(Pickup.Kind.PrimaryAmmo, config.PrimaryAmmoOn(plan.LevelIndex), AmmoRooms);
            Spread(Pickup.Kind.PistolAmmo, config.PistolAmmoOn(plan.LevelIndex), AmmoRooms);
        }

        /// <summary>
        /// A spot for a supply in a room: on top of a low furniture surface (a downward ray onto the prop's blocker),
        /// else on the floor 0.55 m from the middle of a free solid wall in a cell with no furniture.
        /// </summary>
        private static bool FindSupplySpot(Transform floor, FloorGrid grid, List<Vector2Int> room, Transform props, HashSet<Vector2Int> keepClear,
                                           HashSet<(Vector2Int, Vector2Int)> usedSlots, List<Vector3> taken, float cell, out Vector3 position, out float rotation)
        {
            bool Free(Vector3 local) => taken.All(other => (other - local).sqrMagnitude > 0.8f * 0.8f);

            var roomCells = new HashSet<Vector2Int>(room);
            if (props != null)
            {
                foreach (Transform prop in props.Cast<Transform>().OrderBy(p => p.localPosition.z).ThenBy(p => p.localPosition.x))
                {
                    var at = new Vector2Int(Mathf.FloorToInt(prop.localPosition.x / cell), Mathf.FloorToInt(prop.localPosition.z / cell));
                    if (!roomCells.Contains(at))
                        continue;
                    foreach (float side in new[] { 0.35f, -0.35f, 0f })
                    {
                        // Props face into the room along local +Z; their surfaces lie between the wall and about 0.9 m out.
                        Vector3 local = prop.localPosition + prop.localRotation * new Vector3(side, 0f, 0.4f);
                        if (!Free(local))
                            continue;
                        Vector3 origin = floor.TransformPoint(local + Vector3.up * (SurfaceMax + 0.05f));
                        if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, SurfaceMax + 0.05f - SurfaceMin, ~0, QueryTriggerInteraction.Ignore)
                            || !hit.collider.transform.IsChildOf(prop))
                            continue;
                        position = floor.InverseTransformPoint(hit.point);
                        rotation = prop.localEulerAngles.y;
                        return true;
                    }
                }
            }

            foreach (Vector2Int roomCell in room.OrderBy(c => c.y).ThenBy(c => c.x))
            {
                if (keepClear.Contains(roomCell))
                    continue;
                foreach (Vector2Int direction in WallDirections)
                {
                    if (!IsFreeWall(grid, usedSlots, roomCell, direction))
                        continue;
                    Vector3 local = SlotMiddle(roomCell, direction, cell) - new Vector3(direction.x, 0f, direction.y) * 0.55f;
                    if (!Free(local))
                        continue;
                    Vector3 centre = floor.TransformPoint(local + Vector3.up * 0.5f);
                    if (Physics.CheckBox(centre, new Vector3(0.25f, 0.25f, 0.25f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                        continue;
                    position = local;
                    rotation = YawFor(-direction);
                    return true;
                }
            }
            position = default;
            rotation = 0f;
            return false;
        }

        /// <summary>Phase 16: tells every stair gate of a floor which floor it is on (for messages and F4).</summary>
        private static void SetUpGates(Transform floor, string floorId, SceneLinks links, StringBuilder signature)
        {
            foreach (Environment.StairGate gate in floor.GetComponentsInChildren<Environment.StairGate>(true))
            {
                var serialized = new SerializedObject(gate);
                serialized.FindProperty("floorId").stringValue = floorId;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>
        /// Phase 16: a key board (Prefabs/Props/Key_Board) for every stair gate, on a free solid wall of the room in front
        /// of it, preferably a cell or two away so trying the keys means walking back and forth, with a normal ceiling
        /// lamp 0.9 m in front of it. Each board is linked to its gate; real and dead-end gates are treated alike.
        /// </summary>
        private static void PlaceKeyBoards(Transform floor, FloorPlan plan, BuildingConfig config, RoomMap rooms, HashSet<(Vector2Int, Vector2Int)> usedSlots, SceneLinks links, StringBuilder signature)
        {
            if (plan.StairsUp.Count == 0)
                return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KeySetupMenu.BoardPrefabPath);
            if (prefab == null)
            {
                if (!links.WarnedKeys)
                    Debug.LogWarning("[BuildingBuilder] No key board prefab yet; run BreakOut08 > Phase 16 > Set Up Keys (the stair gates cannot be opened without it).");
                links.WarnedKeys = true;
                return;
            }

            FloorGrid grid = plan.Grid;
            float cell = config.CellSize;
            Environment.StairGate[] gates = floor.GetComponentsInChildren<Environment.StairGate>(true);
            Transform group = BlockoutGeometry.Group(floor, "Key_Boards");
            foreach (StairBlock block in plan.StairsUp)
            {
                if (!FindEntry(grid, block, out Vector2Int inside, out Vector2Int outside))
                    continue;
                Vector3 entry = floor.TransformPoint((CellCentre(inside.x, inside.y, cell) + CellCentre(outside.x, outside.y, cell)) * 0.5f);
                Environment.StairGate gate = gates.OrderBy(g => (g.transform.parent.position - entry).sqrMagnitude).FirstOrDefault();
                if (gate == null || !FindBoardWall(grid, rooms, usedSlots, outside, outside - inside, out Vector2Int wallCell, out Vector2Int wall))
                {
                    Debug.LogWarning($"[BuildingBuilder] {plan.Layout.FloorId}: no free wall for the key board of the stair at ({block.Min.x}, {block.Min.y}); its gate cannot be opened.");
                    continue;
                }
                usedSlots.Add((wallCell, wall));
                Vector3 position = SlotMiddle(wallCell, wall, cell) - new Vector3(wall.x, 0f, wall.y) * (config.WallThickness * 0.5f + 0.005f) + Vector3.up * KeySetupMenu.BoardHeight;
                float rotation = YawFor(-wall);
                var board = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
                board.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, rotation, 0f));
                var settings = new SerializedObject(board.GetComponent<Environment.KeyBoard>());
                settings.FindProperty("gate").objectReferenceValue = gate;
                settings.ApplyModifiedPropertiesWithoutUndo();
                AppendSignature(signature, group, "Key_Board", position, rotation);
                links.KeyBoards++;

                // The normal white ceiling lamp just in front of the board, so the keys can be seen (unless the cell already has a lamp).
                if (grid.Cells[wallCell.x, wallCell.y] != FloorLayoutParser.Lamp)
                {
                    Transform lamps = floor.Find("Lamps");
                    if (lamps == null)
                        lamps = BlockoutGeometry.Group(floor, "Lamps");
                    Vector3 lampPosition = SlotMiddle(wallCell, wall, cell) - new Vector3(wall.x, 0f, wall.y) * 0.9f;
                    Place(lamps, ArchitectureKitBuilder.CeilingLamp, lampPosition, YawFor(wall), signature);
                }
            }
        }

        /// <summary>
        /// The nearest free solid wall of a room, walking outward from <paramref name="start"/> through the room's open
        /// edges. Walls at least <paramref name="minSteps"/> cells away are preferred (a key board should take a few
        /// steps from its gate); nearer ones are used only when the room has nothing further. Ties go to the walls in
        /// <paramref name="preferred"/> order.
        /// </summary>
        private static bool FindWallNear(FloorGrid grid, RoomMap rooms, HashSet<(Vector2Int, Vector2Int)> usedSlots, Vector2Int start, int minSteps, Vector2Int[] preferred, out Vector2Int cell, out Vector2Int wall)
        {
            cell = wall = default;
            int room = RoomIdAt(grid, rooms, start);
            if (room < 0)
                return false;
            var steps = new Dictionary<Vector2Int, int> { [start] = 0 };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            (Vector2Int cell, Vector2Int wall)? best = null;
            int bestScore = int.MaxValue;
            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                int distance = steps[current];
                int score = (distance < minSteps ? 100 + (minSteps - distance) : distance) * 10;
                for (int i = 0; i < preferred.Length; i++)
                {
                    if (score + i < bestScore && IsFreeWall(grid, usedSlots, current, preferred[i]))
                    {
                        bestScore = score + i;
                        best = (current, preferred[i]);
                    }
                }
                foreach (Vector2Int direction in WallDirections)
                {
                    Vector2Int next = current + direction;
                    if (steps.ContainsKey(next) || RoomIdAt(grid, rooms, next) != room || EdgeBetween(grid, current, next) != FloorLayoutParser.Open)
                        continue;
                    steps[next] = distance + 1;
                    queue.Enqueue(next);
                }
            }
            if (!best.HasValue)
                return false;
            cell = best.Value.cell;
            wall = best.Value.wall;
            return true;
        }

        /// <summary>A free solid wall for a gate's key board: in the room in front of the gate, preferably 1–3 cells away.</summary>
        private static bool FindBoardWall(FloorGrid grid, RoomMap rooms, HashSet<(Vector2Int, Vector2Int)> usedSlots, Vector2Int front, Vector2Int facing, out Vector2Int cell, out Vector2Int wall)
        {
            var side = new Vector2Int(facing.y, -facing.x);
            return FindWallNear(grid, rooms, usedSlots, front, 1, new[] { side, -side, facing, -facing }, out cell, out wall);
        }

        /// <summary>A sealed pocket: every doorway of the room leads into a stair arrival.</summary>
        private static bool IsPocket(FloorGrid grid, List<Vector2Int> room)
        {
            bool any = false;
            foreach (Vector2Int roomCell in room)
            {
                foreach (Vector2Int direction in WallDirections)
                {
                    Vector2Int next = roomCell + direction;
                    if (!FloorLayoutParser.IsDoor(EdgeBetween(grid, roomCell, next)))
                        continue;
                    if (grid.Cell(next.x, next.y) != FloorLayoutParser.StairArrival)
                        return false;
                    any = true;
                }
            }
            return any;
        }

        /// <summary>A checkpoint trigger in front of every stair arrival that leads onto the floor (not into a pocket).</summary>
        private static void BuildCheckpoints(Transform floor, FloorPlan plan, BuildingConfig config, RoomMap rooms, SceneLinks links, StringBuilder signature)
        {
            FloorGrid grid = plan.Grid;
            float cell = config.CellSize;
            Transform group = null;
            foreach (StairBlock block in plan.StairsArriving)
            {
                if (!FindEntry(grid, block, out Vector2Int inside, out Vector2Int outside))
                    continue;
                List<Vector2Int> room = RoomIdAt(grid, rooms, outside) >= 0 ? rooms.RoomOf(outside) : null;
                if (room == null || IsPocket(grid, room))
                    continue;
                if (group == null)
                    group = BlockoutGeometry.Group(floor, "Checkpoints");

                Vector3 position = CellCentre(outside.x, outside.y, cell);
                float rotation = YawFor(outside - inside);
                var checkpoint = new GameObject("Checkpoint");
                checkpoint.transform.SetParent(group, false);
                checkpoint.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, rotation, 0f));
                var box = checkpoint.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(cell - 0.2f, 2.2f, cell - 0.2f);
                box.center = new Vector3(0f, 1.1f, 0f);
                checkpoint.AddComponent<CheckpointTrigger>();
                AppendSignature(signature, group, "Checkpoint", position, rotation);
                links.Checkpoints++;
            }
        }
    }
}
