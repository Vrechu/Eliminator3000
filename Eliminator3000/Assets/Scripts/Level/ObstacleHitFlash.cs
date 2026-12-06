using UnityEngine;

[RequireComponent(typeof(EnemyHitFeedback))]
public class ObstacleHitFlash : MonoBehaviour
{
    private EnemyHitFeedback feedback;

    private void Awake()
    {
        feedback = GetComponent<EnemyHitFeedback>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerProjectileHit>() != null) feedback.Hit();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.GetComponentInParent<PlayerProjectileHit>() != null) feedback.Hit();
    }
}