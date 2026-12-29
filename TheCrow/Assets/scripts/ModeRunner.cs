using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;

public class ModeRunner : MonoBehaviour
{
    public static ModeRunner Instance { get; private set; }

    [Header("Default Display Objects")]
    public VideoPlayer videoPlayer;     // assign a VideoPlayer + RawImage/Mesh in scene
    public RawImage videoDisplay;
    public Image stillImage;
    public TextMeshProUGUI textDisplay;
    public CanvasGroup canvasGroup;     // optional, for fade transitions

    private Coroutine currentModeRoutine;
    private Mode currentMode;
    private bool musicWasStopped;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// Start a mode. The mode itself decides whether to kill the previous one.
    /// </summary>
    public static void Play(Mode mode) => Instance?.StartMode(mode);

    public void StartMode(Mode mode)
    {
        if (mode == null || mode.assets.Count == 0) return;

        if (mode.transition == ModeTransition.Replace && currentModeRoutine != null)
        {
            StopCoroutine(currentModeRoutine);
            StartCoroutine(KillCurrentThenStart(mode));
        }
        else
        {
            // Additive: just start (previous keeps running)
            currentModeRoutine = StartCoroutine(RunMode(mode));
        }
    }

    private IEnumerator KillCurrentThenStart(Mode next)
    {
        // Simple fade-out of whatever is showing
        if (canvasGroup != null && next.killDuration > 0f)
        {
            float t = 0f;
            while (t < next.killDuration)
            {
                t += Time.deltaTime;
                canvasGroup.alpha = 1f - (t / next.killDuration);
                yield return null;
            }
        }
        HideAll();
        if (canvasGroup != null) canvasGroup.alpha = 1f;

        currentModeRoutine = StartCoroutine(RunMode(next));
    }

    private IEnumerator RunMode(Mode mode)
    {
        currentMode = mode;
        foreach (var asset in mode.assets)
        {
            yield return StartCoroutine(PlayAsset(asset));
        }
        HideAll();
        currentMode = null;
        currentModeRoutine = null;
    }

    private IEnumerator PlayAsset(MediaAsset a)
    {
        // Handle music according to the asset's choice
        HandleMusicStart(a.music);

        switch (a.type)
        {
            case MediaAsset.Type.Video:
                if (a.video == null) break;
                videoPlayer.clip = a.video;
                videoPlayer.Play();
                videoDisplay.gameObject.SetActive(true);

                // Force a hard 10-second timeout for now (user request)
                float len = 10f;
                if (a.duration > 0)
                    len = a.duration;
                else if (a.video.length > 0 && !float.IsInfinity((float)a.video.length))
                    len = (float)a.video.length;

                yield return new WaitForSeconds(len);

                videoPlayer.Stop();
                videoDisplay.gameObject.SetActive(false);
                break;

            case MediaAsset.Type.Image:
                stillImage.sprite = a.image;
                stillImage.gameObject.SetActive(true);
                yield return new WaitForSeconds(a.duration);
                stillImage.gameObject.SetActive(false);
                break;

            case MediaAsset.Type.Text:
                textDisplay.text = a.text;
                textDisplay.gameObject.SetActive(true);
                yield return new WaitForSeconds(a.duration);
                textDisplay.gameObject.SetActive(false);
                break;

            case MediaAsset.Type.SFX:
                SFXManager.Play(a.audio, a.interruptSFX);
                yield return new WaitForSeconds(a.audio != null ? a.audio.length : 0.1f);
                break;
        }

        HandleMusicEnd(a.music);
    }

    private void HandleMusicStart(MusicInteraction interaction)
    {
        if (MusicController.Instance == null) return;

        switch (interaction)
        {
            case MusicInteraction.Duck:
                MusicController.Instance.FadeVolumeTo(0.15f, 0.4f);
                break;
            case MusicInteraction.StopAndResume:
                musicWasStopped = true;
                MusicController.Stop(fade: true);
                break;
        }
    }

    private void HandleMusicEnd(MusicInteraction interaction)
    {
        if (MusicController.Instance == null) return;

        switch (interaction)
        {
            case MusicInteraction.Duck:
                MusicController.Instance.FadeVolumeTo(MusicController.MaxVolume, 0.4f);
                break;
            case MusicInteraction.StopAndResume:
                if (musicWasStopped)
                {
                    // Caller is responsible for restarting the correct track if needed,
                    // or you can store the last clip. For now we just restore volume
                    // and let the previous Play() call be re-issued by game logic.
                    MusicController.Instance.FadeVolumeTo(MusicController.MaxVolume, 0.4f);
                    musicWasStopped = false;
                }
                break;
        }
    }

    private void HideAll()
    {
        if (videoDisplay) videoDisplay.gameObject.SetActive(false);
        if (stillImage) stillImage.gameObject.SetActive(false);
        if (textDisplay) textDisplay.gameObject.SetActive(false);
        if (videoPlayer) videoPlayer.Stop();
    }
}
