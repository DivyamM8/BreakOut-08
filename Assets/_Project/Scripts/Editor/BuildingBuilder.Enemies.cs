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
    /// Phase 17: security guards placed by room type (decision 85): Config/Enemies/Guard.asset's "Guards Per Major
    /// Room" in every major room (halls, checkpoints, security, armouries, guard rooms, mess halls, the warden's office)
    /// and 4–5 in every corridor; none in side rooms or little-used rooms. Guards in a room are spread apart (at least
    /// 4.5 m where the room allows). Guards in checkpoints, security rooms, armouries and guard rooms are sentries
    /// holding their post; the rest patrol. Never in the spawn room, prison cells or sealed pockets, never within 15 m of
    /// the spawn room, and never more than the floor's maximum. Only the spots are stored (an EnemySpawner per floor);
    /// the guards themselves are created when the game starts, which keeps Main.unity small (decision 86).
    /// </summary>
    public static partial class BuildingBuilder
    {
        private static void PlaceGuards(Transform floor, FloorPlan plan, BuildingConfig config, RoomMap rooms, SceneLinks links, StringBuilder signature)
        {
            var enemyConfig = AssetDatabase.LoadAssetAtPath<EnemyConfig>(EnemySetupMenu.GuardConfigPath);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemySetupMenu.GuardPrefabPath);
            if (enemyConfig == null || prefab == null)
            {
                if (!links.WarnedGuards)
                    Debug.LogWarning("[BuildingBuilder] No guard prefab or config yet; run BreakOut08 > Phase 17 > Set Up Guards.");
                links.WarnedGuards = true;
                return;
            }
            int maximum = enemyConfig.MaxOn(plan.LevelIndex);
            if (maximum <= 0)
                return;

            FloorGrid grid = plan.Grid;
            float cell = config.CellSize;
            string[] types = RoomTypesOf(plan, rooms);
            HashSet<Vector2Int> keepClear = KeepClearCells(plan, rooms);
            Physics.SyncTransforms();
            Transform group = BlockoutGeometry.Group(floor, "Enemies");
            var spawner = group.gameObject.AddComponent<EnemySpawner>();
            var spawnPoints = new List<EnemySpawner.SpawnPoint>();
            var taken = new List<Vector3>();
            int wanted = 0, placed = 0;

            // Major rooms first (larger first), then corridors.
            IEnumerable<int> order = Enumerable.Range(0, rooms.Rooms.Count)
                .Where(id => types[id] != null && !IsPocket(grid, rooms.Rooms[id]))
                .OrderBy(id => types[id] == CorridorType ? 1 : 0)
                .ThenByDescending(id => rooms.Rooms[id].Count)
                .ThenBy(id => id);
            foreach (int id in order)
            {
                string type = types[id];
                int count = type == CorridorType
                    ? enemyConfig.CorridorGuardsMin + id % (enemyConfig.CorridorGuardsMax - enemyConfig.CorridorGuardsMin + 1)
                    : enemyConfig.IsMajorRoom(type) ? enemyConfig.GuardsPerMajorRoom : 0;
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
                bool sentry = enemyConfig.IsSentryRoom(type);
                for (int n = 0; n < count && placed < maximum; n++)
                {
                    // The first guard near the middle, the others as far as possible from the guards already placed.
                    Vector3? spot = null;
                    float best = -1f;
                    foreach (Vector3 p in free)
                    {
                        float nearest = taken.Count == 0 ? float.MaxValue : taken.Min(t => (t - p).sqrMagnitude);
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
                    AppendSignature(signature, group, "Guard", position, rotation);
                    placed++;
                    links.Guards++;
                    if (sentry)
                        links.Sentries++;
                }
            }
            var settings = new SerializedObject(spawner);
            settings.FindProperty("prefab").objectReferenceValue = prefab.GetComponent<GuardAI>();
            settings.FindProperty("floorLevel").intValue = plan.LevelIndex;
            settings.FindProperty("renderingLayers").uintValue = DefaultLayer | FloorLayer(plan.LevelIndex);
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
            Debug.Log($"[BuildingBuilder] {plan.Layout.FloorId}: {placed} guard spot(s) set ({wanted} wanted, at most {maximum}).");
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
