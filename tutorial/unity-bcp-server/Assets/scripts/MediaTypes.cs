using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

public enum MusicInteraction
{
    None,           // leave music alone
    Duck,           // fade music down while this asset plays, restore after
    StopAndResume   // stop music completely, resume after this asset ends
}

public enum ModeTransition
{
    Replace,        // kill current mode (new mode decides speed)
    Additive        // leave current mode running (for overlays / parallel)
}

[Serializable]
public class MediaAsset
{
    public enum Type { Video, Image, Text, SFX }

    public Type type;
    public VideoClip video;
    public Sprite image;
    public string text;
    public AudioClip audio;
    public float duration = 3f;                 // used for Image / Text; ignored for Video if 0
    public MusicInteraction music = MusicInteraction.Duck;
    public bool interruptSFX = false;           // for SFX assets
}

[Serializable]
public class Mode
{
    public string name;
    public List<MediaAsset> assets = new();
    public ModeTransition transition = ModeTransition.Replace;
    public float killDuration = 0.3f;           // how fast to kill the previous mode (0 = instant)
}
