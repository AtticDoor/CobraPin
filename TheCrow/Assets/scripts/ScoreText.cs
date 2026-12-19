using UnityEngine;
using TMPro;

public class ScoreText : MonoBehaviour
{
    public TMP_Text scoreText;
    public BcpMessageManager bcp;

    void Update()
    {
        // BcpMessageManager stores player variables.
        // Adjust the property name if yours differs.
        if (bcp != null && scoreText != null)
        {
            // Example: if it exposes a dictionary or last value
            // scoreText.text = bcp.GetPlayerVariable("score");
        }
    }
}