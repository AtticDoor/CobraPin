using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using System.Collections.Generic;

/// <summary>
/// Owns the persistent display pieces (shared video + player panel).
/// Activates the matching ModeOverlay when a mode starts.
/// </summary>
public class DisplayController : MonoBehaviour
{
    public static DisplayController Instance { get; private set; }

    [Header("Video (single shared player)")]
    public VideoPlayer videoPlayer;
    public RawImage videoDisplay;

    [Header("Players")]
    public PlayerPanel playerPanel;

    [Header("Mode Overlays")]
    public List<ModeOverlay> overlays = new List<ModeOverlay>();

    private ModeOverlay _currentOverlay;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnEnable()
    {
        BcpBridge.OnModeStart += OnModeStart;
    }

    private void OnDisable()
    {
        BcpBridge.OnModeStart -= OnModeStart;
    }

    private void Start()
    {
        // Hide all overlays at start
        foreach (var o in overlays)
            if (o) o.gameObject.SetActive(false);

        // Default to attract if present
        ActivateOverlay("attract");
    }

    private void OnModeStart(string modeName)
    {
        Debug.Log("[Display] Mode started: " + modeName);
        ActivateOverlay(modeName);
    }

    private void ActivateOverlay(string modeName)
    {
        // Deactivate previous
        if (_currentOverlay != null)
            _currentOverlay.Deactivate(videoPlayer, videoDisplay);

        ModeOverlay next = overlays.Find(o => o != null && o.modeName == modeName);
        _currentOverlay = next;

        if (next != null)
            next.Activate(videoPlayer, videoDisplay);
        else
        {
            // No overlay for this mode — just stop video and hide display
            if (videoPlayer) videoPlayer.Stop();
            if (videoDisplay) videoDisplay.gameObject.SetActive(false);
        }

        // Player panel: hide in attract, show otherwise
        bool showPlayers = modeName != "attract";
        ShowPlayers(showPlayers);
    }

    // ---------- Players ----------

    public void ShowPlayers(bool show)
    {
        playerPanel?.Show(show);
    }

    public void SetCurrentPlayer(int index) => playerPanel?.SetCurrentPlayer(index);
    public void SetPlayerCount(int count)   => playerPanel?.SetActivePlayerCount(count);
    public void SetScore(int player, long score) => playerPanel?.SetScore(player, score);
    public void SetBall(int player, int ball)    => playerPanel?.SetBall(player, ball);
}
