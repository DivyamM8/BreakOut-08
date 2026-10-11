using UnityEngine;

namespace BreakOut08.Timer
{
    /// <summary>
    /// A 7-segment MM:SS wall clock showing the CountdownTimer. It shows the full time before the countdown starts,
    /// blinks its colon while running, and holds 00:00 after expiry. Segments are switched by swapping materials.
    /// </summary>
    public class WallClockDisplay : MonoBehaviour
    {
        public const int DigitCount = 4;
        public const int SegmentsPerDigit = 7;

        // Bit n lights segment n: a (top), b (top right), c (bottom right), d (bottom), e (bottom left), f (top left), g (middle).
        private static readonly byte[] DigitSegments =
        {
            0b0111111, 0b0000110, 0b1011011, 0b1001111, 0b1100110,
            0b1101101, 0b1111101, 0b0000111, 0b1111111, 0b1101111,
        };

        [SerializeField] private CountdownTimer timer;
        [Tooltip("Digits left to right (minutes tens, minutes ones, seconds tens, seconds ones), each with segments a-g.")]
        [SerializeField] private Renderer[] segments = new Renderer[DigitCount * SegmentsPerDigit];
        [SerializeField] private Renderer[] colonDots = new Renderer[0];
        [SerializeField] private Material litMaterial;
        [SerializeField] private Material unlitMaterial;

        private void OnEnable()
        {
            if (timer == null)
                return;
            timer.SecondTicked += OnSecondTicked;
            timer.Expired += OnExpired;
        }

        private void OnDisable()
        {
            if (timer == null)
                return;
            timer.SecondTicked -= OnSecondTicked;
            timer.Expired -= OnExpired;
        }

        private void Start()
        {
            if (timer == null)
            {
                Debug.LogWarning("WallClockDisplay has no CountdownTimer; run BreakOut08 > Build Building.", this);
                enabled = false;
                return;
            }
            Show(timer.RemainingWholeSeconds, true);
        }

        private void OnSecondTicked(int remainingSeconds)
        {
            Show(remainingSeconds, remainingSeconds % 2 == 0);
        }

        private void OnExpired()
        {
            Show(0, true);
        }

        private void Show(int totalSeconds, bool colonLit)
        {
            int minutes = Mathf.Min(totalSeconds / 60, 99);
            int seconds = totalSeconds % 60;
            SetDigit(0, minutes / 10);
            SetDigit(1, minutes % 10);
            SetDigit(2, seconds / 10);
            SetDigit(3, seconds % 10);

            foreach (Renderer dot in colonDots)
            {
                if (dot != null)
                    dot.sharedMaterial = colonLit ? litMaterial : unlitMaterial;
            }
        }

        private void SetDigit(int digitIndex, int value)
        {
            byte mask = DigitSegments[value];
            for (int segment = 0; segment < SegmentsPerDigit; segment++)
            {
                Renderer segmentRenderer = segments[digitIndex * SegmentsPerDigit + segment];
                if (segmentRenderer != null)
                    segmentRenderer.sharedMaterial = (mask & (1 << segment)) != 0 ? litMaterial : unlitMaterial;
            }
        }
    }
}
