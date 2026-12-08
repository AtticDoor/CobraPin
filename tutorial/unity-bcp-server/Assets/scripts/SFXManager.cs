using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages one-shot sound effects that temporarily duck (fade out) the background music.
/// SFX are queued and play in order. The music stays ducked for the entire queue
/// and is only restored when the last SFX finishes — solving the "who owns the resume" problem.
/// 
/// Usage from other scripts:
///   SFXManager.Play(mySfxClip);                 // enqueue (music ducks if not already)
///   SFXManager.Play(mySfxClip, interrupt: true); // clear queue + stop current, play this now
/// </summary>
public class SFXManager : MonoBehaviour
{
    public static SFXManager Instance { get; private set; }

    [Header("Settings")]
    [Tooltip("How long it takes to fade the music out when an SFX starts, and back in when the queue empties.")]
    public float musicDuckDuration = 0.4f;

    [Tooltip("Volume the music fades down to while SFX is playing (0 = full silence).")]
    [Range(0f, 1f)]
    public float duckedMusicVolume = 0f;

    private AudioSource sfxSource;
    private readonly Queue<AudioClip> queue = new Queue<AudioClip>();
    private Coroutine processCoroutine;
    private bool musicIsDucked;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        sfxSource = GetComponent<AudioSource>();
        if (sfxSource == null)
            sfxSource = gameObject.AddComponent<AudioSource>();

        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f; // 2D by default
    }

    /// <summary>
    /// Play an SFX. By default it is added to the queue and will play after any currently playing/queued clips.
    /// Music is faded out when the first SFX starts and faded back in only after the entire queue is empty.
    /// </summary>
    /// <param name="clip">The sound effect clip</param>
    /// <param name="interrupt">If true, clear the queue and immediately stop the current SFX so this one plays now.</param>
    public static void Play(AudioClip clip, bool interrupt = false)
    {
        if (Instance == null)
        {
            Debug.LogWarning("SFXManager.Play called but no SFXManager exists in the scene.");
            return;
        }
        Instance.Enqueue(clip, interrupt);
    }

    private void Enqueue(AudioClip clip, bool interrupt)
    {
        if (clip == null) return;

        if (interrupt)
        {
            queue.Clear();
            if (sfxSource.isPlaying)
                sfxSource.Stop();

            // Restart the processor so the new clip owns the ducking
            if (processCoroutine != null)
                StopCoroutine(processCoroutine);
            processCoroutine = null;
        }

        queue.Enqueue(clip);

        if (processCoroutine == null)
            processCoroutine = StartCoroutine(ProcessQueue());
    }

    private IEnumerator ProcessQueue()
    {
        // Duck music once at the start of a batch
        DuckMusic();

        while (queue.Count > 0)
        {
            AudioClip clip = queue.Dequeue();
            sfxSource.clip = clip;
            sfxSource.volume = 1f;
            sfxSource.Play();

            // Wait until this clip finishes (or is stopped by an interrupt)
            while (sfxSource.isPlaying && sfxSource.clip == clip)
                yield return null;

            // Small safety yield in case of zero-length clips
            if (clip.length <= 0f)
                yield return null;
        }

        // Queue is empty — restore music
        RestoreMusic();
        processCoroutine = null;
    }

    private void DuckMusic()
    {
        if (MusicController.Instance == null) return;
        musicIsDucked = true;
        MusicController.Instance.FadeVolumeTo(duckedMusicVolume, musicDuckDuration);
    }

    private void RestoreMusic()
    {
        if (MusicController.Instance == null || !musicIsDucked) return;
        musicIsDucked = false;
        MusicController.Instance.FadeVolumeTo(MusicController.MaxVolume, musicDuckDuration);
    }

    /// <summary>
    /// Immediately stop all SFX and restore music.
    /// </summary>
    public static void StopAll()
    {
        if (Instance == null) return;

        Instance.queue.Clear();
        if (Instance.sfxSource.isPlaying)
            Instance.sfxSource.Stop();

        if (Instance.processCoroutine != null)
        {
            Instance.StopCoroutine(Instance.processCoroutine);
            Instance.processCoroutine = null;
        }

        Instance.RestoreMusic();
    }
}
