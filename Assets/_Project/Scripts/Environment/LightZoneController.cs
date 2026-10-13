using UnityEngine;

namespace BreakOut08.Environment
{
    /// <summary>
    /// Keeps only the lights of the camera's floor and its neighbours switched on. URP draws at most 256 extra lights
    /// at once on desktop; the whole building has more, and without this URP drops distant ones unpredictably, so
    /// lights pop on and off while moving. Follows the main camera (the player's, or the debug free camera).
    /// </summary>
    public class LightZoneController : MonoBehaviour
    {
        [SerializeField] private BuildingConfig building;
        [Tooltip("Floors above and below the camera's floor whose lights stay on.")]
        [SerializeField, Min(0)] private int floorsAboveAndBelow = 1;
        [Tooltip("Seconds between checks (real time, so it also works while the game is frozen).")]
        [SerializeField, Min(0.05f)] private float checkInterval = 0.2f;

        private int currentLevel = int.MinValue;
        private int knownZones = -1;
        private float nextCheck;

        private void Awake()
        {
            if (building == null)
            {
                Debug.LogError("LightZoneController needs the BuildingConfig.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            if (Time.unscaledTime < nextCheck)
                return;
            nextCheck = Time.unscaledTime + checkInterval;

            Camera view = Camera.main;
            if (view == null)
                return;

            int highest = Mathf.Max(0, building.Floors.Count - 1);
            float height = view.transform.position.y - building.BuildingOrigin.y;
            int level = Mathf.Clamp(Mathf.FloorToInt(height / building.FloorHeight), 0, highest);
            if (level == currentLevel && FloorLights.Active.Count == knownZones)
                return;

            currentLevel = level;
            knownZones = FloorLights.Active.Count;
            foreach (FloorLights zone in FloorLights.Active)
                zone.SetLit(Mathf.Abs(zone.LevelIndex - level) <= floorsAboveAndBelow);
        }
    }
}
