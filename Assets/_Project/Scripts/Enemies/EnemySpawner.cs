using System;
using System.Collections.Generic;
using UnityEngine;

namespace BreakOut08.Enemies
{
    /// <summary>
    /// Places one floor's guards when the game starts (decision 86). Build Building only writes the spawn points here,
    /// so the scene file stores a short list instead of a full guard per spot. Each guard gets its floor level, its
    /// role, and the floor's rendering layers (so only that floor's lamps light it).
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

        public int Count => points.Count;

        private void Awake()
        {
            if (prefab == null)
            {
                Debug.LogWarning($"[EnemySpawner] {name} has no guard prefab.", this);
                return;
            }
            foreach (SpawnPoint point in points)
            {
                Vector3 position = transform.TransformPoint(point.position);
                Quaternion rotation = transform.rotation * Quaternion.Euler(0f, point.yaw, 0f);
                GuardAI guard = Instantiate(prefab, position, rotation, transform);
                guard.Configure(floorLevel, point.role);
                foreach (Renderer part in guard.GetComponentsInChildren<Renderer>(true))
                    part.renderingLayerMask = renderingLayers;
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
