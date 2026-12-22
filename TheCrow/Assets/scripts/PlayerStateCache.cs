using System;

/// <summary>
/// Live player state fed by BCP. Indices are 0-based.
/// </summary>
public static class PlayerStateCache
{
    public const int MaxPlayers = 4;

    public static event Action Changed;

    private static readonly long[] _scores = new long[MaxPlayers];
    private static readonly int[] _balls = new int[MaxPlayers];
    private static readonly string[] _names = new string[MaxPlayers];

    public static int CurrentPlayer { get; private set; }
    public static int PlayerCount { get; private set; } = 1;

    static PlayerStateCache()
    {
        for (int i = 0; i < MaxPlayers; i++)
        {
            _names[i] = $"P{i + 1}";
            _balls[i] = 1;
        }
    }

    public static long GetScore(int index) => InRange(index) ? _scores[index] : 0;
    public static int GetBall(int index) => InRange(index) ? _balls[index] : 1;
    public static string GetName(int index) => InRange(index) ? _names[index] : "";

    public static void SetScore(int index, long score)
    {
        if (!InRange(index)) return;
        if (_scores[index] == score) return;
        _scores[index] = score;
        Changed?.Invoke();
    }

    public static void SetBall(int index, int ball)
    {
        if (!InRange(index)) return;
        if (_balls[index] == ball) return;
        _balls[index] = ball;
        Changed?.Invoke();
    }

    public static void SetName(int index, string name)
    {
        if (!InRange(index) || string.IsNullOrEmpty(name)) return;
        if (_names[index] == name) return;
        _names[index] = name;
        Changed?.Invoke();
    }

    public static void SetCurrentPlayer(int index)
    {
        index = Math.Clamp(index, 0, MaxPlayers - 1);
        if (CurrentPlayer == index) return;
        CurrentPlayer = index;
        Changed?.Invoke();
    }

    public static void SetPlayerCount(int count)
    {
        count = Math.Clamp(count, 1, MaxPlayers);
        if (PlayerCount == count) return;
        PlayerCount = count;
        Changed?.Invoke();
    }

    public static void Reset()
    {
        for (int i = 0; i < MaxPlayers; i++)
        {
            _scores[i] = 0;
            _balls[i] = 1;
            _names[i] = $"P{i + 1}";
        }
        CurrentPlayer = 0;
        PlayerCount = 1;
        Changed?.Invoke();
    }

    private static bool InRange(int index) => index >= 0 && index < MaxPlayers;
}
