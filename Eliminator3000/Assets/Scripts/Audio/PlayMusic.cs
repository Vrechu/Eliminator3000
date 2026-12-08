using UnityEngine;

public class PlayMusic : MonoBehaviour
{
    public static PlayMusic Instance { get; private set; }

    private AudioSource AudioSource;
    private float endTime;
    private float startTime;

    private void Awake()
    {
        Instance = this;
        AudioSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        EventBus<MusicReadyEvent>.Publish(new MusicReadyEvent());
    }

    private void Update()
    {
        if (AudioSource.isPlaying)
        {
            if (AudioSource.time >= endTime && endTime > 0f)
            {
                AudioSource.time = startTime;
            }
        }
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
        AudioSource.loop = _audioClipProfile.Loop;
        AudioSource.time = _audioClipProfile.ClipStartTime;
        startTime = _audioClipProfile.ClipStartTime;
        endTime = _audioClipProfile.ClipEndTime;
        AudioSource.mute = _audioClipProfile.Mute;

        AudioSource.Play();
    }

    public void Stop()
    {
        AudioSource.Stop();
    }
}
