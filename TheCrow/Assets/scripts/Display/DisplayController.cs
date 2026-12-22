using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Owns the persistent display pieces (video + player panel).
/// Listens for mode starts and shows/hides attract vs game UI.
/// </summary>
public class DisplayController : MonoBehaviour
{
    public static DisplayController Instance { get; private set; }

    [Header("Video (single shared player)")]
    public VideoPlayer videoPlayer;
    public RawImage videoDisplay;

    [Header("Players")]
    public PlayerPanel playerPanel;

    [Header("Layers")]
    public GameObject attractLayer;
    public GameObject modeOverlayRoot;   // parent for mode-specific interactive UI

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
        // Default to attract until a game starts
        ShowAttract(true);
    }

    private void OnModeStart(string modeName)
    {
        Debug.Log("[Display] Mode started: " + modeName);

        switch (modeName)
        {
            case "attract":
                ShowAttract(true);
                break;

            case "base":
            case "game":
                ShowAttract(false);
                break;

            // Video modes (spittoon, etc.) keep the player panel visible.
            // The mode GameObject itself handles its own assets.
            default:
                ShowAttract(false);
                break;
        }
    }

    // ---------- Video ----------

    public void PlayLoop(VideoClip clip)
    {
        if (videoPlayer == null || clip == null) return;
        videoPlayer.clip = clip;
        videoPlayer.isLooping = true;
        videoPlayer.Play();
        if (videoDisplay) videoDisplay.gameObject.SetActive(true);
    }

    public void PlayOnce(VideoClip clip)
    {
        if (videoPlayer == null || clip == null) return;
        videoPlayer.clip = clip;
        videoPlayer.isLooping = false;
        videoPlayer.Play();
        if (videoDisplay) videoDisplay.gameObject.SetActive(true);
    }

    public void StopVideo()
    {
        if (videoPlayer) videoPlayer.Stop();
        if (videoDisplay) videoDisplay.gameObject.SetActive(false);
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

    // ---------- Layers ----------

    public void ShowAttract(bool show)
    {
        if (attractLayer) attractLayer.SetActive(show);
        ShowPlayers(!show);   // hide players in attract, show them in game
    }

    public void SetModeOverlayActive(bool active)
    {
        if (modeOverlayRoot) modeOverlayRoot.SetActive(active);
    }
}
