using UnityEngine;

public class StartBcp : MonoBehaviour
{
    void Start()
    {
        var server = GetComponent<BcpServer>();
        if (server == null)
        {
            Debug.LogError("No BcpServer component on this object");
            return;
        }

        Debug.Log("Calling BcpServer.Init(5050)");
        server.Init(5050);
        Debug.Log("Init returned");
    }
}