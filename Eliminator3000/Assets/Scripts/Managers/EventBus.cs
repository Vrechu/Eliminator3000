using UnityEngine;
using System;

public abstract class Event { }

/// <summary>
/// Event bus for publishing and subscribing to events of type T.
/// </summary>
/// <typeparam name="T">Event type</typeparam>
public class EventBus<T> where T : Event
{
    public static event Action<T> OnEvent;

    /// <summary>
    /// Subscribe to an event of type T.
    /// </summary>
    /// <param name="method">The method to be called when the event is published.</param>
    public static void Subscribe(Action<T> method)
    {
        OnEvent += method;
    }

    /// <summary>
    /// Unsubscribe from an event of type T.
    /// </summary>
    /// <param name="method">The method to be removed from the event subscription.</param>
    public static void UnSubscribe(Action<T> method)
    {
        OnEvent -= method;
    }

    /// <summary>
    /// Publish an event of type T to all subscribers.
    /// </summary>
    /// <param name="pEvent">The event to be published.</param>
    public static void Publish(T pEvent)
    {
        OnEvent?.Invoke(pEvent);
    }    
}

public class LoadSceneEvent : Event
{
    public string SceneName;
    public LoadSceneEvent(string cSceneName)
    {
        SceneName = cSceneName;
    }
}

#region Profile events

public class PlayerJoinedEvent : Event
{
    public int PlayerIndex;
    public PlayerJoinedEvent(int cPlayer)
    { PlayerIndex = cPlayer; }
}

public class BothPlayersDeadEvent : Event { }

public class PlayerSpawnEvent : Event
{
    public int Player;
    public Transform SpawnPoint;
    public PlayerSpawnEvent(int cPlayer, Transform cSpawnPoint)
    {
        Player = cPlayer;
        SpawnPoint = cSpawnPoint;
    }
}

public class PlayerMenuJoinInputEvent : Event
{
    public int PlayerIndex;
    public PlayerMenuJoinInputEvent(int cPlayerIndex)
    {
        PlayerIndex = cPlayerIndex;
    }
}

public class  PlayerIngameJoinInputEvent : Event
{
    public int PlayerIndex;
    public PlayerIngameJoinInputEvent(int cPlayerIndex)
    {
        PlayerIndex = cPlayerIndex;
    }
}

#endregion

#region Main menu events

public class MainMenuEnterEvent : Event { }


#endregion

#region Game state events
public class GameLoseEvent : Event { }
public class GameWinEvent : Event { }  
public class GameFinishedEvent : Event { }
#endregion

#region Player health events

public class PlayerHealthChangedEvent : Event
{
    public int PlayerIndex;
    public int NewHealth;
    public PlayerHealthChangedEvent(int cPlayerIndex, int cNewHealth)
    {
        PlayerIndex = cPlayerIndex;
        NewHealth = cNewHealth;
    }
}

public class PlayerHitEvent : Event
{
    public int PlayerIndex;
    public int Damage;
    public int ScoreLoss;
    public PlayerHitEvent(int cPlayerIndex, int cDamage, int cScoreLoss)
    {
        PlayerIndex = cPlayerIndex;
        Damage = cDamage;
        ScoreLoss = cScoreLoss;
    }
}

public class HealthPickupEvent : Event
{
    public int PlayerIndex;
    public int HealthAmount;
    public HealthPickupEvent(int cPlayerIndex, int cHealthAmount)
    {
        PlayerIndex = cPlayerIndex;
        HealthAmount = cHealthAmount;
    }
}

public class PlayerLivesChangedEvent : Event
{
    public int PlayerIndex;
    public int NewLives;
    public PlayerLivesChangedEvent(int cPlayerIndex, int cNewLives)
    {
        PlayerIndex = cPlayerIndex;
        NewLives = cNewLives;
    }
}

public class  PlayerLivesAtZeroEvent : Event
{
    public int PlayerIndex;
    public PlayerLivesAtZeroEvent(int cPlayerIndex)
    {
        PlayerIndex = cPlayerIndex;
    }
}

