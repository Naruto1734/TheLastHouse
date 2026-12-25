using System;
using TheLastHouse.Data;
using UnityEngine;

namespace TheLastHouse.Core
{
    /// <summary>
    /// Lightweight static event bus that decouples gameplay systems from UI screens.
    /// All listeners are cleared on scene change by Clear().
    /// </summary>
    public static class GameEvents
    {
        public static event Action<string> OnObjectiveChanged;
        public static event Action<string> OnToast;
        public static event Action<string> OnInteractPrompt;
        public static event Action<GhostType> OnJumpscare;
        public static event Action OnEscapeSuccess;
        public static event Action<string> OnPlayerDowned;
        public static event Action OnGameOver;
        public static event Action OnPauseToggle;

        public static void Objective(string text)
        {
            if (OnObjectiveChanged != null) OnObjectiveChanged(text);
        }

        public static void Toast(string text)
        {
            if (OnToast != null) OnToast(text);
        }

        public static void InteractPrompt(string text)
        {
            if (OnInteractPrompt != null) OnInteractPrompt(text);
        }
        public static void Jumpscare(GhostType ghost)
        {
            if (OnJumpscare != null) OnJumpscare(ghost);
        }

        public static void Escaped()
        {
            if (OnEscapeSuccess != null) OnEscapeSuccess();
        }

        public static void Downed(string playerName)
        {
            if (OnPlayerDowned != null) OnPlayerDowned(playerName);
        }

        public static void GameOver()
        {
            if (OnGameOver != null) OnGameOver();
        }

        public static void PauseToggle()
        {
            if (OnPauseToggle != null) OnPauseToggle();
        }
        public static void Clear()
        {
            OnObjectiveChanged = null;
            OnToast = null;
            OnInteractPrompt = null;
            OnJumpscare = null;
            OnEscapeSuccess = null;
            OnPlayerDowned = null;
            OnGameOver = null;
            OnPauseToggle = null;
        }
    }
}
