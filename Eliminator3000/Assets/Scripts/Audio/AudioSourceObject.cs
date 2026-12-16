using UnityEngine;

public class AudioSourceObject : MonoBehaviour
{
    private AudioSource audioSource;

    private GameObject targetObject;
    private float endTime;
    public bool Available { get; private set; } = true;


    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
    }

    public void PlayAndFollow(AudioClipProfile _audioClipProfile, GameObject _gameObject)
    {
        targetObject = _gameObject;
        if (targetObject != null)
        {
            audioSource.clip = _audioClipProfile.AudioClip;
            audioSource.volume = _audioClipProfile.Volume;
            audioSource.loop = _audioClipProfile.Loop;
            audioSource.mute = _audioClipProfile.Mute;
            audioSource.time = _audioClipProfile.ClipStartTime;
            endTime = _audioClipProfile.ClipEndTime;
            audioSource.Play();
            transform.position = targetObject.transform.position;
        }
    }

    private void Update()
    {
        if (audioSource.isPlaying)
        {
            Available = false;
            FollowTarget();
            if (audioSource.time >= endTime && endTime > 0f)
            {
                Reset();
            }
        }
        else 
        {
            Available = true;
            targetObject = null;
            transform.position = Vector3.zero;
        }
    }

    private void FollowTarget()
    {
        if (targetObject != null)
        {
            transform.position = targetObject.transform.position;
        }
    }

    public void Reset()
    {
        audioSource.Stop();
        audioSource.time = 0f;
        audioSource.clip = null;
        audioSource.volume = 1f;
        audioSource.loop = false;
        audioSource.mute = false;
        endTime = 0f;
        Available = true;
        targetObject = null;
        transform.position = Vector3.zero;
    }
}