public class PlayerDamagedEvent : Event
{
    public int PlayerIndex;
    public int Damage;
    public PlayerDamagedEvent(int cPlayerIndex, int cDamage)
    {
        PlayerIndex = cPlayerIndex;
        Damage = cDamage;
    }
}

#endregion

#region Player score events

public class PlayerScoreChangedEvent : Event
{
    public int PlayerIndex;
    public int NewScore;
    public PlayerScoreChangedEvent(int cPlayerIndex, int cNewScore)
    {
        PlayerIndex = cPlayerIndex;
        NewScore = cNewScore;
    }
}

public class PlayerScoredEvent : Event
{
    public int PlayerIndex;
    public int Score;
    public PlayerScoredEvent(int cPlayerIndex, int cScore)
    {
        PlayerIndex = cPlayerIndex;
        Score = cScore;
    }
}

public class LevelScoreCalculatedEvent : Event
{
    public int LevelIndex;
    public LevelScoreCalculatedEvent(int _levelIndex)
    {
        LevelIndex = _levelIndex;
    }
}

public class PlayerScoreMultiplierGainedEvent : Event
{
    public int PlayerIndex;
    public int MultiplierGained;
        public PlayerScoreMultiplierGainedEvent(int cPlayerIndex, int cMultiplierGained)
    {   PlayerIndex = cPlayerIndex;
        MultiplierGained = cMultiplierGained;
    }
}

public class PlayerprojectileMissedEvent : Event
{
    public int PlayerIndex;
    public int MultiplierLost;
    public PlayerprojectileMissedEvent(int cPlayerIndex, int cMultiplierLost)
    {
        PlayerIndex = cPlayerIndex;
        MultiplierLost = cMultiplierLost;
    }
}

public class PlayerScoreMultiplierPickupEvent : Event
{
    public int PlayerIndex;
    public int ScaleFactor;
    public float Duration;
    public PlayerScoreMultiplierPickupEvent(int cPlayer, int cNewMultiplier, float cDuration)
    {
        PlayerIndex = cPlayer;
        ScaleFactor = cNewMultiplier;
        Duration = cDuration;
    }
}

public class PlayerScoreMultiplierChangedEvent : Event
{
    public int Player;
    public int NewMultiplier;
    public int Scale;
    public PlayerScoreMultiplierChangedEvent(int cPlayer, int cNewMultiplier, int cScale)
    {
        Player = cPlayer;
        NewMultiplier = cNewMultiplier;
        Scale = cScale;
    }
}

public class EnemyDefeatedEvent : Event
{
    public int PlayerIndex;
    public EnemyDefeatedEvent(int cPlayerIndex)
    {
        PlayerIndex = cPlayerIndex;
    }
}

public class ObstacleDestroyedEvent : Event
{
    public int PlayerIndex;
    public ObstacleDestroyedEvent(int cPlayerIndex)
    {
        PlayerIndex = cPlayerIndex;
    }
}

public class PlayerMultiplierCountDownEvent : Event
{
    public int PlayerIndex;
    public float NewMultiplierDuration;
    public PlayerMultiplierCountDownEvent( int cPlayerIndex, float cNewMultiplierDuration)
    {
        PlayerIndex = cPlayerIndex;
        NewMultiplierDuration = cNewMultiplierDuration;
    }

}



#endregion

#region Player gun events

public class PlayerGunPickupEvent : Event
{
    public int Player;
    public int GunIndex;
    public PlayerGunPickupEvent(int cPlayer, int cGunIndex)
    {
        Player = cPlayer;
        GunIndex = cGunIndex;
    }
}

public class PlayerGunSwapEvent : Event
{
    public int Player;
    public int GunIndex;
    public int[] AmmoCounts = new int[5];
    public bool[] InfiniteAmmos = new bool[5];
    public PlayerGunSwapEvent(int cPlayer, int cGunIndex, int[]cAmmoCounts, bool[] cInfiniteAmmos)
    {
        Player = cPlayer;
        GunIndex = cGunIndex;
        AmmoCounts = cAmmoCounts;
        InfiniteAmmos = cInfiniteAmmos;
    }
}

