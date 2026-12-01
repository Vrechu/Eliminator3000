using UnityEngine;

public class PlayMusic : MonoBehaviour
{
    public static PlayMusic Instance { get; private set; }

    private AudioSource AudioSource;

    private void Awake()
    {
        Instance = this;
        AudioSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        EventBus<MusicReadyEvent>.Publish(new MusicReadyEvent());
    }

    public void Play(AudioClipProfile _audioClipProfile)
    {
        if (_audioClipProfile == null)
        {
            Debug.LogWarning("Audio clip profile is null. Cannot play music.");
            return;
        }
        AudioSource.clip = _audioClipProfile.AudioClip;
        AudioSource.volume = _audioClipProfile.Volume;
        AudioSource.Play();
    }

    public void Stop()
    {
        AudioSource.Stop();
    }
}
