using System;
using System.Collections.Generic;
using UnityEngine;

namespace BreakOut08.Enemies
{
    /// <summary>
    /// Places one floor's guards when the game starts (decision 86). Build Building only writes the spawn points here,
    /// so the scene file stores a short list instead of a full guard per spot. Each guard gets its floor level, its
    /// role, and the floor's rendering layers (so only that floor's lamps light it). Enemies more than one floor away
    /// from the camera are switched off until the player comes closer, so the upper floors cost nothing while the
    /// player is far below them.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        /// <summary>One guard's spot, in this object's local space.</summary>
        [Serializable]
        public struct SpawnPoint
        {
            public Vector3 position;
            public float yaw;
            public GuardAI.Role role;
        }

        [SerializeField] private GuardAI prefab;
        [Tooltip("Floor level of these guards (0 = B2).")]
        [SerializeField] private int floorLevel;
        [Tooltip("Rendering layers for the guards' renderers (Default plus the floor's light layer).")]
        [SerializeField] private uint renderingLayers = 1u;
        [SerializeField] private List<SpawnPoint> points = new List<SpawnPoint>();
        [Tooltip("World height of this floor and the floor height (set by Build Building); used to switch far enemies off.")]
        [SerializeField] private float floorY;
        [SerializeField, Min(1f)] private float floorHeight = 4f;
        [Tooltip("No enemy is placed within this distance of a stair arrival (checkpoint), so a respawn never lands in a fight.")]
        [SerializeField, Min(0f)] private float arrivalClearance = 12f;
        [Tooltip("Enemies stay awake while the camera is within this many floors.")]
        [SerializeField, Min(0)] private int awakeFloors = 1;

        private readonly List<GameObject> spawned = new List<GameObject>();
        private bool? awake;
        private float nextCheck;

        public int Count => points.Count;

        private void Awake()
        {
            if (prefab == null)
            {
                Debug.LogWarning($"[EnemySpawner] {name} has no guard prefab.", this);
                return;
            }
            List<Vector3> arrivals = ArrivalPoints();
            int skipped = 0;
            foreach (SpawnPoint point in points)
            {
                Vector3 position = transform.TransformPoint(point.position);
                if (NearArrival(position, arrivals))
                {
                    skipped++;
                    continue;
                }
                Quaternion rotation = transform.rotation * Quaternion.Euler(0f, point.yaw, 0f);
                GuardAI guard = Instantiate(prefab, position, rotation, transform);
                guard.Configure(floorLevel, point.role);
                foreach (Renderer part in guard.GetComponentsInChildren<Renderer>(true))
                    part.renderingLayerMask = renderingLayers;
                spawned.Add(guard.gameObject);
            }
            if (skipped > 0)
                Debug.Log($"[EnemySpawner] {name} (floor {floorLevel}): {skipped} enemy spot(s) left empty near a stair arrival.");
        }

        private static List<Vector3> ArrivalPoints()
        {
            var arrivals = new List<Vector3>();
            foreach (Player.CheckpointTrigger checkpoint in FindObjectsByType<Player.CheckpointTrigger>(FindObjectsInactive.Include))
                arrivals.Add(checkpoint.transform.position);
            return arrivals;
        }

        private bool NearArrival(Vector3 position, List<Vector3> arrivals)
        {
            foreach (Vector3 arrival in arrivals)
            {
                // Same floor only: a stair arrival directly above or below does not count.
                if (Mathf.Abs(arrival.y - position.y) > floorHeight * 0.5f)
                    continue;
                Vector2 flat = new Vector2(arrival.x - position.x, arrival.z - position.z);
                if (flat.sqrMagnitude < arrivalClearance * arrivalClearance)
                    return true;
            }
            return false;
        }

        private void Update()
        {
            if (Time.unscaledTime < nextCheck)
                return;
            nextCheck = Time.unscaledTime + 0.5f;
            Camera view = Camera.main;
            if (view == null)
                return;
            int floorsAway = Mathf.Abs(Mathf.FloorToInt((view.transform.position.y - floorY) / floorHeight));
            bool on = floorsAway <= awakeFloors;
            if (awake == on)
                return;
            awake = on;
            // Dropped guns and ammo boxes are children of this object too; only the enemies are switched.
            foreach (GameObject enemy in spawned)
            {
                if (enemy != null)
                    enemy.SetActive(on);
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.8f);
            foreach (SpawnPoint point in points)
            {
                Vector3 feet = transform.TransformPoint(point.position);
                Gizmos.DrawWireCube(feet + Vector3.up * 0.9f, new Vector3(0.6f, 1.8f, 0.6f));
                Gizmos.DrawLine(feet + Vector3.up * 1.6f, feet + Vector3.up * 1.6f + transform.rotation * Quaternion.Euler(0f, point.yaw, 0f) * Vector3.forward * 0.8f);
            }
        }
#endif
    }
}
