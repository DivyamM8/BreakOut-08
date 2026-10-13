using System;
using BreakOut08.Core;
using UnityEngine;

namespace BreakOut08.Timer
{
    /// <summary>
    /// The single authoritative escape countdown. It waits at the full length until StartCountdown is called (once),
    /// then counts down and stops at zero, or earlier when the player escapes (Stop). It runs on scaled game time, so pausing the game with
    /// Time.timeScale = 0 freezes it; nothing else pauses or resets it.
    /// Other systems react to its events instead of keeping their own time.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class CountdownTimer : MonoBehaviour
    {
        [SerializeField] private GameRules rules;

        private int lastWholeSecond;

        /// <summary>Raised once, when the countdown starts.</summary>
        public event Action Started;

        /// <summary>Raised whenever the remaining whole seconds (rounded up) change; passes the new value.</summary>
        public event Action<int> SecondTicked;

        /// <summary>Raised once, when the countdown reaches zero.</summary>
        public event Action Expired;

        public float RemainingSeconds { get; private set; }
        public int RemainingWholeSeconds => Mathf.CeilToInt(RemainingSeconds);
        public bool HasStarted { get; private set; }
        public bool HasExpired { get; private set; }
        public bool HasStopped { get; private set; }
        public bool IsRunning => HasStarted && !HasExpired && !HasStopped;

        private void Awake()
        {
            if (rules == null)
            {
                Debug.LogError("CountdownTimer needs a GameRules asset.", this);
                enabled = false;
                return;
            }

            RemainingSeconds = rules.EffectiveCountdownSeconds;
            lastWholeSecond = RemainingWholeSeconds;
            if (rules.DebugCountdownActive)
                Debug.LogWarning($"[CountdownTimer] Using the DEBUG countdown ({RemainingSeconds:0} s). Switch it off in GameRules for real runs.", this);
        }

        /// <summary>Starts the countdown. Calls after the first are ignored.</summary>
        public void StartCountdown()
        {
            if (HasStarted || !enabled)
                return;

            HasStarted = true;
            Debug.Log("[CountdownTimer] Countdown started.");
            Started?.Invoke();
        }

        /// <summary>Stops a running countdown for good (the player escaped). Expired is never raised afterwards.</summary>
        public void Stop()
        {
            if (!IsRunning)
                return;

            HasStopped = true;
            Debug.Log($"[CountdownTimer] Countdown stopped with {RemainingWholeSeconds} s left.");
        }

        private void Update()
        {
            if (!IsRunning)
                return;

            RemainingSeconds = Mathf.Max(0f, RemainingSeconds - Time.deltaTime);

            int wholeSeconds = RemainingWholeSeconds;
            if (wholeSeconds != lastWholeSecond)
            {
                lastWholeSecond = wholeSeconds;
                SecondTicked?.Invoke(wholeSeconds);
            }

            if (RemainingSeconds <= 0f)
            {
                HasExpired = true;
                Debug.Log("[CountdownTimer] Countdown expired.");
                Expired?.Invoke();
            }
        }
    }
}
