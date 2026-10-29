using System;
using BreakOut08.Environment;
using UnityEngine;

namespace BreakOut08.Player
{
    /// <summary>
    /// The key the player carries (Phase 16): at most one, taken from a key board and tried in that board's stair gate.
    /// Taking another key hangs the one held back on its hook. The key is kept on respawn. F4 in the Editor and
    /// development builds unlocks the stair gates of the floor the player is on (for testing with the free camera).
    /// Added to the player prefab by BreakOut08 > Phase 16 > Set Up Keys.
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader))]
    public class PlayerKeys : MonoBehaviour
    {
        private PlayerInputReader input;

        /// <summary>The player's keys (set in Awake), so gates can word their prompt.</summary>
        public static PlayerKeys Local { get; private set; }

        /// <summary>The key in hand, or null.</summary>
        public HangingKey HeldKey { get; private set; }

        /// <summary>Raised when the key in hand changes or was tried.</summary>
        public event Action Changed;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            Local = this;
        }

        private void OnDestroy()
        {
            if (Local == this)
                Local = null;
        }

        /// <summary>Takes a key off its hook; the key held before goes back on its own hook.</summary>
        public void Take(HangingKey key)
        {
            if (key == null || key == HeldKey)
                return;
            if (HeldKey != null)
                HeldKey.SetCarried(false);
            HeldKey = key;
            key.SetCarried(true);
            Changed?.Invoke();
        }

        /// <summary>Lets go of the key that opened its gate (it stays in the lock).</summary>
        public void Release(HangingKey key)
        {
            if (key == null || key != HeldKey)
                return;
            HeldKey = null;
            key.SetCarried(false);
            Changed?.Invoke();
        }

        /// <summary>Tells listeners (the HUD) that the held key was tried.</summary>
        public void NotifyTried()
        {
            Changed?.Invoke();
        }

        private void Update()
        {
            if (!input.DebugGiveKeyPressed || !Debug.isDebugBuild)
                return;
            // The floor the player is on: the stair gates whose height is closest to the player's feet.
            float best = float.MaxValue;
            StairGate[] gates = FindObjectsByType<StairGate>(FindObjectsInactive.Exclude);
            foreach (StairGate gate in gates)
                best = Mathf.Min(best, Mathf.Abs(gate.transform.position.y - transform.position.y));
            if (best > 2f)
                return;
            foreach (StairGate gate in gates)
            {
                if (Mathf.Abs(gate.transform.position.y - transform.position.y) <= best + 0.1f)
                    gate.Unlock(transform);
            }
        }
    }
}
