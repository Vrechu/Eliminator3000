using UnityEngine;

public class MultiplierPickupTrigger : MonoBehaviour
{
    [SerializeField] private LayerMask targetLayers;
    [SerializeField] private int multiplierValue = 2;
    [SerializeField] private float duration = 10f;
    private bool isPickedUp = false;

    [SerializeField] private string soundEffectName = "Test";

    private void OnTriggerEnter(Collider _other)
    {
        if (isPickedUp) return;
        if (((1 << _other.gameObject.layer) & targetLayers) != 0)
        {
            isPickedUp = true;
            if (_other.CompareTag("Player1"))
                EventBus<PlayerScoreMultiplierPickupEvent>.Publish(new PlayerScoreMultiplierPickupEvent(0, multiplierValue, duration));
            if (_other.CompareTag("Player2"))
                EventBus<PlayerScoreMultiplierPickupEvent>.Publish(new PlayerScoreMultiplierPickupEvent(1, multiplierValue, duration));

            EventBus<PlaySoundAtObjectEvent>.Publish(new PlaySoundAtObjectEvent(soundEffectName, _other.gameObject));

            Destroy(gameObject);
        }
    }
}
