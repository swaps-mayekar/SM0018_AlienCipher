public static class GameModeState
{
    public enum Mode
    {
        Story = 0,
        Survival = 1,
        Puzzle = 2,
        Daily = 3
    }

    public static Mode CurrentMode { get; set; } = Mode.Story;
}
