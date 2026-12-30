using System.Diagnostics;
using UnityEngine;

public class LaunchMpf : MonoBehaviour
{
    [Tooltip("Full path to the machine folder")]
    public string machineFolder = @"C:\CobraPin\TheCrow\Assets\StreamingAssets\MpfMachineFolder";

    [Tooltip("Seconds to wait so the BCP listener is ready")]
    public float startDelay = 1.5f;

    private Process _mpf;

    void Start()
    {
        Invoke(nameof(StartMpf), startDelay);
    }

    void StartMpf()
    {
        // py is on PATH even when the mpf script is not.
        // /k keeps the window open so startup errors stay visible.
        var psi = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = "/k \"cd /d " + machineFolder + " && py -m mpf -c config,config_vpe\"",
            WorkingDirectory = machineFolder,
            UseShellExecute = true,
            CreateNoWindow = false
        };

        _mpf = Process.Start(psi);
        UnityEngine.Debug.Log("Launched MPF via py -m mpf -c config,config_vpe");
    }

    void OnDestroy()
    {
        if (_mpf != null && !_mpf.HasExited)
            _mpf.Kill();
    }
}
