using System.Collections.Generic;
using UnityEngine;

public class SoundManager : MonoBehaviour
{
    [SerializeField] private GameObject audioSourcePrefab;
    [SerializeField] private int numberOfAudioSources = 10;
    private List<AudioSourceObject> audioSourceObjects = new List<AudioSourceObject>();
    [SerializeField] private AudioClipProfile[] audioClipProfiles;

    private void OnEnable()
    {
        EventBus<PlaySoundAtObjectEvent>.Subscribe(OnPlaySoundAtObjectEvent);
    }

    private void OnDestroy()
    {
        EventBus<PlaySoundAtObjectEvent>.UnSubscribe(OnPlaySoundAtObjectEvent);
    }

    private void Start()
    {
        InstantiateAudioObjects();
    }

    private void InstantiateAudioObjects()
    {
        for (int i = 0; i < numberOfAudioSources; i++)
        {
            GameObject audioSourceObject = Instantiate(audioSourcePrefab, transform);
            audioSourceObjects.Add(audioSourceObject.GetComponent<AudioSourceObject>());
        }
    }


    private AudioSourceObject NextAvailableSourceObject()
    {
        foreach (var audioSourceObject in audioSourceObjects)
        {
            if (audioSourceObject.Available)
            {
                return audioSourceObject;
            }
        }
        return null;
    }

    private void OnPlaySoundAtObjectEvent(PlaySoundAtObjectEvent _playsoundAtObjectEvent)
    {
        PlaySoundAtObject(GetAudioClipProfileByName(_playsoundAtObjectEvent.AudioClipName), _playsoundAtObjectEvent.TargetObject);
    }

    private void PlaySoundAtObject(AudioClipProfile audioClipProfile, GameObject targetObject)
    {
        AudioSourceObject availableSourceObject = NextAvailableSourceObject();
        if (availableSourceObject != null)
        {
            availableSourceObject.PlayAndFollow(audioClipProfile, targetObject);
        }
        else
        {
            Debug.LogWarning("No available audio source objects to play the sound.");
        }
    }

    private AudioClipProfile GetAudioClipProfileByName(string clipName)
    {
        foreach (var audioClipProfile in audioClipProfiles)
        {
            if (audioClipProfile.CLipName == clipName)
            {
                return audioClipProfile;
            }
        }
        Debug.LogWarning($"AudioClipProfile with name '{clipName}' not found.");
        return null;
    }
}
