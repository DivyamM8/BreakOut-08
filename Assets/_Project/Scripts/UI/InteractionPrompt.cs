using BreakOut08.Player;
using TMPro;
using UnityEngine;

namespace BreakOut08.UI
{
    /// <summary>Shows "E  Open door" (etc.) while the player looks at something usable; hidden otherwise.</summary>
    public class InteractionPrompt : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text label;

        private string shownPrompt;

        private void Awake()
        {
            group.alpha = 0f;
        }

        private void LateUpdate()
        {
            string prompt = interactor != null && interactor.isActiveAndEnabled && interactor.Focus != null ? interactor.Focus.Prompt : null;
            if (prompt == shownPrompt)
                return;

            shownPrompt = prompt;
            group.alpha = prompt != null ? 1f : 0f;
            if (prompt != null)
                label.text = $"<b>E</b>   {prompt}";
        }
    }
}
