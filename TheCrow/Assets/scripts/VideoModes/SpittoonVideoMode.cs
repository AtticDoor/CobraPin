using System.Collections.Generic;
using UnityEngine;

public class SpittoonMode : BaseVideoMode
{
    [Header("Spittoon")]
    public Transform bucket;
    public GameObject fallingPrefab;
    public float moveSpeed = 8f;
    public float spawnInterval = 1.2f;

    private float spawnTimer;
    private float bucketX;
    private readonly List<GameObject> _falling = new();

    protected override void OnModeStarted()
    {
        bucketX = 0f;
        spawnTimer = 0.5f;
        if (bucket != null)
        {
            bucket.gameObject.SetActive(true);
            bucket.position = new Vector3(0f, -3f, 0f);
        }
    }

    protected override void OnModeEnded()
    {
        if (bucket != null) bucket.gameObject.SetActive(false);

        for (int i = _falling.Count - 1; i >= 0; i--)
        {
            if (_falling[i] != null)
                Destroy(_falling[i]);
        }
        _falling.Clear();
    }

    protected override void Update()
    {
        base.Update(); // keeps flipper state updated
        if (!isActive) return;

        // Move bucket with flippers
        float dir = 0f;
        if (leftFlipperDown) dir -= 1f;
        if (rightFlipperDown) dir += 1f;

        if (bucket != null)
        {
            bucketX += dir * moveSpeed * Time.deltaTime;
            bucketX = Mathf.Clamp(bucketX, -6f, 6f);
            bucket.position = new Vector3(bucketX, bucket.position.y, bucket.position.z);
        }

        // Spawn
        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            Spawn();
            spawnTimer = spawnInterval;
        }
    }

    void Spawn()
    {
        if (fallingPrefab == null) return;
        float x = Random.Range(-5.5f, 5.5f);
        var obj = Instantiate(fallingPrefab, new Vector3(x, 5f, 0f), Quaternion.identity);
        _falling.Add(obj);
    }
}
