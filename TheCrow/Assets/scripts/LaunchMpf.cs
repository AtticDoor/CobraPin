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
        // run_vpe.bat uses mpf if it is on PATH, otherwise py -m mpf.
        var psi = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = "/k run_vpe.bat",
            WorkingDirectory = machineFolder,
            UseShellExecute = true,
            CreateNoWindow = false
        };

        _mpf = Process.Start(psi);
        UnityEngine.Debug.Log("Launched MPF via run_vpe.bat");
    }

    void OnDestroy()
    {
        if (_mpf != null && !_mpf.HasExited)
            _mpf.Kill();
    }
}
