using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// Attach to a mode's overlay GameObject.
/// Holds the mode name, optional video clip, and any child UI (background Image, text, etc.).
/// </summary>
public class ModeOverlay : MonoBehaviour
{
    [Tooltip("Must match the MPF mode name, e.g. attract, base, spittoon")]
    public string modeName;

    [Header("Video")]
    public VideoClip videoClip;
    public bool loopVideo = true;

    /// <summary>
    /// Called by DisplayController when this mode starts.
    /// </summary>
    public void Activate(VideoPlayer player, UnityEngine.UI.RawImage display)
    {
        gameObject.SetActive(true);

        if (videoClip != null && player != null)
        {
            player.clip = videoClip;
            player.isLooping = loopVideo;
            player.Play();
            if (display) display.gameObject.SetActive(true);
        }
    }

    public void Deactivate(VideoPlayer player, UnityEngine.UI.RawImage display)
    {
        gameObject.SetActive(false);
        // Don't stop video here — the next mode may want to keep playing or start its own.
    }
}
