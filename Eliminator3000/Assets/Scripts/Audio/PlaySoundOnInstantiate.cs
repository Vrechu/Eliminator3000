using UnityEngine;

public class PlaySoundOnInstantiate : MonoBehaviour
{
    [SerializeField] private string audioClipName = "Test";

    private void Start()
    {
        if (string.IsNullOrEmpty(audioClipName))
        {
            Debug.LogWarning("Audio clip name is not set for PlaySoundOnInstantiate component on " + gameObject.name);
            return;
        }
        EventBus<PlaySoundAtObjectEvent>.Publish(new PlaySoundAtObjectEvent(audioClipName, gameObject));
    }

    private void OnDestroy()
    {
        EventBus<StopLoopingSoundAtObjectEvent>.Publish(new StopLoopingSoundAtObjectEvent(gameObject));
    }
}
