using System.Collections;
using UnityEngine;

/// <summary>
/// Simple music controller for Unity. Plays looping background music tracks.
/// Other scripts can call MusicController.Play(clip) or MusicController.Play(clip, fade: false).
/// Max volume is controlled via the static MaxVolume property.
/// </summary>
public class MusicController : MonoBehaviour
{
    public static MusicController Instance { get; private set; }

    [Header("Settings")]
    [Tooltip("Duration in seconds for fade out/in transitions.")]
    public float fadeDuration = 1.5f;

    [Tooltip("Whether to also fade in the new track after fading out the old one.")]
    public bool fadeInNewTrack = true;

    /// <summary>
    /// Global maximum volume for music (0-1). Change this at runtime from any script:
    /// MusicController.MaxVolume = 0.7f;
    /// </summary>
    public static float MaxVolume
    {
        get => _maxVolume;
        set
        {
            _maxVolume = Mathf.Clamp01(value);
            if (Instance != null && Instance.audioSource != null && Instance.audioSource.isPlaying)
            {
                // Immediately apply if not currently fading
                if (Instance.fadeCoroutine == null)
                    Instance.audioSource.volume = _maxVolume;
            }
        }
    }
    private static float _maxVolume = 1f;

    private AudioSource audioSource;
    private Coroutine fadeCoroutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.loop = true;
        audioSource.playOnAwake = false;
        audioSource.volume = MaxVolume;
    }

    /// <summary>
    /// Easy static entry point. Call from any script:
    /// MusicController.Play(myAudioClip);
    /// MusicController.Play(myAudioClip, fade: false); // immediate
    /// </summary>
    /// <param name="clip">The music track to play (will loop)</param>
    /// <param name="fade">If true (default), fade out current track then start the new one.
    /// If false, stop current and play immediately.</param>
    public static void Play(AudioClip clip, bool fade = true)
    {
        if (Instance == null)
        {
            Debug.LogWarning("MusicController.Play called but no MusicController instance exists in the scene.");
            return;
        }

        Instance.PlayMusic(clip, fade);
    }

    /// <summary>
    /// Instance method to play music. Prefer the static Play() method for convenience.
    /// </summary>
    public void PlayMusic(AudioClip clip, bool fade = true)
    {
        if (clip == null)
        {
            Debug.LogWarning("MusicController: Cannot play null AudioClip.");
            return;
        }

        // Already playing this exact clip — do nothing
        if (audioSource.isPlaying && audioSource.clip == clip)
            return;

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        if (fade && audioSource.isPlaying && audioSource.volume > 0.01f)
        {
            fadeCoroutine = StartCoroutine(FadeOutThenPlay(clip));
        }
        else
        {
            PlayImmediate(clip);
        }
    }

    private void PlayImmediate(AudioClip clip)
    {
        audioSource.Stop();
        audioSource.clip = clip;
        audioSource.volume = MaxVolume;
        audioSource.Play();
    }

    private IEnumerator FadeOutThenPlay(AudioClip newClip)
    {
        float startVolume = audioSource.volume;
        float elapsed = 0f;

        // Fade out current track
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fadeDuration;
            audioSource.volume = Mathf.Lerp(startVolume, 0f, t);
            yield return null;
        }

        audioSource.volume = 0f;

        // Switch to new track
        audioSource.Stop();
        audioSource.clip = newClip;
        audioSource.Play();

        if (fadeInNewTrack)
        {
            // Fade in the new track
            elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / fadeDuration;
                audioSource.volume = Mathf.Lerp(0f, MaxVolume, t);
                yield return null;
            }
        }

        audioSource.volume = MaxVolume;
        fadeCoroutine = null;
    }

    /// <summary>
    /// Smoothly fade the music volume to a target value.
    /// Used by SFXManager to duck/restore music. Safe to call even if a fade is already running.
    /// </summary>
    public void FadeVolumeTo(float targetVolume, float duration)
    {
        if (audioSource == null) return;

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        targetVolume = Mathf.Clamp01(targetVolume);
        fadeCoroutine = StartCoroutine(FadeVolumeCoroutine(targetVolume, duration));
    }

    private IEnumerator FadeVolumeCoroutine(float target, float duration)
    {
        if (duration <= 0f)
        {
            audioSource.volume = target;
            fadeCoroutine = null;
            yield break;
        }

        float start = audioSource.volume;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            audioSource.volume = Mathf.Lerp(start, target, t);
            yield return null;
        }

        audioSource.volume = target;
        fadeCoroutine = null;
    }

    /// <summary>
    /// Stop the current music. Optionally fade out.
    /// </summary>
    public static void Stop(bool fade = true)
    {
        if (Instance == null) return;

        if (Instance.fadeCoroutine != null)
            Instance.StopCoroutine(Instance.fadeCoroutine);

        if (fade && Instance.audioSource.isPlaying)
            Instance.fadeCoroutine = Instance.StartCoroutine(Instance.FadeOutAndStop());
        else
            Instance.audioSource.Stop();
    }

    private IEnumerator FadeOutAndStop()
    {
        float startVolume = audioSource.volume;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            audioSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / fadeDuration);
            yield return null;
        }

        audioSource.volume = 0f;
        audioSource.Stop();
        fadeCoroutine = null;
    }

    /// <summary>
    /// Convenience: set max volume (same as assigning MusicController.MaxVolume).
    /// </summary>
    public static void SetMaxVolume(float volume)
    {
        MaxVolume = volume;
    }
}
