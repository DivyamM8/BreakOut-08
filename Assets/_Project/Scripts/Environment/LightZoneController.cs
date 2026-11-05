using UnityEngine;

namespace BreakOut08.Environment
{
    /// <summary>
    /// Keeps only the lights of the camera's floor and its neighbours switched on. URP draws at most 256 extra lights
    /// at once on desktop; the whole building has more, and without this URP drops distant ones unpredictably, so
    /// lights pop on and off while moving. Follows the main camera (the player's, or the debug free camera).
    /// Also switches the moonlight's shadows off while the camera is inside the building below the roof, where the
    /// moon cannot be seen; drawing them there cost a large share of every frame (Phase 17).
    /// </summary>
    public class LightZoneController : MonoBehaviour
    {
        [SerializeField] private BuildingConfig building;
        [Tooltip("Floors above and below the camera's floor whose lights stay on.")]
        [SerializeField, Min(0)] private int floorsAboveAndBelow = 1;
        [Tooltip("Seconds between checks (real time, so it also works while the game is frozen).")]
        [SerializeField, Min(0.05f)] private float checkInterval = 0.2f;
        [Tooltip("The moonlight; its shadows are only drawn outside the building (yard, roof, island).")]
        [SerializeField] private Light moonlight;
        [Tooltip("Size of the building's floor grid in metres (x, z), from the building origin; set by Build Building.")]
        [SerializeField] private Vector2 footprint = new Vector2(84f, 60f);
        [Tooltip("Floor level of the open roof (from here up, the camera is outside).")]
        [SerializeField] private int roofLevel = 7;

        private LightShadows moonShadows = LightShadows.Soft;
        private bool? moonShadowsOn;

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
            if (moonlight != null)
                moonShadows = moonlight.shadows;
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
            UpdateMoonShadows(view.transform.position, level);
            if (level == currentLevel && FloorLights.Active.Count == knownZones)
                return;

            currentLevel = level;
            knownZones = FloorLights.Active.Count;
            foreach (FloorLights zone in FloorLights.Active)
                zone.SetLit(Mathf.Abs(zone.LevelIndex - level) <= floorsAboveAndBelow);
        }

        private void UpdateMoonShadows(Vector3 camera, int level)
        {
            if (moonlight == null)
                return;
            Vector3 local = camera - building.BuildingOrigin;
            bool inside = local.x > 0.3f && local.z > 0.3f && local.x < footprint.x - 0.3f && local.z < footprint.y - 0.3f && level < roofLevel;
            bool on = !inside;
            if (moonShadowsOn == on)
                return;
            moonShadowsOn = on;
            moonlight.shadows = on ? moonShadows : LightShadows.None;
        }
    }
}
