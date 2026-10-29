using BreakOut08.Audio;
using BreakOut08.Core;
using BreakOut08.Player;
using UnityEngine;

namespace BreakOut08.Environment
{
    /// <summary>
    /// One numbered key on a KeyBoard (Phase 16). E takes it (the key held before goes back on its own hook); the
    /// player tries it in the board's stair gate. A key that did not fit gets a red tag when it is back on its hook, so
    /// the board shows which keys are left. The key that fits stays in the lock.
    /// </summary>
    public class HangingKey : Interactable
    {
        [SerializeField] private KeyBoard board;
        [SerializeField, Min(1)] private int number = 1;
        [Tooltip("The key itself (hidden while carried or once it is in the lock).")]
        [SerializeField] private GameObject visuals;
        [Tooltip("The tag, turned red once the key has been tried and did not fit.")]
        [SerializeField] private Renderer tagRenderer;
        [SerializeField] private Material triedMaterial;

        private bool carried;

        public KeyBoard Board => board;
        public int Number => number;
        /// <summary>Tried in the lock and did not fit.</summary>
        public bool DidNotFit { get; private set; }
        /// <summary>Opened the gate and stays in the lock.</summary>
        public bool InLock { get; private set; }

        public override string Prompt => DidNotFit ? $"Take key {number}  (did not fit)" : $"Take key {number}";

        public override bool CanInteract => base.CanInteract && !carried && !InLock;

        public override void Interact(Transform user)
        {
            if (user == null || !user.TryGetComponent(out PlayerKeys keys))
                return;
            keys.Take(this);
            AudioConfig config = SoundSystem.Instance != null ? SoundSystem.Instance.Config : null;
            if (config != null && config.KeyPickup != null)
                SoundSystem.PlayFlat(new[] { config.KeyPickup }, config.KeyLevel, 0.06f);
        }

        /// <summary>Called by PlayerKeys: the key leaves its hook or goes back on it.</summary>
        public void SetCarried(bool isCarried)
        {
            carried = isCarried;
            Refresh();
        }

        /// <summary>The key was tried in the lock; true if it opened the gate.</summary>
        public bool TryInLock()
        {
            if (board != null && board.Fits(number))
            {
                InLock = true;
                Refresh();
                return true;
            }
            DidNotFit = true;
            return false;
        }

        private void Refresh()
        {
            if (visuals != null)
                visuals.SetActive(!carried && !InLock);
            if (DidNotFit && tagRenderer != null && triedMaterial != null)
                tagRenderer.sharedMaterial = triedMaterial;
        }
    }
}
