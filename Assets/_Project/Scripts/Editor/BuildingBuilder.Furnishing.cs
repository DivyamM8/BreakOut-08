using System.Collections.Generic;
using System.Linq;
using System.Text;
using BreakOut08.Environment;
using UnityEditor;
using UnityEngine;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Phase 12: furnishes every indoor room by its type (decision 50). Types come from "@room x z type" lines in the
    /// layouts; prison cells, corridors and the spawn room are recognised automatically. Props come from PropKitBuilder.
    ///
    /// Rules that keep the floor playable:
    /// - Wall props stand against solid walls, at most one per cell, never in a cell next to a doorway, gate, open cell
    ///   door or stair block, never in clock cells, never on wall slots taken by signs or fittings.
    /// - Centre props only go in cells open on all four sides, never on the shortest paths between a room's doorways,
    ///   and only if every doorway of the room can still reach every other one.
    /// - Barricades close one row of a wide corridor at most, with the same doorway check.
    /// - The spawn room stays empty (the weapon selection, open question 6, comes later).
    /// </summary>
    public static partial class BuildingBuilder
    {
        private sealed class RoomRule
        {
            public string[] Wall = new string[0];
            public float Fill;
            public string[] Centre = new string[0];
            public int CentreMax;
            public int Papers;
            public int Fallen;
        }

        private const string CellType = "cell";
        private const string CorridorType = "corridor";
        private const string CheckpointType = "checkpoint";

        private static readonly Dictionary<string, RoomRule> RoomRules = new Dictionary<string, RoomRule>
        {
            ["empty"] = new RoomRule(),
            ["hall"] = new RoomRule { Wall = new[] { "Bench", "Vending_Machine", "Notice_Board" }, Fill = 0.15f, Papers = 1 },
            [CorridorType] = new RoomRule { Wall = new[] { "Bench", "Notice_Board" }, Fill = 0.06f },
            ["office"] = new RoomRule { Wall = new[] { "Desk", "Filing_Cabinet", "Bookshelf", "Notice_Board" }, Fill = 0.5f, Papers = 1, Fallen = 1 },
            ["warden"] = new RoomRule { Wall = new[] { "Bookshelf", "Filing_Cabinet", "Bookshelf", "Notice_Board" }, Fill = 0.45f, Centre = new[] { "Warden_Desk" }, CentreMax = 1, Papers = 1 },
            ["security"] = new RoomRule { Wall = new[] { "CCTV_Monitor_Wall", "Control_Panel", "Surveillance_Rack" }, Fill = 0.6f, Papers = 1, Fallen = 1 },
            ["armoury"] = new RoomRule { Wall = new[] { "Weapon_Locker", "Ammo_Cabinet", "Tactical_Rack", "Riot_Shield_Rack" }, Fill = 0.8f, Centre = new[] { "Crate_Stack" }, CentreMax = 1 },
            [CheckpointType] = new RoomRule { Wall = new[] { "Guard_Desk", "Filing_Cabinet" }, Fill = 0.25f, Papers = 1 },
            ["guardroom"] = new RoomRule { Wall = new[] { "Locker_Row", "Bunk_Bed", "Bench", "Locker_Row" }, Fill = 0.6f, Centre = new[] { "Table_Chairs" }, CentreMax = 1, Fallen = 1 },
            ["medical"] = new RoomRule { Wall = new[] { "Medical_Bed", "Medical_Bed", "Medicine_Cabinet" }, Fill = 0.6f, Centre = new[] { "Gurney" }, CentreMax = 1 },
            ["lab"] = new RoomRule { Wall = new[] { "Lab_Counter", "Medicine_Cabinet", "Biohazard_Drums", "Shelving_Unit" }, Fill = 0.6f, Centre = new[] { "Lab_Table" }, CentreMax = 2, Papers = 1 },
            ["storage"] = new RoomRule { Wall = new[] { "Shelving_Unit", "Crates", "Shelving_Unit", "Barrels" }, Fill = 0.8f, Centre = new[] { "Crate_Stack" }, CentreMax = 2 },
            ["mess"] = new RoomRule { Wall = new[] { "Serving_Counter", "Vending_Machine", "Bench" }, Fill = 0.2f, Centre = new[] { "Mess_Table" }, CentreMax = 6, Fallen = 1 },
            ["kitchen"] = new RoomRule { Wall = new[] { "Kitchen_Counter", "Fridge", "Shelving_Unit", "Kitchen_Counter" }, Fill = 0.8f, Centre = new[] { "Prep_Table" }, CentreMax = 1 },
            ["showers"] = new RoomRule { Wall = new[] { "Shower_Stall", "Shower_Stall", "Locker_Row" }, Fill = 0.7f, Centre = new[] { "Bench_Free" }, CentreMax = 1 },
            ["laundry"] = new RoomRule { Wall = new[] { "Washing_Machines", "Washing_Machines", "Shelving_Unit" }, Fill = 0.7f, Centre = new[] { "Laundry_Cart" }, CentreMax = 2 },
            ["utility"] = new RoomRule { Wall = new[] { "Electrical_Cabinet", "Surveillance_Rack", "Barrels" }, Fill = 0.6f, Centre = new[] { "Generator" }, CentreMax = 1 },
            ["meeting"] = new RoomRule { Wall = new[] { "Notice_Board", "Filing_Cabinet" }, Fill = 0.25f, Centre = new[] { "Meeting_Table" }, CentreMax = 2, Papers = 1 },
            ["lounge"] = new RoomRule { Wall = new[] { "Vending_Machine", "Bench", "Notice_Board" }, Fill = 0.3f, Centre = new[] { "Table_Chairs" }, CentreMax = 2, Fallen = 1 },
        };

        private static IEnumerable<string> KnownRoomTypes => RoomRules.Keys.Append(CellType);

        private static bool IsKnownRoomType(string type) => type == CellType || RoomRules.ContainsKey(type);

        private static void Furnish(Transform floor, FloorPlan plan, BuildingConfig config, RoomMap rooms, HashSet<(Vector2Int, Vector2Int)> usedSlots, SceneLinks links, StringBuilder signature)
        {
            FloorGrid grid = plan.Grid;
            float cell = config.CellSize;
            Transform group = BlockoutGeometry.Group(floor, "Props");

            void Prop(string propName, Vector3 position, float rotation)
            {
                GameObject prefab = PropKitBuilder.Load(propName);
                if (prefab == null)
                    return;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
                instance.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, rotation, 0f));
                AppendSignature(signature, group, propName, position, rotation);
                links.Props++;
            }

            string[] types = RoomTypesOf(plan, rooms);
            var corridorCells = new HashSet<Vector2Int>(CorridorCells(grid, rooms).Select(pair => pair.Key));
            var corridorSides = CorridorCells(grid, rooms).ToDictionary(pair => pair.Key, pair => pair.Value);
            HashSet<Vector2Int> keepClear = KeepClearCells(plan, rooms);
            var wallPropCells = new HashSet<Vector2Int>();

            // Barricades first: across one row of wide corridors, spread out.
            var barricades = new List<Vector3>();
            foreach (Vector2Int candidate in corridorCells.OrderBy(c => c.y).ThenBy(c => c.x))
            {
                if (barricades.Count >= config.BarricadesPerFloor)
                    break;
                int id = rooms.Ids[candidate.x, candidate.y];
                if (types[id] != CorridorType || keepClear.Contains(candidate))
                    continue;
                Vector3 centre = CellCentre(candidate.x, candidate.y, cell);
                if (barricades.Any(other => FlatDistance(other, centre) < 15f * 15f))
                    continue;
                // The barricade closes this cell's row only: the neighbouring row across the corridor must stay open.
                Vector2Int[] sides = corridorSides[candidate];
                bool otherRowOpen = sides.Any(side => rooms.Ids[candidate.x, candidate.y] == RoomIdAt(grid, rooms, candidate + side)
                                                      && EdgeBetween(grid, candidate, candidate + side) == FloorLayoutParser.Open);
                if (!otherRowOpen || !DoorsStayConnected(grid, rooms.Rooms[id], DoorCells(grid, rooms, rooms.Rooms[id]), new HashSet<Vector2Int> { candidate }))
                    continue;
                barricades.Add(centre);
                wallPropCells.Add(candidate);
                keepClear.Add(candidate);
                Prop("Police_Barricade", centre, sides[0].x == 0 ? 90f : 0f);
            }

            for (int id = 0; id < rooms.Rooms.Count; id++)
            {
                string type = types[id];
                if (type == null)
                    continue;
                List<Vector2Int> room = rooms.Rooms[id];
                if (type == CellType)
                {
                    FurnishCell(grid, room, usedSlots, cell, Prop);
                    continue;
                }
                RoomRule rule = RoomRules[type];
                Vector3 middle = RoomMiddle(room, cell);
                List<Vector2Int> doors = DoorCells(grid, rooms, room);
                HashSet<Vector2Int> paths = PathCells(grid, room, doors);

                // Wall props, spread evenly over the eligible cells.
                float fill = rule.Fill * config.FurnishingDensity;
                float carry = 0.5f;
                int next = 0;
                if (rule.Wall.Length > 0 && fill > 0f)
                {
                    foreach (Vector2Int roomCell in room.OrderBy(c => c.y).ThenBy(c => c.x))
                    {
                        if (keepClear.Contains(roomCell) || wallPropCells.Contains(roomCell))
                            continue;
                        Vector2Int? wall = BestWall(grid, usedSlots, roomCell, middle, cell);
                        if (!wall.HasValue)
                            continue;
                        carry += fill;
                        if (carry < 1f)
                            continue;
                        carry -= 1f;
                        usedSlots.Add((roomCell, wall.Value));
                        wallPropCells.Add(roomCell);
                        Prop(rule.Wall[next++ % rule.Wall.Length], SlotMiddle(roomCell, wall.Value, cell), YawFor(-wall.Value));
                    }
                }

                // Centre props in cells open on all sides, off the paths, keeping every doorway reachable.
                var blocked = new HashSet<Vector2Int>();
                Vector2Int size = RoomSize(room);
                float centreRotation = size.x >= size.y ? 0f : 90f;
                if (rule.Centre.Length > 0 && rule.CentreMax > 0)
                {
                    List<Vector2Int> interior = room.Where(c => IsInterior(grid, rooms, id, c) && !keepClear.Contains(c) && !paths.Contains(c)).ToList();
                    List<Vector3> points = interior.Select(c => CellCentre(c.x, c.y, cell)).ToList();
                    int placed = 0;
                    foreach (int i in SpreadOut(points, middle, interior.Count, true))
                    {
                        if (placed >= rule.CentreMax)
                            break;
                        // Keep a free cell between centre props, so rows of tables can be walked between.
                        if (blocked.Any(other => Mathf.Abs(other.x - interior[i].x) <= 1 && Mathf.Abs(other.y - interior[i].y) <= 1 && (other.x == interior[i].x || other.y == interior[i].y) && type != "mess"))
                            continue;
                        blocked.Add(interior[i]);
                        if (!DoorsStayConnected(grid, room, doors, blocked))
                        {
                            blocked.Remove(interior[i]);
                            continue;
                        }
                        Prop(rule.Centre[placed % rule.Centre.Length], points[i], centreRotation);
                        placed++;
                    }
                }

                // A metal detector on a checkpoint's path, walked through along the path.
                if (type == CheckpointType)
                {
                    foreach (Vector2Int pathCell in room.Where(c => paths.Contains(c) && !doors.Contains(c)))
                    {
                        Vector2Int? along = WalkDirection(grid, room, paths, pathCell);
                        if (!along.HasValue)
                            continue;
                        Prop("Metal_Detector", CellCentre(pathCell.x, pathCell.y, cell), YawFor(along.Value));
                        blocked.Add(pathCell);
                        break;
                    }
                }

                // Story clutter: scattered papers and knocked-over chairs in free cells.
                List<Vector2Int> free = room.Where(c => !blocked.Contains(c) && !wallPropCells.Contains(c) && !doors.Contains(c) && !keepClear.Contains(c)).ToList();
                for (int i = 0; i < rule.Papers && i < free.Count; i++)
                {
                    Vector2Int at = free[(i * 7 + id) % free.Count];
                    Prop("Papers", CellCentre(at.x, at.y, cell) + new Vector3(0.3f, 0f, -0.2f), (id * 37 + i * 90) % 360);
                }
                List<Vector2Int> offPath = free.Where(c => !paths.Contains(c)).ToList();
                for (int i = 0; i < rule.Fallen && i < offPath.Count; i++)
                {
                    Vector2Int at = offPath[(i * 5 + id * 3) % offPath.Count];
                    Prop("Chair_Overturned", CellCentre(at.x, at.y, cell) + new Vector3(-0.4f, 0f, 0.3f), (id * 53) % 360);
                }
            }
        }

        /// <summary>Type of every room: its '@room' line, else cell / corridor / none (the spawn room stays empty).</summary>
        private static string[] RoomTypesOf(FloorPlan plan, RoomMap rooms)
        {
            FloorGrid grid = plan.Grid;
            var types = new string[rooms.Rooms.Count];
            foreach ((Vector2Int at, string type, int line) in grid.RoomTypes)
            {
                int id = RoomIdAt(grid, rooms, at);
                if (id < 0)
                    continue;
                if (types[id] != null && types[id] != type)
                    Debug.LogWarning($"[BuildingBuilder] {plan.Layout.FloorId} line {line}: the room at ({at.x}, {at.y}) is already '{types[id]}'; '{type}' ignored.");
                else
                    types[id] = type;
            }

            var corridorCells = new HashSet<Vector2Int>(CorridorCells(grid, rooms).Select(pair => pair.Key));
            for (int id = 0; id < rooms.Rooms.Count; id++)
            {
                List<Vector2Int> room = rooms.Rooms[id];
                if (room.Any(c => plan.SpawnRoom.Contains(c)))
                {
                    types[id] = null;
                    continue;
                }
                if (types[id] != null)
                    continue;
                if (room.Count <= 2 && room.Any(c => WallDirections.Any(d => IsBars(EdgeBetween(grid, c, c + d)))))
                    types[id] = CellType;
                else if (room.Count(corridorCells.Contains) * 2 >= room.Count)
                    types[id] = CorridorType;
            }
            return types;
        }

        private static bool IsBars(char edge) => edge == FloorLayoutParser.BarsClosed || edge == FloorLayoutParser.BarsOpen;

        private static int RoomIdAt(FloorGrid grid, RoomMap rooms, Vector2Int at)
        {
            return at.x >= 0 && at.y >= 0 && at.x < grid.Width && at.y < grid.Depth ? rooms.Ids[at.x, at.y] : -1;
        }

        /// <summary>A prison cell: a bunk along a side wall and a steel toilet and sink on the back wall.</summary>
        private static void FurnishCell(FloorGrid grid, List<Vector2Int> room, HashSet<(Vector2Int, Vector2Int)> usedSlots, float cell, System.Action<string, Vector3, float> prop)
        {
            foreach (Vector2Int roomCell in room)
            {
                Vector2Int? front = null;
                foreach (Vector2Int direction in WallDirections)
                {
                    if (IsBars(EdgeBetween(grid, roomCell, roomCell + direction)))
                    {
                        front = direction;
                        break;
                    }
                }
                if (!front.HasValue)
                    continue;

                Vector2Int back = -front.Value;
                Vector2Int[] sides = { new Vector2Int(front.Value.y, -front.Value.x), new Vector2Int(-front.Value.y, front.Value.x) };
                Vector2Int? bunkSide = null;
                foreach (Vector2Int side in sides)
                {
                    if (IsFreeWall(grid, usedSlots, roomCell, side))
                    {
                        bunkSide = side;
                        break;
                    }
                }
                if (bunkSide.HasValue)
                {
                    usedSlots.Add((roomCell, bunkSide.Value));
                    prop("Bunk_Bed", SlotMiddle(roomCell, bunkSide.Value, cell), YawFor(-bunkSide.Value));
                }
                if (IsFreeWall(grid, usedSlots, roomCell, back))
                {
                    usedSlots.Add((roomCell, back));
                    Vector2Int away = bunkSide.HasValue ? -bunkSide.Value : Vector2Int.zero;
                    prop("Toilet_Sink", SlotMiddle(roomCell, back, cell) + new Vector3(away.x, 0f, away.y) * 0.55f, YawFor(front.Value));
                }
                return;
            }
        }

        /// <summary>
        /// Cells that never get furniture: next to a doorway, gate, open cell door or stair block (the alarm buttons
        /// and the swing of the doors), the spawn markers and the weapon-selection area, and clock cells.
        /// </summary>
        private static HashSet<Vector2Int> KeepClearCells(FloorPlan plan, RoomMap rooms)
        {
            FloorGrid grid = plan.Grid;
            var clear = new HashSet<Vector2Int>();
            for (int z = 0; z < grid.Depth; z++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    var here = new Vector2Int(x, z);
                    if (rooms.Ids[x, z] < 0)
                        continue;
                    char contents = grid.Cells[x, z];
                    if (contents == FloorLayoutParser.Spawn || contents == FloorLayoutParser.WeaponArea || contents == FloorLayoutParser.Clock)
                        clear.Add(here);
                    foreach (Vector2Int direction in WallDirections)
                    {
                        Vector2Int next = here + direction;
                        char edge = EdgeBetween(grid, here, next);
                        char beyond = grid.Cell(next.x, next.y);
                        bool stairBlock = beyond == FloorLayoutParser.StairUp || beyond == FloorLayoutParser.StairArrival || beyond == FloorLayoutParser.Tower;
                        if (FloorLayoutParser.IsDoor(edge) || edge == FloorLayoutParser.BarsOpen || stairBlock)
                            clear.Add(here);
                    }
                }
            }
            return clear;
        }

        /// <summary>Room cells with a doorway, gate or open cell door to the outside of the room.</summary>
        private static List<Vector2Int> DoorCells(FloorGrid grid, RoomMap rooms, List<Vector2Int> room)
        {
            var doors = new List<Vector2Int>();
            foreach (Vector2Int roomCell in room)
            {
                foreach (Vector2Int direction in WallDirections)
                {
                    char edge = EdgeBetween(grid, roomCell, roomCell + direction);
                    if ((FloorLayoutParser.IsDoor(edge) || edge == FloorLayoutParser.BarsOpen) && !doors.Contains(roomCell))
                        doors.Add(roomCell);
                }
            }
            return doors;
        }

        /// <summary>Union of the shortest paths between every pair of doorway cells of a room.</summary>
        private static HashSet<Vector2Int> PathCells(FloorGrid grid, List<Vector2Int> room, List<Vector2Int> doors)
        {
            var cells = new HashSet<Vector2Int>(room);
            var paths = new HashSet<Vector2Int>();
            foreach (Vector2Int start in doors)
            {
                var previous = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
                var queue = new Queue<Vector2Int>();
                queue.Enqueue(start);
                while (queue.Count > 0)
                {
                    Vector2Int current = queue.Dequeue();
                    foreach (Vector2Int direction in WallDirections)
                    {
                        Vector2Int next = current + direction;
                        if (!cells.Contains(next) || previous.ContainsKey(next) || EdgeBetween(grid, current, next) != FloorLayoutParser.Open)
                            continue;
                        previous[next] = current;
                        queue.Enqueue(next);
                    }
                }
                foreach (Vector2Int end in doors)
                {
                    if (!previous.ContainsKey(end))
                        continue;
                    for (Vector2Int step = end; step != start; step = previous[step])
                        paths.Add(step);
                    paths.Add(start);
                }
            }
            return paths;
        }

        /// <summary>True when every doorway cell can still reach every other one without crossing a blocked cell.</summary>
        private static bool DoorsStayConnected(FloorGrid grid, List<Vector2Int> room, List<Vector2Int> doors, HashSet<Vector2Int> blocked)
        {
            if (doors.Count < 2)
                return true;
            var cells = new HashSet<Vector2Int>(room.Where(c => !blocked.Contains(c)));
            var seen = new HashSet<Vector2Int> { doors[0] };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(doors[0]);
            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                foreach (Vector2Int direction in WallDirections)
                {
                    Vector2Int next = current + direction;
                    if (cells.Contains(next) && !seen.Contains(next) && EdgeBetween(grid, current, next) == FloorLayoutParser.Open)
                    {
                        seen.Add(next);
                        queue.Enqueue(next);
                    }
                }
            }
            return doors.All(seen.Contains);
        }

        /// <summary>A cell whose four sides are all open to cells of the same room.</summary>
        private static bool IsInterior(FloorGrid grid, RoomMap rooms, int id, Vector2Int at)
        {
            return WallDirections.All(direction => RoomIdAt(grid, rooms, at + direction) == id && EdgeBetween(grid, at, at + direction) == FloorLayoutParser.Open);
        }

        /// <summary>The free solid wall of a cell that faces most towards the middle of its room.</summary>
        private static Vector2Int? BestWall(FloorGrid grid, HashSet<(Vector2Int, Vector2Int)> usedSlots, Vector2Int at, Vector3 middle, float cell)
        {
            Vector2Int? best = null;
            float bestScore = float.MinValue;
            Vector3 towardsMiddle = middle - CellCentre(at.x, at.y, cell);
            foreach (Vector2Int direction in WallDirections)
            {
                if (!IsFreeWall(grid, usedSlots, at, direction))
                    continue;
                float score = -(direction.x * towardsMiddle.x + direction.y * towardsMiddle.z);
                if (score > bestScore + 0.001f)
                {
                    bestScore = score;
                    best = direction;
                }
            }
            return best;
        }

        /// <summary>The direction along a path through a path cell (towards a neighbouring path cell).</summary>
        private static Vector2Int? WalkDirection(FloorGrid grid, List<Vector2Int> room, HashSet<Vector2Int> paths, Vector2Int at)
        {
            foreach (Vector2Int direction in WallDirections)
            {
                Vector2Int next = at + direction;
                if (paths.Contains(next) && room.Contains(next) && EdgeBetween(grid, at, next) == FloorLayoutParser.Open
                    && paths.Contains(at - direction))
                    return direction;
            }
            return null;
        }

        private static Vector2Int RoomSize(List<Vector2Int> room)
        {
            int minX = room.Min(c => c.x), maxX = room.Max(c => c.x), minZ = room.Min(c => c.y), maxZ = room.Max(c => c.y);
            return new Vector2Int(maxX - minX + 1, maxZ - minZ + 1);
        }
    }
}
