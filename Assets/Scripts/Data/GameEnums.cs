namespace TheLastHouse.Data
{
    public enum GhostType
    {
        Stalker = 0,
        Shadow = 1,
        Crawler = 2,
        Mimic = 3,
        Phantom = 4
    }

    public enum GhostAIState
    {
        Patrol = 0,
        Investigate = 1,
        Chase = 2,
        Hide = 3,
        Ambush = 4,
        Jumpscare = 5,
        Vanish = 6,
        Stunned = 7
    }

    public enum Difficulty
    {
        Story = 0,
        Normal = 1,
        Nightmare = 2
    }

    public enum PlayerVitalState
    {
        Alive = 0,
        Downed = 1,
        Dead = 2,
        Escaped = 3
    }

    public enum GamePhase
    {
        Menu = 0,
        Lobby = 1,
        GhostSelection = 2,
        Loading = 3,
        Playing = 4,
        Results = 5
    }

    public enum InteractableKind
    {
        Key = 0,
        Fuse = 1,
        Door = 2,
        Puzzle = 3,
        EscapeGate = 4,
        Battery = 5,
        Note = 6
    }

    public enum QualityTier
    {
        Low = 0,
        Medium = 1,
        High = 2
    }
}