public class PlayerGunAmmoChangedEvent : Event
{
    public int PlayerIndex;
    public int GunIndex;
    public int NewAmmo;
    public int MaxAmmo;
    public bool InfiniteAmmo;
    public PlayerGunAmmoChangedEvent(int cPlayer, int cGunIndex, int cNewAmmo, int cMaxAmmo, bool cInfiniteAmmo)
    {
        PlayerIndex = cPlayer;
        GunIndex = cGunIndex;
        NewAmmo = cNewAmmo;
        MaxAmmo = cMaxAmmo;
        InfiniteAmmo = cInfiniteAmmo;
    }
}

#endregion

#region Level events

public class  SpawnerReadyEvent : Event
{
    public SpawnerReadyEvent() { }
}

public class  GUIReadyEvent : Event
{
    public GUIReadyEvent() { }
}

public class LevelReadyEvent : Event
{
    public LevelReadyEvent() { }
}

public class  LevelEnteredEvent : Event
{
    public int LevelIndex;
    public LevelEnteredEvent(int cLevelNumber)
    {
        LevelIndex = cLevelNumber;
    }
}

public class  PlayerAvatarInstantiatedEvent : Event
{
    public int PlayerIndex;
    public PlayerAvatarInstantiatedEvent(int cPlayer)
    {
        PlayerIndex = cPlayer;
    }
}

public class LevelFinishedEvent : Event { }

public class EnemySpawnTriggeredEvent : Event
{
    public int WaveNumber;
    public EnemySpawnTriggeredEvent(int cWaveNumber)
    {
        WaveNumber = cWaveNumber;
    }
}

#endregion

#region Player powerup events

public class PlayerShieldPickupEvent : Event
{
    public int Player;
    public int ShieldAmount;
    public PlayerShieldPickupEvent(int cPlayer, int cShieldAmount)
    {
        Player = cPlayer;
        ShieldAmount = cShieldAmount;
    }
}

public class PlayerShieldDropEvent : Event
{
    public int Player;
    public PlayerShieldDropEvent(int cPlayer)
    {
        Player = cPlayer;
    }
}

public class PlayerDummyPickupEvent : Event 
{
    public int PlayerIndex;
    public PlayerDummyPickupEvent(int cPlayer)
    {
        PlayerIndex = cPlayer;
    }
}

public class DummySpawnEvent : Event
{
    public int Player;
    public Vector3 DummyPosition;
    public DummySpawnEvent(int cPlayer, Vector3 cDummyPosition)
    {
        Player = cPlayer;
        DummyPosition = cDummyPosition;
    }
}

public class DummyDespawnEvent : Event
{
    public int Player;
    public DummyDespawnEvent(int cPlayer)
    {
        Player = cPlayer;
    }
}

public class PlayerBlackHolePickupEvent : Event
{
    public int PlayerIndex;
    public PlayerBlackHolePickupEvent(int cPlayer)
    {
        PlayerIndex= cPlayer;
    }
}

public class BlackHoleSpawnEvent : Event
{
    public int Player;
    public Vector3 BlackHolePosition;
    public float SuckSpeed;
    public BlackHoleSpawnEvent(int cPLayer, Vector3 cBlackHolePosition, float cSuckSpeed)
    {
        Player = cPLayer;
        BlackHolePosition = cBlackHolePosition;
        SuckSpeed = cSuckSpeed;
    }
}

public class BlackHoleDespawnEvent : Event
{
    public int Player;
    public BlackHoleDespawnEvent(int cPlayer)
    {
        Player = cPlayer;
    }
}


#endregion

#region Audio events
public class  PlaySoundAtObjectEvent : Event
{
    public string AudioClipName;
    public GameObject TargetObject;
    public PlaySoundAtObjectEvent( string cAudioClipName, GameObject cTargetObject)
    {
        AudioClipName = cAudioClipName;
        TargetObject = cTargetObject;
    }
}

public class StopLoopingSoundAtObjectEvent : Event
{
    public GameObject TargetObject;
    public StopLoopingSoundAtObjectEvent(GameObject cTargetObject)
    {
        TargetObject = cTargetObject;
    }
}

public class MusicReadyEvent : Event
{
    public MusicReadyEvent() { }
}
#endregion