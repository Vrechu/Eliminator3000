using UnityEngine;
using UnityEngine.InputSystem;

public class SpawnPlayer : MonoBehaviour
{
    [SerializeField]private Transform[] spawnPoints;
    private bool[] avatarsIngame = new bool[2] {false, false};
    private GameObject[] playerAvatars = new GameObject[2];
    [SerializeField] private string playerDeathSoundEffectName = "Test";
    [SerializeField] private string player2JoinSoundEffectName = "Test";

    private void OnEnable()
    {
        EventBus<LevelReadyEvent>.Subscribe(InstantiateOnLevelReady);
        EventBus<PlayerLivesAtZeroEvent>.Subscribe(OnPlayerLivesAtZero);
        EventBus<PlayerJoinedEvent>.Subscribe(OnInGameJoin);
    }

    private void OnDestroy()
    {
        EventBus<LevelReadyEvent>.UnSubscribe(InstantiateOnLevelReady);
        EventBus<PlayerLivesAtZeroEvent>.UnSubscribe(OnPlayerLivesAtZero);
        EventBus<PlayerJoinedEvent>.UnSubscribe(OnInGameJoin);
    }    

    private void Start()
    {
        EventBus<SpawnerReadyEvent>.Publish(new SpawnerReadyEvent());
    }

    private void InstantiateOnLevelReady(LevelReadyEvent _levelReadyEvent)
    {
        for (int i = 0; i < PlayerProfileManager.Instance.PlayerProfiles.Length; i++)
        {
            if (PlayerProfileManager.Instance.PlayersJoined[i])
            {
                InstantiatePlayerAvatar(i);
            }
        }
    }

    /// <summary>
    /// Publishes a PlayerSpawnEvent when a player joins, providing the appropriate spawn point based on the player's profile.
    /// </summary>
    /// <param name="_playerJoinedEvent">Event info</param>
    public void InstantiatePlayerAvatar(int _playerIndex)
    {
        if (avatarsIngame[_playerIndex]) return;
        if (PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].IngameAvatar != null) return;
        PlayerInput player = PlayerInput.Instantiate(
        PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].ProfilePrefab,
        controlScheme: CheckControlScheme(_playerIndex),
        pairWithDevice: Keyboard.current);

        avatarsIngame[_playerIndex] = true;
        playerAvatars[_playerIndex] = player.gameObject;
        PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].IngameAvatar = player.gameObject;
        PlayerProfileManager.Instance.PlayerProfiles[_playerIndex].AliveInLevel = true;
        player.transform.position = spawnPoints[_playerIndex].position;
        EventBus<PlayerAvatarInstantiatedEvent>.Publish(new PlayerAvatarInstantiatedEvent(_playerIndex));
    }

    private string CheckControlScheme(int _playerIndex)
    {
        switch (_playerIndex)
        {
            case 0:
                return "WASD";
            case 1:
                return "Arrows";
            default:
                Debug.LogError("Invalid player index: " + _playerIndex);
                return null;
        }
    }

    private void OnPlayerLivesAtZero(PlayerLivesAtZeroEvent _playerLivesAtZeroEvent)
    {
        EventBus<PlaySoundAtObjectEvent>.Publish(new PlaySoundAtObjectEvent(playerDeathSoundEffectName, playerAvatars[_playerLivesAtZeroEvent.PlayerIndex]));
        DestroyAvatar(_playerLivesAtZeroEvent.PlayerIndex);
    }

    private void DestroyAvatar(int _playerIndex)
    {
        if (playerAvatars[_playerIndex] != null)
        {
            Destroy(playerAvatars[_playerIndex]);
            avatarsIngame[_playerIndex] = false;
            playerAvatars[_playerIndex] = null;
        }
    }

    private void OnInGameJoin(PlayerJoinedEvent _playerJoinedEvent)
    {
        InstantiatePlayerAvatar(_playerJoinedEvent.PlayerIndex);
        EventBus<PlaySoundAtObjectEvent>.Publish(new PlaySoundAtObjectEvent(player2JoinSoundEffectName, playerAvatars[_playerJoinedEvent.PlayerIndex]));
    }
}