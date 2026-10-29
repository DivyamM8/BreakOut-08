using BreakOut08.Environment;
using BreakOut08.Player;
using TMPro;
using UnityEngine;

namespace BreakOut08.UI
{
    /// <summary>
    /// The key in hand, at the bottom left above the health bar ("KEY 3", or "KEY 3  does not fit"); hidden while no
    /// key is carried. Built by BreakOut08 > Phase 16 > Set Up Keys.
    /// </summary>
    public class KeyHud : MonoBehaviour
    {
        [SerializeField] private PlayerKeys keys;
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text label;

        private HangingKey shownKey;
        private bool shownTried;

        private void LateUpdate()
        {
            if (keys == null || panel == null || label == null)
                return;
            HangingKey key = keys.HeldKey;
            panel.alpha = key != null ? 1f : 0f;
            if (key == null || (key == shownKey && key.DidNotFit == shownTried))
                return;
            shownKey = key;
            shownTried = key.DidNotFit;
            label.text = key.DidNotFit ? $"{key.Number}  <size=70%><color=#E0433A>does not fit</color></size>" : key.Number.ToString();
        }
    }
}
