using TMPro;
using UnityEngine;

/// <summary>
/// One player slot. Shows name, score, and ball.
/// Current player is scaled up and bolded.
/// </summary>
public class PlayerDisplay : MonoBehaviour
{
    [Header("UI")]
    public TMP_Text nameText;
    public TMP_Text scoreText;
    public TMP_Text ballText;

    [Header("Highlight")]
    public float currentScale = 1.3f;
    public float normalScale  = 1f;

    public int PlayerIndex { get; private set; }

    public void Init(int index, string displayName)
    {
        PlayerIndex = index;
        SetName(displayName);
        SetScore(0);
        SetBall(1);
        SetCurrent(false);
    }

    public void SetName(string name)
    {
        if (nameText) nameText.text = name;
    }

    public void SetCurrent(bool isCurrent)
    {
        transform.localScale = Vector3.one * (isCurrent ? currentScale : normalScale);
        if (nameText)
            nameText.fontStyle = isCurrent ? FontStyles.Bold : FontStyles.Normal;
    }

    public void SetScore(long score)
    {
        if (scoreText) scoreText.text = score.ToString("N0");
    }

    public void SetBall(int ball)
    {
        if (ballText) ballText.text = $"Ball {ball}";
    }

    public void SetVisible(bool visible)
    {
        gameObject.SetActive(visible);
    }
}
