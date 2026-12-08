using UnityEngine;

public class BlackHolePickupTrigger : MonoBehaviour
{
    [SerializeField] private LayerMask targetLayers;
    private bool isPickedUp = false;
    [SerializeField] private string soundEffectName = "Test";

    private void OnTriggerEnter(Collider _other)
    {
        if (isPickedUp) return;
        if (((1 << _other.gameObject.layer) & targetLayers) != 0)
        {
            isPickedUp = true;
            if (_other.CompareTag("Player1"))
                EventBus<PlayerBlackHolePickupEvent>.Publish(new PlayerBlackHolePickupEvent(0));
            if (_other.CompareTag("Player2"))
                EventBus<PlayerBlackHolePickupEvent>.Publish(new PlayerBlackHolePickupEvent(1));

            EventBus<PlaySoundAtObjectEvent>.Publish(new PlaySoundAtObjectEvent(soundEffectName, _other.gameObject));

            Destroy(gameObject);
        }
    }
}
