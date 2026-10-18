using UnityEngine;

namespace BreakOut08.Core
{
    /// <summary>
    /// The extraction helicopter on the G6 helipad. The escape sequence finds it through Current and flies it away.
    /// Its rotors idle slowly while it waits.
    /// </summary>
    public class Helicopter : MonoBehaviour
    {
        [SerializeField] private Spinner[] rotors = new Spinner[0];
        [SerializeField, Range(0f, 1f)] private float idleRotorSpeed = 0.25f;

        /// <summary>The helicopter in the loaded scene, if any.</summary>
        public static Helicopter Current { get; private set; }

        /// <summary>Current rotor speed factor (idle is low, 1 = full speed); the rotor sound follows it.</summary>
        public float RotorSpeed { get; private set; }

        private void OnEnable()
        {
            Current = this;
            SetRotorSpeed(idleRotorSpeed);
        }

        private void OnDisable()
        {
            if (Current == this)
                Current = null;
        }

        public void SetRotorSpeed(float factor)
        {
            RotorSpeed = factor;
            foreach (Spinner rotor in rotors)
            {
                if (rotor != null)
                    rotor.SpeedFactor = factor;
            }
        }
    }
}
