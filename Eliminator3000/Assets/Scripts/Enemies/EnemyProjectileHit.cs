using UnityEngine;

public class EnemyProjectileHit : MonoBehaviour
{
    [SerializeField] private LayerMask targetLayers;
    [SerializeField] private int damage = 1;
    [SerializeField] private int scoreLoss = 20;
    [SerializeField] private GameObject vfxHitEnemyPrefab;
    [SerializeField] private string hitSoundName = "Test";
    private bool hasHit = false;

    private void OnTriggerEnter(Collider _other)
    {
        if (hasHit) return;
        if (targetLayers == (targetLayers | (1 << _other.gameObject.layer)))
        {
            hasHit = true;
            if (_other.CompareTag("Player1"))
            {
                EventBus<PlayerHitEvent>.Publish(new PlayerHitEvent(0, damage, scoreLoss));
            }
            if (_other.CompareTag("Player2"))
            {
                EventBus<PlayerHitEvent>.Publish(new PlayerHitEvent(1, damage, scoreLoss));
            }
            EventBus<PlaySoundAtObjectEvent>.Publish(new PlaySoundAtObjectEvent(hitSoundName, gameObject));

            if (vfxHitEnemyPrefab != null)
            {
                Instantiate(vfxHitEnemyPrefab, transform.position, transform.rotation);
            }

            Destroy(gameObject);
        }
    }
}