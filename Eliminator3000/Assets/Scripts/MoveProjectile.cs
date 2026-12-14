using UnityEngine;

public class MoveProjectile : MonoBehaviour
{
    [SerializeField]
    private float speed = 30f, lifeSeconds = 3;
    private Timer deleteTimer = new Timer(0);



    private void OnEnable()
    {
        deleteTimer.Reset(lifeSeconds);
    }

    private void Update()
    {
        if (GameStateManager.Instance.CurrentState 
            != GameStateManager.GameState.Ingame)  return;
        transform.Translate(Vector3.forward * speed * Time.deltaTime);
        CountdownTillDelete();
    }

    private void CountdownTillDelete()
    {
        
        if (deleteTimer.IsFinished()) ObjectPoolManager.Instance.ReturnToPool(gameObject); // Return the projectile to the object pool instead of destroying it
    }
}
