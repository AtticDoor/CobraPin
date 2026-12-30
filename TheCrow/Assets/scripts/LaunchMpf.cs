using System.Diagnostics;
using System.IO;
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
        // Run the bat the same way a double-click does. Full path so cwd and PATH do not matter.
        string bat = Path.Combine(machineFolder, "run_vpe.bat");
        var psi = new ProcessStartInfo
        {
            FileName = bat,
            WorkingDirectory = machineFolder,
            UseShellExecute = true,
            CreateNoWindow = false
        };

        _mpf = Process.Start(psi);
        UnityEngine.Debug.Log("Launched " + bat);
    }

    void OnDestroy()
    {
        if (_mpf != null && !_mpf.HasExited)
            _mpf.Kill();
    }
}
