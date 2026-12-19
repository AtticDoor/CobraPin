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
    public int port = 5050;
    public TMP_Text scoreText;
    public string machineFolder = @"C:\CobraPin\TheCrow\Assets\StreamingAssets\MpfMachineFolder";

    private TcpListener _listener;
    private Thread _thread;
    private volatile bool _running;
    private NetworkStream _stream;
    private readonly object _lock = new();
    private string _pendingScore;
    private Process _mpf;
    public bool textUi = true;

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

    void Start()
    {
        try
        {
            _listener = new TcpListener(IPAddress.Any, port);
            _listener.Start();
            _running = true;
            _thread = new Thread(Listen) { IsBackground = true };
            _thread.Start();
            UnityEngine.Debug.Log("[BCP] Listening");
            Invoke(nameof(LaunchMpf), 1f);
        }
        catch (Exception e) { UnityEngine.Debug.LogError(e.Message); }
    }

void LaunchMpf()
{
    string args = textUi ? "/k mpf -t" : "/k mpf";
    var psi = new ProcessStartInfo
    {
        FileName = "cmd.exe",
        Arguments = args,
        WorkingDirectory = machineFolder,
        UseShellExecute = true
    };
    _mpf = Process.Start(psi);
    UnityEngine.Debug.Log("[BCP] Launched MPF" + (textUi ? " (text UI)" : ""));
}

    void Listen()
    {
        while (_running)
        {
            try
            {
                if (!_listener.Pending()) { Thread.Sleep(50); continue; }
                using var client = _listener.AcceptTcpClient();
                _stream = client.GetStream();
                using var reader = new StreamReader(_stream, Encoding.UTF8);
                UnityEngine.Debug.Log("[BCP] Connected");
                string line;
                while (_running && (line = reader.ReadLine()) != null)
                {
                    if (line.Contains("player_variable") && line.Contains("score"))
                    {
                        var v = Get(line, "value");
                        if (v != null) _pendingScore = v;
                    }
                }
            }
            catch { }
            _stream = null;
        }
    }

    string Get(string line, string key)
    {
        foreach (var p in line.Split('&'))
        {
            var kv = p.Split('=');
            if (kv.Length == 2 && kv[0].Contains(key))
                return Uri.UnescapeDataString(kv[1]);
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
}