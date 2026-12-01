using UnityEngine;

public class AudioSourceObject : MonoBehaviour
{
    private AudioSource audioSource;

    private GameObject targetObject;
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
}
