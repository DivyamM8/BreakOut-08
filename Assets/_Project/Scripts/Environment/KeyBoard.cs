using UnityEngine;

namespace BreakOut08.Environment
{
    /// <summary>
    /// A key board on the wall a few metres from a stair gate (Phase 16): six numbered keys on hooks (HangingKey).
    /// Only one of them opens the gate, a different one every run; the player takes one key at a time, tries it in the
    /// lock and comes back for the next. Placed by Build Building, one board per gate (real and dead end alike).
    /// </summary>
    public class KeyBoard : MonoBehaviour
    {
        [SerializeField] private StairGate gate;
        [SerializeField] private HangingKey[] keys = new HangingKey[0];

        private int rightKey = -1;

        public StairGate Gate => gate;

        private void Awake()
        {
            if (keys.Length > 0)
                rightKey = keys[Random.Range(0, keys.Length)].Number;
        }

        /// <summary>True when the key with this number opens the board's gate.</summary>
        public bool Fits(int number) => number == rightKey;
    }
}
