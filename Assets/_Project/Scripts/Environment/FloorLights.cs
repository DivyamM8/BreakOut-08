using System.Collections.Generic;
using UnityEngine;

namespace BreakOut08.Environment
{
    /// <summary>
    /// The lights of one generated floor (or extra area), switched on and off together by LightZoneController.
    /// Added by BreakOut08 > Build Building.
    /// </summary>
    public class FloorLights : MonoBehaviour
    {
        private static readonly List<FloorLights> active = new List<FloorLights>();

        [SerializeField] private int levelIndex;
        [SerializeField] private Light[] lights = new Light[0];

        private bool lit = true;

        /// <summary>Every enabled FloorLights in the loaded scene.</summary>
        public static IReadOnlyList<FloorLights> Active => active;

        /// <summary>Floor index whose height these lights are at (0 = B2).</summary>
        public int LevelIndex => levelIndex;

        private void OnEnable()
        {
            active.Add(this);
        }

        private void OnDisable()
        {
            active.Remove(this);
        }

        public void SetLit(bool on)
        {
            if (on == lit)
                return;
            lit = on;
            foreach (Light floorLight in lights)
            {
                if (floorLight != null)
                    floorLight.enabled = on;
            }
        }
    }
}
