using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;   // if using TextMeshPro

public class BaseModeSlideshow : MonoBehaviour
{
    [Header("UI")]
    public TextMeshProUGUI slideText;          // or public Text slideText;
    public Image background;                   // optional colored background

    [Header("Timing")]
    public float slideDuration = 4f;

    private readonly List<string> _slides = new()
    {
        "BASE MODE",
        "SHOOT THE RAMPS",
        "DROP TARGETS",
        "COLLECT BONUS",
        "EXTRA BALL AT 10K"
    };

    private int _index;
    private Coroutine _loop;

    private void OnEnable()
    {
        // Start slideshow when this scene/object becomes active
        _loop = StartCoroutine(RunSlideshow());
    }

    private void OnDisable()
    {
        if (_loop != null) StopCoroutine(_loop);
    }

    private IEnumerator RunSlideshow()
    {
        while (true)
        {
            ShowSlide(_index);
            yield return new WaitForSeconds(slideDuration);
            _index = (_index + 1) % _slides.Count;
        }
    }

    private void ShowSlide(int i)
    {
        if (slideText != null)
            slideText.text = _slides[i];

        // Optional simple color cycle
        if (background != null)
        {
            Color[] colors = { Color.black, new Color(0.1f, 0.1f, 0.3f), new Color(0.2f, 0.1f, 0.1f) };
            background.color = colors[i % colors.Length];
        }
    }
}