using System;

public static class PlayerStateCache
{
    public static event Action Changed;

    public static int CurrentPlayer { get; set; } = 0;
    public static int PlayerCount { get; set; } = 1;

    private static readonly long[] Scores = new long[4];
    private static readonly int[] Balls = new int[4] { 1, 1, 1, 1 };
    private static readonly string[] Names = { "Player 1", "Player 2", "Player 3", "Player 4" };

    public static string GetName(int i) => (i >= 0 && i < 4) ? Names[i] : "";
    public static long GetScore(int i) => (i >= 0 && i < 4) ? Scores[i] : 0;
    public static int GetBall(int i) => (i >= 0 && i < 4) ? Balls[i] : 1;

    public static void SetScore(int i, long score)
    {
        if (i >= 0 && i < 4) Scores[i] = score;
        Changed?.Invoke();
    }

    public static void SetBall(int i, int ball)
    {
        if (i >= 0 && i < 4) Balls[i] = ball;
        Changed?.Invoke();
    }
}
