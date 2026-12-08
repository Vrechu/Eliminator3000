using UnityEngine;
using UnityEngine.InputSystem.iOS;

public class HealthPickupTrigger : MonoBehaviour
{
    [SerializeField] int healthAmount = 50;
    [SerializeField] LayerMask targetLayers;
    private bool isPickedUp = false;
    [SerializeField] private string pickupSoundName = "Test";

    private void OnTriggerEnter(Collider _other)
    {
        if (isPickedUp) return;
        if (targetLayers == (targetLayers | (1 << _other.gameObject.layer)))
        {
            isPickedUp = true;
            if (_other.CompareTag("Player1"))
            {
                EventBus<HealthPickupEvent>.Publish(new HealthPickupEvent(0, healthAmount));
            }
            else if (_other.CompareTag("Player2"))
            {
                EventBus<HealthPickupEvent>.Publish(new HealthPickupEvent(1, healthAmount));
            }

            EventBus<PlaySoundAtObjectEvent>.Publish(new PlaySoundAtObjectEvent(pickupSoundName, _other.gameObject));

            Destroy(gameObject);
        }
    }
}
