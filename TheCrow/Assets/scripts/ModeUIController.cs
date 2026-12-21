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
    public GameObject SpittoonMode;

    private void Start()
    {
        // leave everything in whatever state the scene has it
    }

    private void OnEnable()
    {
        BcpBridge.OnModeStart += ModeStarted;
    }

    private void OnDisable()
    {
        BcpBridge.OnModeStart -= ModeStarted;
    }

    private void ModeStarted(string modeName)
    {
        UnityEngine.Debug.Log("ModeUI received: " + modeName);

        switch (modeName)
        {
            case "attract":
                if (attractText) attractText.SetActive(true);
                if (baseText) baseText.SetActive(false);
                if (attractBackground) attractBackground.SetActive(true);
                if (baseBackground) baseBackground.SetActive(false);
                if (videoPlayerObject) videoPlayerObject.SetActive(true);
                if (scoreText) scoreText.SetActive(false);
                if (SpittoonMode) SpittoonMode.SetActive(false);
                break;

            case "base":
                if (attractText) attractText.SetActive(false);
                if (baseText) baseText.SetActive(true);
                if (attractBackground) attractBackground.SetActive(false);
                if (baseBackground) baseBackground.SetActive(true);
                if (videoPlayerObject) videoPlayerObject.SetActive(true);
                if (scoreText) scoreText.SetActive(true);
                if (SpittoonMode) SpittoonMode.SetActive(false);
                break;
                    
           case "spittoon":
                if (attractText) attractText.SetActive(false);
                if (baseText) baseText.SetActive(false);
                if (attractBackground) attractBackground.SetActive(false);
                if (baseBackground) baseBackground.SetActive(false);
                if (videoPlayerObject) videoPlayerObject.SetActive(false);
                if (scoreText) scoreText.SetActive(false);
                if (SpittoonMode) SpittoonMode.SetActive(true);
                break;
        }
    }
}
