using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spittoon video mode.
/// Bucket and falling-object template are children of this GameObject.
/// Enabling/disabling this object shows/hides the whole mode.
/// Timer and end signaling live in BaseVideoMode (override modeDuration as needed).
/// </summary>
public class SpittoonMode : BaseVideoMode
{
    [Header("Spittoon (children of this object)")]
    public Transform bucket;
    public GameObject fallingPrefab;          // child template (disabled) or prefab
    public float moveSpeed = 8f;
    public float spawnInterval = 1.2f;

    // public int requiredCatches = 5;        // future: call EndModeFromUnity() when not enough catches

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
            bucket.localPosition = new Vector3(0f, -3f, 0f);
        }

        // Hide the template if it lives in the hierarchy
        if (fallingPrefab != null && fallingPrefab.transform.IsChildOf(transform))
            fallingPrefab.SetActive(false);
    }

    protected override void OnModeEnded()
    {
        for (int i = _falling.Count - 1; i >= 0; i--)
        {
            if (_falling[i] != null)
                Destroy(_falling[i]);
        }
        _falling.Clear();
    }

    protected override void Update()
    {
        base.Update();   // handles timer + flipper state + EndModeFromUnity
        if (!isActive || ending) return;

        // Future: if (catches < requiredCatches && someCondition) EndModeFromUnity();

        float dir = 0f;
        if (leftFlipperDown) dir -= 1f;
        if (rightFlipperDown) dir += 1f;

        if (bucket != null)
        {
            bucketX += dir * moveSpeed * Time.deltaTime;
            bucketX = Mathf.Clamp(bucketX, -6f, 6f);
            bucket.localPosition = new Vector3(bucketX, bucket.localPosition.y, bucket.localPosition.z);
        }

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
        var obj = Instantiate(fallingPrefab, new Vector3(x, 5f, 0f), Quaternion.identity, transform);
        obj.SetActive(true);
        _falling.Add(obj);
    }
}
