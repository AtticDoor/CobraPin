using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class BcpBridge : MonoBehaviour
{
    public static event Action<string> OnModeStart;

    public int port = 5050;
    public TMP_Text scoreText;
    public string machineFolder = @"C:\\CobraPin\\TheCrow\\Assets\\StreamingAssets\\MpfMachineFolder";
    public bool textUi = true;

    [Header("Debug")]
    public string lastLog = "none";
    public string lastLine = "none";
    public int lineCount;

    private TcpListener _listener;
    private Thread _thread;
    private volatile bool _running;
    private NetworkStream _stream;
    private readonly object _lock = new();
    private string _pendingScore;
    private readonly Queue<string> _pendingModes = new();
    private Process _mpf;

    // Queues for main-thread cache updates
    private readonly Queue<(string name, bool active)> _pendingSwitches = new();
    private readonly Queue<(string name, ModeState state)> _pendingModeStates = new();

    private readonly Queue<string> _logQueue = new();
    private readonly object _logLock = new();

    private readonly Dictionary<Key, (string sw, string ev, bool toggle)> _map = new()
    {
        { Key.Z, ("s_flipper_left", null, true) },
        { Key.X, ("s_flipper_right", null, false) },
        { Key.C, ("s_shooter_lane", null, false) },
        { Key.G, ("s_pop_bottom", null, false) },
        { Key.H, ("s_5bank_middle", null, false) },
        { Key.I, ("s_lr_standup", null, false) },
        { Key.W, ("s_right_slingshot", null, false) },
        { Key.E, ("s_shark_scoop", null, false) },
        { Key.V, ("s_ball_launch_button", null, false) },
        { Key.B, ("s_vuk_left", null, true) },
        { Key.S, ("s_start_btn", null, false) },
        { Key.Q, ("s_right_inlane", null, false) },
        { Key.Digit1, ("s_trough1", null, true) },
        { Key.Digit2, ("s_trough2", null, true) },
        { Key.Digit3, ("s_trough3", null, true) },
        { Key.Digit4, ("s_trough4", null, true) },
        { Key.Digit5, ("s_trough5", null, true) },
        { Key.P, ("s_plunger", null, true) },
        { Key.N, (null, "base_start", false) },
        { Key.M, (null, "base_stop", false) },
        { Key.L, (null, "mode_attract_started", false) },
    };

    private readonly Dictionary<string, bool> _toggle = new();

    void Log(string msg)
    {
        lock (_logLock) { _logQueue.Enqueue(msg); }
    }

    void Start()
    {
        KillMpf();
        lastLog = "Start() entered";
        UnityEngine.Debug.Log("[BCP] Start() entered");
        try
        {
            _listener = new TcpListener(IPAddress.Any, port);
            _listener.Start();
            _running = true;
            _thread = new Thread(Listen) { IsBackground = true };
            _thread.Start();
            lastLog = "Listener started on " + port;
            Invoke(nameof(LaunchMpf), 1f);
        }
        catch (Exception e)
        {
            lastLog = "Start failed: " + e.Message;
            UnityEngine.Debug.LogError("[BCP] Start failed: " + e);
        }
    }

    void LaunchMpf()
    {
        string args = textUi ? "/k mpf -t -v -a" : "/k mpf -v -a";
        var psi = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = args,
            WorkingDirectory = machineFolder,
            UseShellExecute = true
        };
        _mpf = Process.Start(psi);
        lastLog = "MPF launched";
    }

    void Listen()
    {
        Log("Listen thread started");
        while (_running)
        {
            try
            {
                if (!_listener.Pending()) { Thread.Sleep(100); continue; }

                var client = _listener.AcceptTcpClient();
                Log("Client accepted");
                _stream = client.GetStream();
                var reader = new StreamReader(_stream, Encoding.UTF8);

                string line;
                while (_running && (line = reader.ReadLine()) != null)
                {
                    lastLine = line;
                    lineCount++;
                    Log("<< " + line);

                    if (line.StartsWith("hello", StringComparison.OrdinalIgnoreCase))
                    {
                        Send("hello?version=1.1");
                        Send("register_trigger?event=mode_start");
                        Send("register_trigger?event=mode_started");
                        Send("register_trigger?event=mode_stop");
                        Send("register_trigger?event=mode_stopped");
                        Send("register_trigger?event=player_score");
                        Send("register_trigger?event=player_variable");
                        Send("register_trigger?event=ball_started");
                        Send("register_trigger?event=game_started");
                        Send("monitor_start?category=player_vars");
                        Send("monitor_start?category=modes");
                        Send("monitor_start?category=switches");   // <-- new
                        Log("monitoring player_vars, modes, and switches");

                        Log("registered");
                        continue;
                    }

                    if (line.IndexOf("reset", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        Send("reset_complete");
                        Log("sent reset_complete");
                        continue;
                    }

                    // Switch messages: switch?name=s_flipper_left&state=1
                    if (line.StartsWith("switch?", StringComparison.OrdinalIgnoreCase))
                    {
                        string swName = Get(line, "name");
                        string stateStr = Get(line, "state");
                        if (!string.IsNullOrEmpty(swName) && int.TryParse(stateStr, out int st))
                        {
                            lock (_lock) _pendingSwitches.Enqueue((swName, st == 1));
                            Log($"queued switch {swName} = {st}");
                        }
                        continue;
                    }

                    // Queue mode changes for the main thread
                    if (line.Contains("trigger?name=game_started") || line.Contains("trigger?name=ball_started"))
                    {
                        lock (_lock) _pendingModes.Enqueue("base");
                        lock (_lock) _pendingModeStates.Enqueue(("base", ModeState.Active));
                        Log("queued base");
                    }

                    if (line.IndexOf("score", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        var v = Get(line, "value") ?? Get(line, "score");
                        if (v != null && int.TryParse(v, out _))
                        {
                            _pendingScore = v;
                            Log("score=" + v);
                        }
                    }

                    // Robust mode_start handling
                    if (line.StartsWith("mode_start", StringComparison.OrdinalIgnoreCase) ||
                        line.Contains("mode_start?") ||
                        line.Contains("mode_started"))
                    {
                        string name = Get(line, "name");
                        if (!string.IsNullOrEmpty(name))
                        {
                            lock (_lock) _pendingModes.Enqueue(name);
                            lock (_lock) _pendingModeStates.Enqueue((name, ModeState.Active));
                            Log("queued mode_start: " + name);
                        }
                    }

                    // mode_stop / mode_stopped
                    if (line.StartsWith("mode_stop", StringComparison.OrdinalIgnoreCase) ||
                        line.Contains("mode_stop?") ||
                        line.Contains("mode_stopped"))
                    {
                        string name = Get(line, "name");
                        if (!string.IsNullOrEmpty(name))
                        {
                            lock (_lock) _pendingModeStates.Enqueue((name, ModeState.Inactive));
                            Log("queued mode_stop: " + name);
                        }
                    }
                }

                Log("Client disconnected");
                _stream = null;
                client.Close();
            }
            catch (Exception ex)
            {
                Log("exception: " + ex.Message);
                Thread.Sleep(500);
            }
        }
    }

    string Get(string line, string key)
    {
        foreach (var p in line.Split('&'))
        {
            var kv = p.Split('=');
            if (kv.Length == 2 && kv[0].Contains(key))
            {
                string val = Uri.UnescapeDataString(kv[1]);
                int colon = val.IndexOf(':');
                if (colon >= 0) val = val.Substring(colon + 1);
                return val;
            }
        }
        return null;
    }

    public void Send(string msg)
    {
        lock (_lock)
        {
            if (_stream == null || !_stream.CanWrite) return;
            var b = Encoding.UTF8.GetBytes(msg + "\n");
            _stream.Write(b, 0, b.Length);
        }
    }

    void Update()
    {
        lock (_logLock)
        {
            while (_logQueue.Count > 0)
            {
                string m = _logQueue.Dequeue();
                lastLog = m;
                UnityEngine.Debug.Log("[BCP] " + m);
            }
        }

        lock (_lock)
        {
            // Apply switch updates to the cache
            while (_pendingSwitches.Count > 0)
            {
                var (name, active) = _pendingSwitches.Dequeue();
                SwitchStateCache.Set(name, active);
            }

            // Apply mode state updates to the cache
            while (_pendingModeStates.Count > 0)
            {
                var (name, state) = _pendingModeStates.Dequeue();
                ModeStateCache.Set(name, state);
            }

            while (_pendingModes.Count > 0)
            {
                string mode = _pendingModes.Dequeue();
                OnModeStart?.Invoke(mode);
            }
        }

        if (_pendingScore != null && scoreText != null)
        {
            scoreText.text = _pendingScore;
            _pendingScore = null;
        }

        var kb = Keyboard.current;
        if (kb == null) return;

        foreach (var kv in _map)
        {
            if (!kb[kv.Key].wasPressedThisFrame) continue;
            var (sw, ev, tog) = kv.Value;
            if (ev != null) { Send($"trigger?name={ev}"); continue; }
            if (tog)
            {
                bool n = !_toggle.GetValueOrDefault(sw);
                _toggle[sw] = n;
                Send($"switch?name={sw}&state={(n ? 1 : 0)}");
            }
            else
            {
                Send($"switch?name={sw}&state=1");
                StartCoroutine(Release(sw));
            }
        }

        if (kb.f1Key.wasPressedThisFrame)  Send("trigger?name=test_flipper_left");
        if (kb.f2Key.wasPressedThisFrame)  Send("trigger?name=test_flipper_right");
        if (kb.f3Key.wasPressedThisFrame)  Send("trigger?name=test_flipper_upper_right");
        if (kb.f4Key.wasPressedThisFrame)  Send("trigger?name=test_trough_upkicker");
        if (kb.f5Key.wasPressedThisFrame)  Send("trigger?name=test_3bank_reset");
        if (kb.f6Key.wasPressedThisFrame)  Send("trigger?name=test_gate_left_pulse");
        if (kb.f7Key.wasPressedThisFrame)  Send("trigger?name=test_gate_right_pulse");
        if (kb.f8Key.wasPressedThisFrame)  Send("trigger?name=test_vuk_left");
        if (kb.f9Key.wasPressedThisFrame)  Send("trigger?name=test_auto_launch");
        if (kb.f10Key.wasPressedThisFrame) Send("trigger?name=test_slingshot_right");
        if (kb.f11Key.wasPressedThisFrame) Send("trigger?name=test_slingshot_left");
        if (kb.f12Key.wasPressedThisFrame)
        {
            Send("trigger?name=test_pop_bottom");
            Send("trigger?name=test_pop_left");
            Send("trigger?name=test_pop_right");
        }
    }

    IEnumerator Release(string sw)
    {
        yield return new WaitForSeconds(0.12f);
        Send($"switch?name={sw}&state=0");
    }

    void OnDestroy()
    {
        _running = false;
        try { _listener?.Stop(); } catch { }
        if (_mpf != null && !_mpf.HasExited) _mpf.Kill();
    }

    void OnApplicationQuit()
    {
        KillMpf();
    }

    void OnDisable()
    {
        KillMpf();
    }

    void KillMpf()
    {
        _running = false;
        try { _listener?.Stop(); } catch { }

        if (_mpf != null && !_mpf.HasExited)
        {
            try { _mpf.Kill(); } catch { }
        }

        // kill any leftover mpf or python processes that look like MPF
        try
        {
            foreach (var p in Process.GetProcessesByName("mpf"))
            {
                try { p.Kill(); } catch { }
            }

            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    string name = p.ProcessName.ToLower();
                    if (name == "python" || name == "pythonw" || name == "cmd")
                    {
                        string title = "";
                        try { title = p.MainWindowTitle; } catch { }
                        if (title.Contains("mpf") || title.Contains("Mission Pinball"))
                            p.Kill();
                    }
                }
                catch { }
            }
        }
        catch { }
    }
}
