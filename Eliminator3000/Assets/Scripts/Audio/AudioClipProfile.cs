using UnityEngine;

[CreateAssetMenu(fileName = "AudioClipProfile", menuName = "ScriptableObjects/AudioClipProfile")]
public class AudioClipProfile : ScriptableObject
{
    public AudioClip AudioClip;
    public string ClipName = "Test";
    [Range(0, 1)] public float Volume = 1.0f;
    public bool Mute = false;
    public bool Loop = false;
    public float ClipStartTime = 0f;
    public float ClipEndTime = 0f;

    public bool OverwriteOnAllSourcesTaken = false;
}
