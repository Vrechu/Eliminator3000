using UnityEngine;

public class ShieldPickupTrigger : MonoBehaviour
{
    [SerializeField] private int shieldLayers = 1;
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
                EventBus<PlayerShieldPickupEvent>.Publish(new PlayerShieldPickupEvent(0, shieldLayers));
            if (_other.CompareTag("Player2"))
                EventBus<PlayerShieldPickupEvent>.Publish(new PlayerShieldPickupEvent(1, shieldLayers));
            
            EventBus<PlaySoundAtObjectEvent>.Publish(new PlaySoundAtObjectEvent(soundEffectName, _other.gameObject));

            Destroy(gameObject);
        }
    }
}
