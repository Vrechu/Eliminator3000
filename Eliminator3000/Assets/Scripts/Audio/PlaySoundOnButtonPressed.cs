using UnityEngine;

public class PlaySoundOnButtonPressed : MonoBehaviour
{
    public void PlaySound(string _soundName)
    {
        EventBus<PlaySoundAtObjectEvent>.Publish(new PlaySoundAtObjectEvent(_soundName, gameObject));
    }
}
