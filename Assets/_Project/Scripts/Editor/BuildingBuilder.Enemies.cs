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
    /// Phase 17: security guards placed by room type, as many per floor as Config/Enemies/Guard.asset says: one per
    /// room (guard rooms, security, checkpoints and armouries first, then halls, offices and corridors), on a free spot
    /// near the room's middle, facing into it. Guards in guard rooms, security rooms, checkpoints and armouries are
    /// sentries holding their post; the rest patrol. Never in the spawn room, prison cells or sealed pockets, and on B2 not
    /// within 15 m of the spawn room. Each guard is told its floor level (difficulty rises per floor).
    /// </summary>
    public static partial class BuildingBuilder
    {
        private static readonly string[] GuardRooms =
        {
            "guardroom", "security", "checkpoint", "armoury", "hall", "office", "corridor", "warden", "mess", "lounge",
            "utility", "meeting", "storage", "medical", "lab", "kitchen", "laundry", "showers",
        };

        private static readonly string[] SentryRooms = { "guardroom", "security", "checkpoint", "armoury" };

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
            int count = enemyConfig.CountOn(plan.LevelIndex);
            if (count <= 0)
                return;

            FloorGrid grid = plan.Grid;
            float cell = config.CellSize;
            string[] types = RoomTypesOf(plan, rooms);
            HashSet<Vector2Int> keepClear = KeepClearCells(plan, rooms);
            Physics.SyncTransforms();

            List<int> candidates = Enumerable.Range(0, rooms.Rooms.Count)
                .Where(id => types[id] != null && types[id] != CellType && types[id] != "empty" && !IsPocket(grid, rooms.Rooms[id]) && !NearSpawn(plan, rooms.Rooms[id], 5))
                .OrderBy(id => System.Array.IndexOf(GuardRooms, types[id]) < 0 ? GuardRooms.Length : System.Array.IndexOf(GuardRooms, types[id]))
                .ThenByDescending(id => rooms.Rooms[id].Count)
                .ThenBy(id => id)
                .ToList();

            Transform group = BlockoutGeometry.Group(floor, "Enemies");
            int placed = 0;
            for (int pass = 0; pass < 2 && placed < count; pass++)
            {
                foreach (int id in candidates)
                {
                    if (placed >= count)
                        break;
                    // A second pass only adds guards to large rooms (corridors and halls).
                    if (pass == 1 && rooms.Rooms[id].Count < 12)
                        continue;
                    List<Vector2Int> room = rooms.Rooms[id];
                    Vector3 middle = RoomMiddle(room, cell);
                    Vector2Int? spot = room
                        .Where(c => !keepClear.Contains(c))
                        .OrderBy(c => (CellCentre(c.x, c.y, cell) - middle).sqrMagnitude + (pass == 1 ? -((c.x * 7 + c.y * 3) % 5) * 4f : 0f))
                        .Cast<Vector2Int?>()
                        .FirstOrDefault(c => IsFreeForGuard(floor, CellCentre(c.Value.x, c.Value.y, cell)) && group.Cast<Transform>().All(g => (g.localPosition - CellCentre(c.Value.x, c.Value.y, cell)).sqrMagnitude > 36f));
                    if (!spot.HasValue)
                        continue;

                    Vector3 position = CellCentre(spot.Value.x, spot.Value.y, cell);
                    Vector3 towards = middle - position;
                    float rotation = towards.sqrMagnitude > 0.5f ? Quaternion.LookRotation(new Vector3(towards.x, 0f, towards.z)).eulerAngles.y : (id * 90f) % 360f;
                    var guard = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
                    guard.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, rotation, 0f));
                    var settings = new SerializedObject(guard.GetComponent<GuardAI>());
                    settings.FindProperty("floorLevel").intValue = plan.LevelIndex;
                    // Posts (checkpoints, armouries, guard and security rooms) get sentries; everywhere else patrols.
                    bool post = pass == 0 && SentryRooms.Contains(types[id]);
                    settings.FindProperty("role").enumValueIndex = (int)(post ? GuardAI.Role.Sentry : GuardAI.Role.Patrol);
                    if (post) links.Sentries++;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                    AppendSignature(signature, group, "Guard", position, rotation);
                    placed++;
                    links.Guards++;
                }
            }
            if (placed < count)
                Debug.LogWarning($"[BuildingBuilder] {plan.Layout.FloorId}: placed {placed} of {count} guards (not enough free rooms).");
        }

        private static bool IsFreeForGuard(Transform floor, Vector3 local)
        {
            Vector3 feet = floor.TransformPoint(local);
            return !Physics.CheckCapsule(feet + Vector3.up * 0.45f, feet + Vector3.up * 1.5f, 0.4f, ~0, QueryTriggerInteraction.Ignore);
        }

        /// <summary>True when the room has a cell within <paramref name="cells"/> cells of the spawn room.</summary>
        private static bool NearSpawn(FloorPlan plan, List<Vector2Int> room, int cells)
        {
            if (plan.SpawnRoom.Count == 0)
                return false;
            return room.Any(c => plan.SpawnRoom.Any(s => Mathf.Abs(s.x - c.x) + Mathf.Abs(s.y - c.y) <= cells));
        }
    }
}
