using System.Collections.Generic;

/// <summary>
/// Pure static cache of switch states.
/// Updated only when BCP switch messages arrive.
/// Safe to read from anywhere (Update, events, etc.).
/// </summary>
public static class SwitchStateCache
{
    private static readonly Dictionary<string, bool> _states = new();

    public static void Set(string name, bool active)
    {
        if (string.IsNullOrEmpty(name)) return;
        _states[name] = active;
    }

    public static bool IsActive(string name)
    {
        return _states.TryGetValue(name, out bool active) && active;
    }

    public static bool TryGet(string name, out bool active)
    {
        return _states.TryGetValue(name, out active);
    }

    // Convenience properties for the most common flippers
    public static bool LeftFlipper  => IsActive("s_flipper_left");
    public static bool RightFlipper => IsActive("s_flipper_right");

    // Exposed for the Inspector debugger
    public static IReadOnlyDictionary<string, bool> All => _states;
}
