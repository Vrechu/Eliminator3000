using UnityEngine;

public class LivesManager : MonoBehaviour
{
    //private PlayerProfileManager playerProfileManager;
    [SerializeField] private int maxLives = 3;
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private string playerLoseLifeSoundEffectName = "Test";
    [SerializeField] private string playerLoseShieldSoundEffectName = "Test";

    private void OnEnable()
    {
        EventBus<PlayerAvatarInstantiatedEvent>.Subscribe(OnPlayerInstantiated);
        EventBus<PlayerHitEvent>.Subscribe(OnPlayerHit);
        EventBus<HealthPickupEvent>.Subscribe(OnHealthPickup);
    }

    private void OnDestroy()
    {
        EventBus<PlayerAvatarInstantiatedEvent>.UnSubscribe(OnPlayerInstantiated);
        EventBus<PlayerHitEvent>.UnSubscribe(OnPlayerHit);
        EventBus<HealthPickupEvent>.UnSubscribe(OnHealthPickup);
    }

    private void Start()
    {
        //playerProfileManager = PlayerProfileManager.Instance;
    }

    private void OnPlayerInstantiated(PlayerAvatarInstantiatedEvent _playerAvatarInstantiatedEvent)
    {
        ResetPlayer(_playerAvatarInstantiatedEvent.PlayerIndex);
    }

    private void ResetPlayer(int _playerIndex)
    {
        PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].Lives = maxLives;
        PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].Health = maxHealth;
        EventBus<PlayerHealthChangedEvent>.Publish(new PlayerHealthChangedEvent(_playerIndex, PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].Health));
        EventBus<PlayerLivesChangedEvent>.Publish(new PlayerLivesChangedEvent(_playerIndex, PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].Lives));
    }

    private void OnPlayerHit(PlayerHitEvent _context)
    {
        if (CheckShielded(_context.PlayerIndex)) return;
        LoseHealth(_context.PlayerIndex, _context.Damage);

    }

    /// <summary>
    /// Reduces the life of the specified player by the given amount and publishes an event to notify other systems of the change. 
    /// If the player's lives reach zero, it also publishes a separate event to indicate that the player has no remaining lives.
    /// </summary>
    /// <param name="_playerIndex">Player to lose a life</param>
    /// <param name="_damageAmount">Amount of lives to lose</param>
    public void LoseHealth(int _playerIndex, int _damageAmount)
    {
        EventBus<PlayerDamagedEvent>.Publish(new PlayerDamagedEvent(_playerIndex, StatDamage(_playerIndex, _damageAmount)));

        PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].Health -= _damageAmount;
        CheckHealth(_playerIndex);
    }

    private int StatDamage(int _playerIndex, int _damageAmount)
    {
        if (PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].Health - _damageAmount < 0)
        {
            return PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].Health;
        }
        else
        {
            return _damageAmount;
        }
    }

    private void OnHealthPickup(HealthPickupEvent _healthPickupEvent)
    {
        GainHealth(_healthPickupEvent.PlayerIndex, _healthPickupEvent.HealthAmount);
    }

    private void GainHealth(int _playerIndex, int _amount)
    {
        PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].Health += _amount;
        CheckHealth(_playerIndex);
    }

    /// <summary>
    /// Checks if the specified player has any remaining lives. 
    /// If the player's lives are zero or less, it publishes an event to notify other systems that the player has no remaining lives.
    /// </summary>
    /// <param name="_playerIndex">Player whos lives are checked</param>
    private void CheckHealth(int _playerIndex)
    {
        if (PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].Health <= 0)
        {
            PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].Health = maxHealth;
            LoseLife(_playerIndex);
        }
        if (PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].Health > maxHealth)
        {
            PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].Health = maxHealth;
        }
        EventBus<PlayerHealthChangedEvent>.Publish(new PlayerHealthChangedEvent(_playerIndex, PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].Health));
    }

    private void LoseLife(int _playerIndex, int _amount = 1)
    {
        PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].Lives -= _amount;
        CheckLives(_playerIndex);
        EventBus<PlayerLivesChangedEvent>.Publish(new(_playerIndex, PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].Lives));
    }

    private void CheckLives(int _playerIndex)
    {
        if (PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].Lives <= 0)
        {
            PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].AliveInLevel = false;
            EventBus<PlayerLivesAtZeroEvent>.Publish(new(_playerIndex));
            PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].Health = 0;

            CheckPlayersAlive();
            return;
        }
        EventBus<PlaySoundAtObjectEvent>.Publish(new PlaySoundAtObjectEvent(playerLoseLifeSoundEffectName, PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].IngameAvatar));
    }

    private void CheckPlayersAlive()
    {
        if (PlayerProfileManager.Instance.BothPlayersDead())
        {
            EventBus<BothPlayersDeadEvent>.Publish(new BothPlayersDeadEvent());
        }
    }

    private bool CheckShielded(int _playerIndex)
    {
        if (PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].Shield < 1) return false;
        PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].Shield--;
        if (PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].Shield < 1)
            EventBus<PlayerShieldDropEvent>.Publish(new PlayerShieldDropEvent(_playerIndex));

        EventBus<PlaySoundAtObjectEvent>.Publish(new PlaySoundAtObjectEvent(playerLoseShieldSoundEffectName, PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].IngameAvatar));
        return true;
    }
}
