using System.Collections.Generic;

/// <summary>
/// Flexible mode state. Extend as you learn what states you actually need.
/// </summary>
public enum ModeState
{
    Inactive,
    Starting,
    Active,
    Ending,
    // add more later (e.g. Paused, Completed, etc.)
}

/// <summary>
/// Pure static cache of mode states.
/// </summary>
public static class ModeStateCache
{
    private static readonly Dictionary<string, ModeState> _modes = new();

    public static void Set(string modeName, ModeState state)
    {
        if (string.IsNullOrEmpty(modeName)) return;
        _modes[modeName] = state;
    }

    public static ModeState Get(string modeName)
    {
        return _modes.TryGetValue(modeName, out ModeState state) ? state : ModeState.Inactive;
    }

    public static bool IsActive(string modeName) => Get(modeName) == ModeState.Active;

    public static void Clear(string modeName) => _modes.Remove(modeName);

    // Exposed for the Inspector debugger
    public static IReadOnlyDictionary<string, ModeState> All => _modes;
}
