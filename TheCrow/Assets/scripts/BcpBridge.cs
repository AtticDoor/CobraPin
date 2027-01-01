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
using TMPro;

public class BcpBridge : MonoBehaviour
{
    public static event Action<string> OnModeStart;

    public int port = 5050;
    public TMP_Text scoreText;
    public string machineFolder = @"C:\\CobraPin\\TheCrow\\Assets\\StreamingAssets\\MpfMachineFolder";
    public bool textUi = true;

    /// <summary>
    /// When true, launches MPF with real hardware config (config only).
    /// When false, launches with VPE override (config,config_vpe) for virtual testing.
    /// Toggle in the Inspector to swap without code changes.
    /// </summary>
    public bool UseRealHardware = true;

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
    private readonly Queue<Action> _pendingPlayerActions = new();

    private readonly Queue<string> _logQueue = new();
    private readonly object _logLock = new();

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
        // Choose config based on UseRealHardware toggle.
        // Real: just "config". Virtual/VPE: "config,config_vpe".
        string configArg = UseRealHardware ? "config" : "config,config_vpe";

        // Use python (not py) so it hits the working MPF environment.
        string args = textUi
            ? "/k python -m mpf -c " + configArg + " -t -v -a"
            : "/k python -m mpf -c " + configArg + " -v -a";
        var psi = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = args,
            WorkingDirectory = machineFolder,
            UseShellExecute = true
        };
        _mpf = Process.Start(psi);
        lastLog = "MPF launched with " + configArg;
        UnityEngine.Debug.Log("[BCP] Launched MPF with config: " + configArg);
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
                        Send("register_trigger?event=player_turn_started");
                        Send("monitor_start?category=player_vars");
                        Send("monitor_start?category=modes");
                        Send("monitor_start?category=switches");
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

                    // Switch messages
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

                    // ---- Player data ----
                    ParsePlayerMessage(line);

                    // Queue mode changes for the main thread
                    if (line.Contains("trigger?name=game_started") || line.Contains("trigger?name=ball_started"))
                    {
                        lock (_lock) _pendingModes.Enqueue("base");
                        lock (_lock) _pendingModeStates.Enqueue(("base", ModeState.Active));
                        Log("queued base");
                    }

                    if (line.IndexOf("score", StringComparison.OrdinalIgnoreCase) >= 0 && !line.Contains("player_score") && !line.Contains("player_variable"))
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

    void ParsePlayerMessage(string line)
    {
        // player_score?player_num=1&value=12345
        if (line.Contains("player_score"))
        {
            int player = ParsePlayerIndex(line);
            string val = Get(line, "value") ?? Get(line, "score");
            if (player >= 0 && long.TryParse(val, out long score))
            {
                lock (_lock) _pendingPlayerActions.Enqueue(() => PlayerStateCache.SetScore(player, score));
                Log($"queued score P{player + 1}={score}");
            }
            return;
        }

        // player_variable?name=ball&value=2&player_num=1
        // player_variable?name=name&value=...&player_num=1
        // player_variable?name=score&value=...&player_num=1
        if (line.Contains("player_variable"))
        {
            int player = ParsePlayerIndex(line);
            string varName = Get(line, "name");
            string val = Get(line, "value");
            if (player < 0 || string.IsNullOrEmpty(varName)) return;

            if (varName == "score" && long.TryParse(val, out long score))
                lock (_lock) _pendingPlayerActions.Enqueue(() => PlayerStateCache.SetScore(player, score));
            else if (varName == "ball" && int.TryParse(val, out int ball))
                lock (_lock) _pendingPlayerActions.Enqueue(() => PlayerStateCache.SetBall(player, ball));
            else if (varName == "name" && !string.IsNullOrEmpty(val))
                lock (_lock) _pendingPlayerActions.Enqueue(() => PlayerStateCache.SetName(player, val));

            return;
        }

        // player_turn_started?player_num=1
        if (line.Contains("player_turn_started"))
        {
            int player = ParsePlayerIndex(line);
            if (player >= 0)
                lock (_lock) _pendingPlayerActions.Enqueue(() => PlayerStateCache.SetCurrentPlayer(player));
            return;
        }

        // ball_started?player_num=1&ball=2
        if (line.Contains("ball_started"))
        {
            int player = ParsePlayerIndex(line);
            string ballStr = Get(line, "ball");
            if (player >= 0)
            {
                lock (_lock) _pendingPlayerActions.Enqueue(() => PlayerStateCache.SetCurrentPlayer(player));
                if (int.TryParse(ballStr, out int ball))
                    lock (_lock) _pendingPlayerActions.Enqueue(() => PlayerStateCache.SetBall(player, ball));
            }
            return;
        }

        // game_started?num_players=2  (or players=)
        if (line.Contains("game_started"))
        {
            string n = Get(line, "num_players") ?? Get(line, "players") ?? Get(line, "player_count");
            if (int.TryParse(n, out int count))
                lock (_lock) _pendingPlayerActions.Enqueue(() => PlayerStateCache.SetPlayerCount(count));
            else
                lock (_lock) _pendingPlayerActions.Enqueue(() => PlayerStateCache.Reset());
            return;
        }
    }

    int ParsePlayerIndex(string line)
    {
        // MPF player numbers are 1-based
        string p = Get(line, "player_num") ?? Get(line, "player");
        if (int.TryParse(p, out int n) && n >= 1)
            return n - 1;
        return -1;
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
            while (_pendingSwitches.Count > 0)
            {
                var (name, active) = _pendingSwitches.Dequeue();
                SwitchStateCache.Set(name, active);
            }

            while (_pendingModeStates.Count > 0)
            {
                var (name, state) = _pendingModeStates.Dequeue();
                ModeStateCache.Set(name, state);

                if (name == "spittoon")
                {
                    var videoMode = FindObjectOfType<BaseVideoMode>();
                    if (videoMode != null)
                    {
                        if (state == ModeState.Active && !videoMode.isActive)
                            videoMode.StartMode();
                        else if (state == ModeState.Inactive && videoMode.isActive)
                            videoMode.EndMode();
                    }
                }
            }

            while (_pendingPlayerActions.Count > 0)
            {
                var action = _pendingPlayerActions.Dequeue();
                action?.Invoke();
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
    }

    void OnDestroy()
    {
        KillMpf();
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

        // Kill the whole process tree we started (cmd + python child)
        if (_mpf != null && !_mpf.HasExited)
        {
            try
            {
                var killer = new ProcessStartInfo
                {
                    FileName = "taskkill",
                    Arguments = "/F /T /PID " + _mpf.Id,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                Process.Start(killer)?.WaitForExit(2000);
            }
            catch { }
            try { _mpf.Kill(); } catch { }
        }

        // Also clean up any leftover mpf / python -m mpf processes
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
                        if (title.Contains("mpf") || title.Contains("Mission Pinball") || title.Contains("python -m mpf"))
                            p.Kill();
                    }
                }
                catch { }
            }
        }
        catch { }
    }
}
