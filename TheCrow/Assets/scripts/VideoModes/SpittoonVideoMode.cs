using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spittoon video mode.
/// Bucket and falling-object template are children of this GameObject.
/// Enabling/disabling this object shows/hides the whole mode.
/// Unity owns the end of this mode and posts the stop event back to MPF.
/// </summary>
public class SpittoonMode : BaseVideoMode
{
    [Header("Spittoon (children of this object)")]
    public Transform bucket;
    public GameObject fallingPrefab;          // child template (disabled) or prefab
    public float moveSpeed = 8f;
    public float spawnInterval = 1.2f;

    [Header("End conditions (Unity-owned)")]
    public float modeDuration = 10f;          // hard timeout for now
    // public int requiredCatches = 5;        // future: end early if not enough catches

    private float spawnTimer;
    private float bucketX;
    private float modeTimer;
    private bool ending;
    private readonly List<GameObject> _falling = new();

    protected override void OnModeStarted()
    {
        bucketX = 0f;
        spawnTimer = 0.5f;
        modeTimer = modeDuration;
        ending = false;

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
        ending = false;
    }

    protected override void Update()
    {
        base.Update();
        if (!isActive || ending) return;

        // Unity-owned timeout
        modeTimer -= Time.deltaTime;
        if (modeTimer <= 0f)
        {
            EndModeFromUnity();
            return;
        }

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

    /// <summary>
    /// Unity decides the mode is over and tells MPF to stop it.
    /// MPF will then post mode_stop, which flows back through BcpBridge
    /// and calls EndMode() on us.
    /// </summary>
    public void EndModeFromUnity()
    {
        if (ending) return;
        ending = true;

        var bridge = FindObjectOfType<BcpBridge>();
        if (bridge != null)
        {
            bridge.Send("trigger?name=spittoon_mode_ended");
            Debug.Log("[Spittoon] Unity posted spittoon_mode_ended");
        }
        else
        {
            Debug.LogWarning("[Spittoon] No BcpBridge found; ending locally only");
            EndMode();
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
