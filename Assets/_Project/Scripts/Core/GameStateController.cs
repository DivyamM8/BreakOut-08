using System;
using BreakOut08.Timer;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BreakOut08.Core
{
    public enum GameState
    {
        Playing,
        Paused,
        Failed,
        Escaped,
    }

    /// <summary>Why a run failed: the countdown ran out (the bombs) or the player died with no respawn left.</summary>
    public enum FailReason
    {
        Countdown,
        Killed,
    }

    /// <summary>
    /// Small game state machine. Countdown expiry, or a death with no respawn left (Die), means Failed (Reason says which;
    /// expiry is always final, §2.8): the listed player components are
    /// switched off and the world freezes (Time.timeScale = 0). The pause menu (Esc) calls SetPaused: time and sound
    /// freeze, the same player components are switched off, and on resume each gets back the state it had. Reaching the helicopter means Escaped (Escape): the countdown
    /// stops and the same player components are switched off, but the world keeps running for the escape sequence.
    /// </summary>
    public class GameStateController : MonoBehaviour
    {
        [SerializeField] private CountdownTimer timer;
        [Tooltip("Components switched off on Game Over, e.g. the player's input, movement and cursor lock.")]
        [SerializeField] private Behaviour[] disableOnFailure = new Behaviour[0];

        public GameState State { get; private set; } = GameState.Playing;

        private bool[] enabledBeforePause;

        /// <summary>Why the run failed (valid once State is Failed).</summary>
        public FailReason Reason { get; private set; }

        /// <summary>Raised whenever the state changes; passes the new state.</summary>
        public event Action<GameState> StateChanged;

        private void Awake()
        {
            // A restart reloads the scene; make sure the new run is not frozen.
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (timer == null)
                Debug.LogError("GameStateController needs the CountdownTimer.", this);
        }

        private void OnEnable()
        {
            if (timer != null)
                timer.Expired += Fail;
        }

        private void OnDisable()
        {
            if (timer != null)
                timer.Expired -= Fail;
        }

        public void SetPaused(bool paused)
        {
            if (State == GameState.Failed || State == GameState.Escaped)
                return;

            if (paused == (State == GameState.Paused))
                return;
            if (paused)
            {
                enabledBeforePause = new bool[disableOnFailure.Length];
                for (int i = 0; i < disableOnFailure.Length; i++)
                    enabledBeforePause[i] = disableOnFailure[i] != null && disableOnFailure[i].enabled;
                DisablePlayer();
            }
            else if (enabledBeforePause != null)
            {
                for (int i = 0; i < disableOnFailure.Length && i < enabledBeforePause.Length; i++)
                {
                    if (disableOnFailure[i] != null)
                        disableOnFailure[i].enabled = enabledBeforePause[i];
                }
            }
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            ChangeState(paused ? GameState.Paused : GameState.Playing);
        }

        /// <summary>Back to the title screen (the first scene in the build).</summary>
        public void QuitToMenu()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(0);
        }

        /// <summary>Reloads the scene for a fresh run.</summary>
        public void Restart()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>The player reached the extraction: stop the countdown and hand control to the escape sequence.</summary>
        public void Escape()
        {
            if (State == GameState.Failed || State == GameState.Escaped)
                return;

            if (timer != null)
                timer.Stop();
            DisablePlayer();
            Time.timeScale = 1f;
            ChangeState(GameState.Escaped);
        }

        /// <summary>The player died with no respawn left: Game Over (the respawn itself is the RespawnController's job).</summary>
        public void Die()
        {
            if (State == GameState.Failed || State == GameState.Escaped)
                return;
            Reason = FailReason.Killed;
            DisablePlayer();
            Time.timeScale = 0f;
            ChangeState(GameState.Failed);
        }

        private void Fail()
        {
            if (State == GameState.Failed || State == GameState.Escaped)
                return;

            Reason = FailReason.Countdown;
            DisablePlayer();
            Time.timeScale = 0f;
            ChangeState(GameState.Failed);
        }

        private void DisablePlayer()
        {
            foreach (Behaviour component in disableOnFailure)
            {
                if (component != null)
                    component.enabled = false;
            }
        }

        private void ChangeState(GameState state)
        {
            if (State == state)
                return;
            State = state;
            Debug.Log($"[GameState] {state}");
            StateChanged?.Invoke(state);
        }
    }
}
