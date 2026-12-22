using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Drop this on any GameObject to see live switch and mode state in the Inspector while playing.
/// Completely optional — the static caches work without it.
/// </summary>
public class StateCacheDebugger : MonoBehaviour
{
    [Header("Live Switch States")]
    [SerializeField] private List<SwitchEntry> switches = new();

    [Header("Live Mode States")]
    [SerializeField] private List<ModeEntry> modes = new();

    [System.Serializable]
    private class SwitchEntry
    {
        public string name;
        public bool active;
    }

    [System.Serializable]
    private class ModeEntry
    {
        public string name;
        public ModeState state;
    }

    void Update()
    {
        // Refresh switch list (sorted for readability)
        switches.Clear();
        foreach (var kv in SwitchStateCache.All.OrderBy(k => k.Key))
            switches.Add(new SwitchEntry { name = kv.Key, active = kv.Value });

        // Refresh mode list (sorted for readability)
        modes.Clear();
        foreach (var kv in ModeStateCache.All.OrderBy(k => k.Key))
            modes.Add(new ModeEntry { name = kv.Key, state = kv.Value });
    }
}
