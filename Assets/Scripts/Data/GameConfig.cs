using UnityEngine;

namespace TheLastHouse.Data
{
    /// <summary>
    /// Global tunable constants for THE LAST HOUSE.
    /// Kept in code so every client and the host share identical rules.
    /// </summary>
    public static class GameConfig
    {
        public const int MaxPlayers = 5;
        public const int MinGhosts = 1;
        public const int MaxGhosts = 5;
        public const int MaxConnections = MaxPlayers - 1; // NGO: host + 4 clients

        public const string RoomCodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        public const int RoomCodeLength = 6; // Unity Lobby private code length

        public const float WalkSpeed = 2.35f;
        public const float SprintSpeed = 4.15f;
        public const float CrouchSpeed = 1.25f;
        public const float StaminaDrainPerSecond = 22f;
        public const float StaminaRegenPerSecond = 13f;

        public const float MaxBattery = 100f;
        public const float BatteryDrainPerSecond = 1.55f;
        public const float BatteryPickupAmount = 45f;

        public const float MaxHealth = 100f;
        public const float GhostHitDamage = 42f;
        public const float PlayerRadius = 0.32f;
        public const float PlayerHeight = 1.72f;
        public const float CrouchHeight = 1.05f;
        public const float InteractRange = 2.35f;

        public const int KeysRequired = 2;
        public const int FusesRequired = 2;

        public const int VoiceSampleRate = 12000;
        public const int VoiceFrameSamples = 240; // 20 ms

        public static string GenerateRoomCode()
        {
            char[] code = new char[RoomCodeLength];
            for (int i = 0; i < code.Length; i++)
            {
                code[i] = RoomCodeAlphabet[Random.Range(0, RoomCodeAlphabet.Length)];
            }
            return new string(code);
        }

        public static float DifficultyMultiplier(Difficulty difficulty)
        {
            if (difficulty == Difficulty.Story) return 0.72f;
            if (difficulty == Difficulty.Nightmare) return 1.32f;
            return 1f;
        }

        public static string DifficultyLabel(Difficulty difficulty)
        {
            if (difficulty == Difficulty.Story) return "STORY";
            if (difficulty == Difficulty.Nightmare) return "NIGHTMARE";
            return "NORMAL";
        }

        public static void ApplyTargetFrameRate()
        {
            Application.targetFrameRate = Application.isMobilePlatform ? 60 : 60;
            QualitySettings.vSyncCount = 0;
        }
    }
}
