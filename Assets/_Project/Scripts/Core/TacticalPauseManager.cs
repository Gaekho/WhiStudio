using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WhiStudio.Core
{
    public sealed class TacticalPauseManager : MonoBehaviour
    {
        public static TacticalPauseManager Instance { get; private set; }
        public bool IsPaused { get; private set; }
        public event Action<bool> OnPauseStateChanged;

        private float resumeScale = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!Instance)
                new GameObject(nameof(TacticalPauseManager)).AddComponent<TacticalPauseManager>();
        }

        private void Awake()
        {
            if (Instance && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        // Update keeps receiving input at timeScale 0. Future command input should
        // also run in Update, using Time.unscaledDeltaTime for input timers.
        private void Update()
        {
            if (Instance == this && Keyboard.current?.spaceKey.wasPressedThisFrame == true)
                TogglePause();
        }

        public void TogglePause() => SetPaused(!IsPaused);

        public void SetPaused(bool paused)
        {
            if (Instance != this || IsPaused == paused)
                return;

            if (paused)
                resumeScale = Time.timeScale;

            IsPaused = paused;
            Time.timeScale = paused ? 0f : resumeScale;
            OnPauseStateChanged?.Invoke(paused);
        }

        private void OnDisable() => SetPaused(false);

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
