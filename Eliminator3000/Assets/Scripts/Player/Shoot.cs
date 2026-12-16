using UnityEngine;
using UnityEngine.InputSystem;

public class Shoot : MonoBehaviour
{
    private GameStateManager gameStateManager;
    private SetGunType setGunType;

    [SerializeField] private InputActionReference shootInputActionReference;
    private bool shooting = false;
    public bool LockedShooting { get; private set; } = false;

    private void Start()
    {
        gameStateManager = GameStateManager.Instance;
        setGunType = GetComponent<SetGunType>();
    }

    private void Update()
    {
        LockedShooting = false;
        if (gameStateManager.CurrentState
            != GameStateManager.GameState.Ingame) return;
        if (!shooting) return;
        if (setGunType.GetCurrentGunProfile().LockMovementWhileShooting) LockedShooting = true;
        if (!setGunType.canShoot) return;
        ShootProjectile();
    }

    /// <summary>
    /// Gets the shoot input from the player and shoots a projectile if the conditions are met.
    /// </summary>
    /// <param name="_context">The input action callback context.</param>
    public void GetShootInput(InputAction.CallbackContext _context)
    {
        if (gameStateManager == null) return;
        if (gameStateManager.CurrentState
            != GameStateManager.GameState.Ingame) return;
        if (_context.started) shooting = true;
        if (_context.canceled) shooting = false;
    }

    /// <summary>
    /// Instantiates the projectile prefab at the player's position and resets the shoot timer.
    /// </summary>
    private void ShootProjectile()
    {
        if (!setGunType.GetCurrentGunProfile().InfiniteAmmo && !setGunType.HasAmmo()) return;
        if (!setGunType.GetCurrentGunProfile().Cluster) ShootSingle();
        else ShootCluster();
        setGunType.ResetShootTimer();
        EventBus<PlaySoundAtObjectEvent>.Publish(new PlaySoundAtObjectEvent(setGunType.GetCurrentGunProfile().ShootingSoundName, gameObject));
    }

    private void ShootSingle()
    {
        GameObject projectile = ObjectPoolManager.Instance.GetPooledObject(setGunType.GetCurrentGunProfile().ProjectilePrefab, transform.position, Quaternion.identity);
        MarkProjectile(projectile);
        if (!setGunType.GetCurrentGunProfile().InfiniteAmmo) setGunType.ReduceAmmo(setGunType.GetCurrentGunProfile().AmmoCostPerShot);
    }

    private void ShootCluster()
    {
        float height = setGunType.GetCurrentGunProfile().Angle * setGunType.GetCurrentGunProfile().Rows;
        float width = setGunType.GetCurrentGunProfile().Angle * setGunType.GetCurrentGunProfile().Columns;

        for (int row = 0; row < setGunType.GetCurrentGunProfile().Rows; row++)
        {
            for (int column = 0; column < setGunType.GetCurrentGunProfile().Columns; column++)
            {
                GameObject projectile = ObjectPoolManager.Instance.GetPooledObject(
                    setGunType.GetCurrentGunProfile().ProjectilePrefab, transform.position,
                    Quaternion.Euler(
                        0f - height / 2 + setGunType.GetCurrentGunProfile().Angle * row,
                        0f - width / 2 + setGunType.GetCurrentGunProfile().Angle * column,
                        0));
                MarkProjectile(projectile);
            }
        }
        if (!setGunType.GetCurrentGunProfile().InfiniteAmmo) setGunType.ReduceAmmo(setGunType.GetCurrentGunProfile().AmmoCostPerShot);
    }

    private void MarkProjectile(GameObject _projectile)
    {
        if (_projectile.TryGetComponent(out PlayerProjectileHit playerProjectileHit))
        {
            playerProjectileHit.PlayerID = setGunType.playerID;
        }
        else
        {
            Debug.LogWarning($"Gun does not have a PlayerProjectileHit component.");
        }
    }
}
