using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastHouse.Data
{
    /// <summary>
    /// Local session settings shared across menu, lobby, ghost selection and gameplay scenes.
    /// </summary>
    [Serializable]
    public class SessionConfig
    {
        public string DisplayName = "Survivor";
        public string RoomCode = "";
        public string RelayJoinCode = "";
        public bool IsHost = false;
        public int GhostCount = 3;
        public Difficulty Difficulty = Difficulty.Normal;
        public List<GhostType> ActiveGhosts = new List<GhostType>();
        public int LevelSeed = 1947;

        public void ClampAndFillGhosts()
        {
            GhostCount = Mathf.Clamp(GhostCount, GameConfig.MinGhosts, GameConfig.MaxGhosts);
            ActiveGhosts.Clear();
            for (int i = 0; i < GhostCount; i++)
            {
                ActiveGhosts.Add((GhostType)i);
            }
        }

        public GhostDefinition[] BuildGhostLibrary()
        {
            GhostDefinition[] defaults = GhostDefinition.CreateDefaults();
            GhostDefinition[] library = Resources.LoadAll<GhostDefinition>("Data/Ghosts");
            if (library == null || library.Length < 5) return defaults;
            GhostDefinition[] result = new GhostDefinition[5];
            for (int i = 0; i < defaults.Length; i++)
            {
                result[i] = GhostDefinition.Find(defaults[i].Type, library);
            }
            return result;
        }
    }
}
