using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

public class SimpleBcpListener : MonoBehaviour
{
    public int port = 5050;
    private TcpListener _listener;
    private Thread _thread;
    private volatile bool _running;

    void Start()
    {
        try
        {
            _listener = new TcpListener(IPAddress.Any, port);
            _listener.Start();
            _running = true;
            _thread = new Thread(AcceptLoop) { IsBackground = true };
            _thread.Start();
            Debug.Log($"BCP listener started on port {port}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to start listener: {e.Message}");
        }
    }

    void AcceptLoop()
    {
        while (_running)
        {
            try
            {
                if (_listener.Pending())
                {
                    var client = _listener.AcceptTcpClient();
                    Debug.Log("Client connected");
                    // Keep the connection open; real message handling can be added later
                }
                Thread.Sleep(50);
            }
            catch { }
        }
    }

    void OnDestroy()
    {
        _running = false;
        _listener?.Stop();
        _thread?.Join(500);
        Debug.Log("BCP listener stopped");
    }
}