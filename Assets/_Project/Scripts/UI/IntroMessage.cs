using BreakOut08.Timer;
using UnityEngine;

namespace BreakOut08.UI
{
    /// <summary>
    /// A short story message shown when a run starts, in the spawn room: why the prison will be bombed and what to do.
    /// It fades out after a while, or as soon as the player leaves the spawn room and the countdown starts.
    /// </summary>
    public class IntroMessage : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private CountdownTimer timer;
        [SerializeField, Min(1f)] private float showSeconds = 14f;
        [SerializeField, Min(0.05f)] private float fadeSeconds = 1f;

        private float shownAt;
        private bool closing;

        private void OnEnable()
        {
            if (timer != null)
                timer.Started += Close;
        }

        private void OnDisable()
        {
            if (timer != null)
                timer.Started -= Close;
        }

        private void Start()
        {
            shownAt = Time.unscaledTime;
            group.alpha = 0f;
        }

        private void Update()
        {
            float age = Time.unscaledTime - shownAt;
            if (!closing && age > showSeconds)
                closing = true;
            float target = closing ? 0f : 1f;
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime / fadeSeconds);
            if (closing && group.alpha <= 0f)
                gameObject.SetActive(false);
        }

        private void Close()
        {
            closing = true;
        }
    }
}
