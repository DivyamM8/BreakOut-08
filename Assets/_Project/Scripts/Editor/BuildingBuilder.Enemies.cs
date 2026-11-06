using System.Collections.Generic;
using System.Linq;
using System.Text;
using BreakOut08.Enemies;
using BreakOut08.Environment;
using UnityEditor;
using UnityEngine;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Phase 17–18: enemies placed by room type (decision 85): Config/Enemies/Guard.asset's "Guards Per Major
    /// Room" in every major room (halls, checkpoints, security, armouries, guard rooms, mess halls, the warden's office)
    /// and 4–5 in every corridor; none in side rooms or little-used rooms. Guards in a room are spread apart (at least
    /// 4.5 m where the room allows). Guards in checkpoints, security rooms, armouries and guard rooms are sentries
    /// holding their post; the rest patrol. Never in the spawn room, prison cells or sealed pockets, never within 15 m of
    /// the spawn room, and never more than the floor's maximum. Only the spots are stored (an EnemySpawner per floor);
    /// the guards themselves are created when the game starts, which keeps Main.unity small (decision 86).
    /// </summary>
    public static partial class BuildingBuilder
    {
        private const string OutdoorType = "outdoor";

        /// <summary>
        /// Places every enemy type on this floor: the tougher types first (soldier, SWAT, riot officer), then the
        /// earlier types take the rooms that are left (decision 89). A room used by one type is not used by another.
        /// </summary>
        private static void PlaceGuards(Transform floor, FloorPlan plan, BuildingConfig config, RoomMap rooms, SceneLinks links, StringBuilder signature)
        {
            var taken = new List<Vector3>();
            var usedRooms = new HashSet<int>();
            for (int t = EnemySetupMenu.Types.Length - 1; t >= 0; t--)
                PlaceEnemyType(EnemySetupMenu.Types[t], floor, plan, config, rooms, taken, usedRooms, links, signature);
        }

        private static void PlaceEnemyType(EnemySetupMenu.EnemyType type, Transform floor, FloorPlan plan, BuildingConfig config, RoomMap rooms,
                                           List<Vector3> taken, HashSet<int> usedRooms, SceneLinks links, StringBuilder signature)
        {
            var enemyConfig = AssetDatabase.LoadAssetAtPath<EnemyConfig>(type.ConfigPath);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(type.PrefabPath);
            int maximum = enemyConfig != null ? enemyConfig.MaxOn(plan.LevelIndex) : 0;
            if (maximum <= 0)
                return;
            if (prefab == null || prefab.GetComponent<GuardAI>() == null)
            {
                if (!links.WarnedGuards)
                    Debug.LogWarning($"[BuildingBuilder] No {type.Name} prefab yet; run BreakOut08 > Phase 18 > Set Up Enemies.");
                links.WarnedGuards = true;
                return;
            }

            FloorGrid grid = plan.Grid;
            float cell = config.CellSize;
            string[] types = RoomTypesOf(plan, rooms);
            if (plan.Outdoor)
            {
                // Open yard or roof areas (not stair houses or watchtowers) count as "outdoor".
                for (int id = 0; id < rooms.Rooms.Count; id++)
                {
                    if (types[id] == null && rooms.Rooms[id].Count >= 20)
                        types[id] = OutdoorType;
                }
            }
            HashSet<Vector2Int> keepClear = KeepClearCells(plan, rooms);
            Physics.SyncTransforms();
            Transform enemies = BlockoutGeometry.Group(floor, "Enemies");
            Transform group = BlockoutGeometry.Group(enemies, type.Name);
            var spawner = group.gameObject.AddComponent<EnemySpawner>();
            var spawnPoints = new List<EnemySpawner.SpawnPoint>();
            int wanted = 0, placed = 0;

            // Major rooms first (larger first), then corridors.
            IEnumerable<int> order = Enumerable.Range(0, rooms.Rooms.Count)
                .Where(id => types[id] != null && !usedRooms.Contains(id) && !IsPocket(grid, rooms.Rooms[id]))
                .OrderBy(id => types[id] == CorridorType ? 1 : 0)
                .ThenByDescending(id => rooms.Rooms[id].Count)
                .ThenBy(id => id);
            foreach (int id in order)
            {
                if (placed >= maximum)
                    break;
                string roomType = types[id];
                int count = roomType == CorridorType
                    ? enemyConfig.CorridorGuardsMin + id % (enemyConfig.CorridorGuardsMax - enemyConfig.CorridorGuardsMin + 1)
                    : !enemyConfig.IsMajorRoom(roomType) ? 0
                    : roomType == OutdoorType ? enemyConfig.OutdoorCount : enemyConfig.GuardsPerMajorRoom;
                if (count <= 0)
                    continue;
                wanted += count;
                List<Vector2Int> room = rooms.Rooms[id];
                Vector3 middle = RoomMiddle(room, cell);
                List<Vector3> free = room
                    .Where(c => !keepClear.Contains(c) && !NearSpawnCell(plan, c, 5))
                    .Select(c => CellCentre(c.x, c.y, cell))
                    .Where(p => IsFreeForGuard(floor, p))
                    .OrderBy(p => (p - middle).sqrMagnitude)
                    .ToList();
                bool sentry = enemyConfig.IsSentryRoom(roomType);
                int inRoom = 0;
                for (int n = 0; n < count && placed < maximum; n++)
                {
                    // The first one near the middle, the others as far as possible from the ones already placed.
                    Vector3? spot = null;
                    float best = -1f;
                    foreach (Vector3 p in free)
                    {
                        float nearest = taken.Count == 0 ? float.MaxValue : taken.Min(o => (o - p).sqrMagnitude);
                        if (nearest < 3f * 3f)
                            continue;
                        if (n == 0 && nearest >= 4.5f * 4.5f) { spot = p; break; }
                        if (nearest > best) { best = nearest; spot = p; }
                    }
                    if (!spot.HasValue)
                        break;
                    taken.Add(spot.Value);
                    free.Remove(spot.Value);

                    Vector3 position = spot.Value;
                    Vector3 towards = middle - position;
                    float rotation = towards.sqrMagnitude > 0.5f ? Quaternion.LookRotation(new Vector3(towards.x, 0f, towards.z)).eulerAngles.y : (id * 90f + n * 180f) % 360f;
                    spawnPoints.Add(new EnemySpawner.SpawnPoint
                    {
                        position = position,
                        yaw = rotation,
                        role = sentry ? GuardAI.Role.Sentry : GuardAI.Role.Patrol,
                    });
                    AppendSignature(signature, group, type.Name, position, rotation);
                    placed++;
                    inRoom++;
                    links.Guards++;
                    if (sentry)
                        links.Sentries++;
                }
                if (inRoom > 0)
                    usedRooms.Add(id);
            }

            var settings = new SerializedObject(spawner);
            settings.FindProperty("prefab").objectReferenceValue = prefab.GetComponent<GuardAI>();
            settings.FindProperty("floorLevel").intValue = plan.LevelIndex;
            settings.FindProperty("renderingLayers").uintValue = DefaultLayer | (plan.IsAnnex ? YardLayer : plan.Outdoor ? RoofLayer : FloorLayer(plan.LevelIndex));
            settings.FindProperty("floorY").floatValue = floor.position.y;
            settings.FindProperty("floorHeight").floatValue = config.FloorHeight;
            SerializedProperty list = settings.FindProperty("points");
            list.arraySize = spawnPoints.Count;
            for (int i = 0; i < spawnPoints.Count; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("position").vector3Value = spawnPoints[i].position;
                element.FindPropertyRelative("yaw").floatValue = spawnPoints[i].yaw;
                element.FindPropertyRelative("role").enumValueIndex = (int)spawnPoints[i].role;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"[BuildingBuilder] {plan.Layout.FloorId}: {placed} {type.Name} spot(s) set ({wanted} wanted, at most {maximum}).");
        }

        private static bool IsFreeForGuard(Transform floor, Vector3 local)
        {
            Vector3 feet = floor.TransformPoint(local);
            return !Physics.CheckCapsule(feet + Vector3.up * 0.45f, feet + Vector3.up * 1.5f, 0.4f, ~0, QueryTriggerInteraction.Ignore);
        }

        /// <summary>True when a cell is within <paramref name="cells"/> cells (walking distance on the grid) of the spawn room.</summary>
        private static bool NearSpawnCell(FloorPlan plan, Vector2Int cell, int cells)
        {
            return plan.SpawnRoom.Any(s => Mathf.Abs(s.x - cell.x) + Mathf.Abs(s.y - cell.y) <= cells);
        }
    }
}
