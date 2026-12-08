using UnityEngine;

public class ModeUIController : MonoBehaviour
{
    [Header("UI Objects to toggle")]
    public GameObject attractText;
    public GameObject baseText;
    public GameObject attractBackground;
    public GameObject baseBackground;
    public GameObject videoPlayerObject;
    public GameObject scoreText;

    private void Start()
    {
        SetAllInactive();
    }

    private void OnEnable()
    {
        BcpMessageController.OnModeStart += ModeStarted;
    }

    private void OnDisable()
    {
        BcpMessageController.OnModeStart -= ModeStarted;
    }

    private void ModeStarted(object sender, ModeStartMessageEventArgs e)
    {
        string modeName = e.Name;
        Debug.Log("Mode started: " + modeName);

//        SetAllInactive();

        Debug.Log($"started mode {modeName}");
        switch (modeName)
        {
            case "attract":
                if (attractText) attractText.SetActive(true);
                if (attractBackground) attractBackground.SetActive(true);
                if (baseBackground) baseBackground.SetActive(false);
                if (videoPlayerObject) videoPlayerObject.SetActive(true);
                if (scoreText) scoreText.SetActive(false);
                break;

            case "base":
                if (attractText) attractText.SetActive(false);
                if (baseText) baseText.SetActive(true);
                if (attractBackground) attractBackground.SetActive(false);
                if (baseBackground) baseBackground.SetActive(true);
                if (videoPlayerObject) videoPlayerObject.SetActive(true);
                if (scoreText) scoreText.SetActive(true);
                break;
        }
    }

    private void SetAllInactive()
    {
        if (attractText) attractText.SetActive(false);
        if (baseText) baseText.SetActive(false);
        if (attractBackground) attractBackground.SetActive(false);
        if (baseBackground) baseBackground.SetActive(false);
        if (videoPlayerObject) videoPlayerObject.SetActive(false);
        if (scoreText) scoreText.SetActive(false);
    }
}