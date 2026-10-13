using UnityEngine;

namespace BreakOut08.Core
{
    /// <summary>Spins its transform around a local axis, e.g. a helicopter rotor. SpeedFactor scales the speed.</summary>
    public class Spinner : MonoBehaviour
    {
        [SerializeField] private Vector3 axis = Vector3.up;
        [SerializeField] private float degreesPerSecond = 1200f;

        public float SpeedFactor { get; set; } = 1f;

        private void Update()
        {
            transform.Rotate(axis, degreesPerSecond * SpeedFactor * Time.deltaTime, Space.Self);
        }
    }
}
