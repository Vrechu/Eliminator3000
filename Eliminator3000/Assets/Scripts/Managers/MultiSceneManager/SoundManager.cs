using System.Collections.Generic;
using UnityEngine;

public class SoundManager : MonoBehaviour
{
    [SerializeField, Range(0,1)]private float globalVolume = 1f;
    private float previousGlobalVolume = 1f;
    [Header("Music"),SerializeField] private AudioClipProfile[] soundTracks;
    [SerializeField] private GameObject audioSourcePrefab;
    [SerializeField] private int numberOfAudioSources = 10;
    private List<AudioSourceObject> audioSourceObjects = new List<AudioSourceObject>();
    private List<AudioSourceObject> activeAndOverridableAudioSources = new List<AudioSourceObject>();
    private Dictionary<GameObject, AudioSourceObject> loopingAudioSourceObjects = new Dictionary<GameObject, AudioSourceObject>();
    [SerializeField] private AudioClipProfile[] audioClipProfiles;


    private void OnEnable()
    {
        EventBus<PlaySoundAtObjectEvent>.Subscribe(OnPlaySoundAtObjectEvent);
        EventBus<LevelEnteredEvent>.Subscribe(OnLevelEntered);
        EventBus<MainMenuEnterEvent>.Subscribe(MainMenuEntered);
        EventBus<StopLoopingSoundAtObjectEvent>.Subscribe(OnStopLoopingSoundEffectEvent);
    }

    private void OnDestroy()
    {
        EventBus<PlaySoundAtObjectEvent>.UnSubscribe(OnPlaySoundAtObjectEvent);
        EventBus<LevelEnteredEvent>.UnSubscribe(OnLevelEntered);
        EventBus<MainMenuEnterEvent>.UnSubscribe(MainMenuEntered);
        EventBus<StopLoopingSoundAtObjectEvent>.UnSubscribe(OnStopLoopingSoundEffectEvent);
    }

    private void Start()
    {
        InstantiateAudioObjects();
    }

    private void Update()
    {
        SetGlobalVolume();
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
        foreach (AudioSourceObject audioSourceObject in audioSourceObjects)
        {
            if (audioSourceObject.Available)
            {
                return audioSourceObject;
            }
        }

        List<AudioSourceObject> overwritableList = CheckOverwritableList();

        AudioSourceObject tempObject;
        foreach (AudioSourceObject audioSourceObject in overwritableList)
        {
            tempObject = audioSourceObject;
            activeAndOverridableAudioSources.Remove(tempObject);
            return audioSourceObject;            
        }

        return null;
    }

    private void OnPlaySoundAtObjectEvent(PlaySoundAtObjectEvent _playsoundAtObjectEvent)
    {
        AudioClipProfile audioclip = GetAudioClipProfileByName(_playsoundAtObjectEvent.AudioClipName);
        if (audioclip == null) {Debug.LogError($"AudioClipProfile with name '{_playsoundAtObjectEvent.AudioClipName}' not found."); return; }

        PlaySoundAtObject(audioclip, _playsoundAtObjectEvent.TargetObject);
    }

    private void PlaySoundAtObject(AudioClipProfile audioClipProfile, GameObject targetObject)
    {       
        AudioSourceObject availableSourceObject = NextAvailableSourceObject();
        if (availableSourceObject != null)
        {
            availableSourceObject.PlayAndFollow(audioClipProfile, targetObject);
            if (audioClipProfile.OverwriteOnAllSourcesTaken && !activeAndOverridableAudioSources.Contains(availableSourceObject))
            {
                activeAndOverridableAudioSources.Add(availableSourceObject);
            }
            if (audioClipProfile.Loop && !loopingAudioSourceObjects.ContainsKey(targetObject))
            {
                loopingAudioSourceObjects.Add(targetObject, availableSourceObject);
                Debug.Log("1");
            }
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
            if (audioClipProfile.ClipName == clipName)
            {
                return audioClipProfile;
            }
        }
        Debug.LogWarning($"AudioClipProfile with name '{clipName}' not found.");
        return null;
    }

    private List<AudioSourceObject> CheckOverwritableList()
    {
        List<AudioSourceObject> tempList = new List<AudioSourceObject>();
        foreach (AudioSourceObject audioSourceObject in activeAndOverridableAudioSources)
        {
            if (audioSourceObject.Available)
            {
                tempList.Add(audioSourceObject);
            }
        }
        foreach (AudioSourceObject audioSourceObject in tempList)
        {
            activeAndOverridableAudioSources.Remove(audioSourceObject);
        }
        return activeAndOverridableAudioSources;
    }

    private void OnStopLoopingSoundEffectEvent(StopLoopingSoundAtObjectEvent _stopLoopingSoundAtObjectEvent)
    {
        StopLoopingSoundAtObject(_stopLoopingSoundAtObjectEvent.TargetObject);
    }

    private void StopLoopingSoundAtObject(GameObject _targetObject)
    {
        if (loopingAudioSourceObjects.ContainsKey(_targetObject))
        {
            Debug.Log("2");
            loopingAudioSourceObjects[_targetObject].Reset();
            loopingAudioSourceObjects.Remove(_targetObject);
            CheckOverwritableList();
        }
        else
        {
            //Debug.LogWarning($"No looping sound found for the target object: {targetObject.name}");
        }
    }


    private void OnLevelEntered(LevelEnteredEvent _levelEnteredEvent)
    {
        if (_levelEnteredEvent.LevelIndex < 1 || _levelEnteredEvent.LevelIndex > soundTracks.Length)
        {
            Debug.LogWarning($"Level index {_levelEnteredEvent.LevelIndex} is out of bounds for soundTracks array.");
            return;
        }
        if (PlayMusic.Instance == null)
        {
            Debug.LogWarning("PlayMusic instance is null. Cannot play music.");
            return;
        }
        if (soundTracks[_levelEnteredEvent.LevelIndex] == null)
        {
            Debug.LogWarning($"Sound track for level index {_levelEnteredEvent.LevelIndex} is null.");
            return;
        }
        PlayMusic.Instance.Play(soundTracks[_levelEnteredEvent.LevelIndex]);
    }

    private void MainMenuEntered(MainMenuEnterEvent _mainMenuEnterEvent)
    {
        if (PlayMusic.Instance == null)
        {
            Debug.LogWarning("PlayMusic instance is null. Cannot play music.");
            return;
        }
        if (soundTracks[0] == null)
        {
            Debug.LogWarning($"Sound track for level index {0} is null.");
            return;
        }
        PlayMusic.Instance.Play(soundTracks[0]);
    }

    private void SetGlobalVolume()
    {
        if (globalVolume != previousGlobalVolume)
        {
            AudioListener.volume = globalVolume;
            previousGlobalVolume = globalVolume;
        }
    }
}
