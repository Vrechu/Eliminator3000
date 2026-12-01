using Rive;
using Rive.Components;
using UnityEngine;

public class UpdateRiveGUI : MonoBehaviour
{
    [Header("PLAYER GUI OBJECTS")]    
    [SerializeField] private GameObject player0GUIObject;
    [SerializeField] private GameObject player1GUIObject;


    [Header("HEALTH AND LIVES"), SerializeField]
    private bool showHealthAndLives = false;
    [SerializeField] private RiveWidget p0HealthWidget;
    [SerializeField] private RiveWidget p1HealthWidget;

    [SerializeField] private string healthAmountPropertyName, livesAmountPropertyName;
    private ViewModelInstanceNumberProperty
        p0HealthAmountProperty, p0LivesAmountProperty,
        p1HealthAmountProperty, p1LivesAmountProperty;


    [Header("GUNS AND AMMO"),SerializeField] 
    private bool showGunsAndAmmo = false;
    [Header("Gun widgets: "), SerializeField] private RiveWidget p0GunWidget;
    [SerializeField] private RiveWidget p1GunWidget;    

    [Header("Gun Property names: "), SerializeField] private string gunInstancePropertyName;
    [SerializeField] private string gunStatePropertyName;
    [SerializeField] private string gunIconPropertyName;
    [SerializeField] private string gunAmmoPropertyName;

    private ViewModelInstanceEnumProperty
        p0BaseGunStateProperty, p0RapidGunStateProperty, p0ClusterGunStateProperty, p0BoomerangGunStateProperty, p0HomingGunStateProperty, // p0
        p1BaseGunStateProperty, p1RapidGunStateProperty, p1ClusterGunStateProperty, p1BoomerangGunStateProperty, p1HomingGunStateProperty,
        p0BaseGunIconProperty, p0RapidGunIconProperty, p0ClusterGunIconProperty, p0BoomerangGunIconProperty, p0HomingGunIconProperty, // p1
        p1BaseGunIconProperty, p1RapidGunIconProperty, p1ClusterGunIconProperty, p1BoomerangGunIconProperty, p1HomingGunIconProperty;

    private ViewModelInstanceEnumProperty[] p0GunStateProperties, p1GunStateProperties, p0GunIconProperties, p1GunIconProperties;

    [Header("Gun availability"), SerializeField]
    private bool[] gunImplemented = { true, true, true, false, false };

    private bool IsGunImplemented(int index) =>
        index >= 0 && index < gunImplemented.Length && gunImplemented[index];

    private ViewModelInstanceNumberProperty 
        p0BaseGunAmmoProperty, p0RapidGunAmmoProperty, p0ClusterGunAmmoProperty, p0BoomerangGunAmmoProperty, p0HomingGunAmmoProperty,
        p1BaseGunAmmoProperty, p1RapidGunAmmoProperty, p1ClusterGunAmmoProperty, p1BoomerangGunAmmoProperty, p1HomingGunAmmoProperty;
    private ViewModelInstanceNumberProperty[] p0GunAmmoProperties, p1GunAmmoProperties;

    [Header("SCORE AND MULTIPLIER"), SerializeField]
    private bool showScoreAndMultiplier = false;
    [SerializeField] private RiveWidget p0ScoreWidget;
    [SerializeField] private RiveWidget p1ScoreWidget;

    [SerializeField] private string levelScoreAmountPropertyName, totalScoreAmountPropertyName, multiplierAmountPropertyname;
    private ViewModelInstanceNumberProperty
        p0LevelScoreAmountProperty, p0TotalScoreAmountProperty, p0MultiplierAmountProperty,
        p1LevelScoreAmountProperty, p1TotalScoreAmountProperty, p1MultiplierAmountProperty;


    [Header("LEVEL END STATS"), SerializeField]
    private bool showLevelEndStats = false;
    [SerializeField] private RiveWidget levelEndStatsWidget;


    [SerializeField]
    private string
        levelEndTwoPlayerBoolPropertyName,
        p0ProgrssionPropertyName, p0EnemiesDefeatedProprtyName, p0ObstaclesDestroyedPropertyName, p0DamageTakenPropertyName, p0LevelScorePropertyName,
        p1ProgrssionPropertyName, p1EnemiesDefeatedProprtyName, p1ObstaclesDestroyedPropertyName, p1DamageTakenPropertyName, p1LevelScorePropertyName,
        combinedLevelScorePropertyname;

    private ViewModelInstanceBooleanProperty levelEndTwoPlayerBoolProperty;
    private ViewModelInstanceNumberProperty
        p0LevelProgressionProperty, p0LevelEnemiesDefeatedStatProperty, p0LevelObstaclesDestroyedStatProperty, p0LevelDamageTakenStatProperty, p0LevelScoreStatProperty,
        p1LevelProgressionProperty, p1LevelEnemiesDefeatedStatProperty, p1LevelObstaclesDestroyedStatProperty, p1LevelDamageTakenStatProperty, p1LevelScoreStatProperty,
        combinedlevelScoreProperty;

    private void OnEnable()
    {
        EventBus<PlayerAvatarInstantiatedEvent>.Subscribe(OnPlayerAvatarInitiated);

        if (showHealthAndLives)
        {
            if (p0HealthWidget != null) p0HealthWidget.OnWidgetStatusChanged += HandleHealthWidgetStatusChanges;
            if (p1HealthWidget != null) p1HealthWidget.OnWidgetStatusChanged += HandleHealthWidgetStatusChanges;
            EventBus<PlayerLivesChangedEvent>.Subscribe(SetLivesGUI);
            EventBus<PlayerHealthChangedEvent>.Subscribe(SetHealthGUI);
        }

        if (showGunsAndAmmo)
        {
            if (p0GunWidget != null) p0GunWidget.OnWidgetStatusChanged += HandleGunWidgetStatusChanges;
            if (p1GunWidget != null) p1GunWidget.OnWidgetStatusChanged += HandleGunWidgetStatusChanges;
            
            EventBus<PlayerGunSwapEvent>.Subscribe(OnGunSwap);
            EventBus<PlayerGunAmmoChangedEvent>.Subscribe(OnAmmoChanged);
        }

        if(showScoreAndMultiplier)
        {
            if (p0ScoreWidget != null) p0ScoreWidget.OnWidgetStatusChanged += HandleScoreWidgetStatusChanges;
            if (p1ScoreWidget != null) p1ScoreWidget.OnWidgetStatusChanged += HandleScoreWidgetStatusChanges;
            EventBus<PlayerScoreChangedEvent>.Subscribe(SetLevelScoreGUI);
            EventBus<PlayerScoreMultiplierChangedEvent>.Subscribe(SetMultiplierGUI);
        }

        if (showLevelEndStats)
        {
            if (levelEndStatsWidget != null) levelEndStatsWidget.OnWidgetStatusChanged += HandleScoreWidgetStatusChanges;
            EventBus<LevelFinishedEvent>.Subscribe(OnLevelFinished);
        }
    }

    private void OnDestroy()
    {
        EventBus<PlayerAvatarInstantiatedEvent>.UnSubscribe(OnPlayerAvatarInitiated);
        if (showHealthAndLives)
        {
            if (p0HealthWidget != null) p0HealthWidget.OnWidgetStatusChanged -= HandleHealthWidgetStatusChanges;
            if (p1HealthWidget != null) p1HealthWidget.OnWidgetStatusChanged -= HandleHealthWidgetStatusChanges;
            EventBus<PlayerLivesChangedEvent>.UnSubscribe(SetLivesGUI);
            EventBus<PlayerHealthChangedEvent>.UnSubscribe(SetHealthGUI);
        }

        if (showGunsAndAmmo)
        {
            if (p0GunWidget != null) p0GunWidget.OnWidgetStatusChanged -= HandleGunWidgetStatusChanges;
            if (p1GunWidget != null) p1GunWidget.OnWidgetStatusChanged -= HandleGunWidgetStatusChanges;
            EventBus<PlayerGunSwapEvent>.UnSubscribe(OnGunSwap);
            EventBus<PlayerGunAmmoChangedEvent>.UnSubscribe(OnAmmoChanged);
        }

        if (showScoreAndMultiplier)
        {
            if (p0ScoreWidget != null) p0ScoreWidget.OnWidgetStatusChanged -= HandleScoreWidgetStatusChanges;
            if (p1ScoreWidget != null) p1ScoreWidget.OnWidgetStatusChanged -= HandleScoreWidgetStatusChanges;
            EventBus<PlayerScoreChangedEvent>.UnSubscribe(SetLevelScoreGUI);
            EventBus<PlayerScoreMultiplierChangedEvent>.UnSubscribe(SetMultiplierGUI);
        }

        if (showLevelEndStats)
        {
            if (levelEndStatsWidget != null) levelEndStatsWidget.OnWidgetStatusChanged -= HandleScoreWidgetStatusChanges;
            EventBus<LevelFinishedEvent>.UnSubscribe(OnLevelFinished);
        }

        //EventBus<GameWinEvent>.UnSubscribe(EnableWinGUI);
        //EventBus<GameLoseEvent>.UnSubscribe(EnableLoseGUIgame);
        //EventBus<LevelScoreCalculatedEvent>.UnSubscribe(OnLevelScoreCalculated);
    }

    private void Start()
    {
        DisableGUI();
        EventBus<GUIReadyEvent>.Publish(new GUIReadyEvent());
    }

    private void DisableGUI()
    {
        //if (winGUI.enabled) winGUI.enabled = false;
        //if (loseGUI.enabled) loseGUI.enabled = false;
        //if (finalScoreGUI.enabled) finalScoreGUI.enabled = false;

        if (player0GUIObject != null && player0GUIObject.activeSelf) player0GUIObject.SetActive(false);
        if (player1GUIObject != null && player1GUIObject.activeSelf) player1GUIObject.SetActive(false);
        if (levelEndStatsWidget != null && levelEndStatsWidget.gameObject.activeSelf) levelEndStatsWidget.gameObject.SetActive(false);
    }

    private void OnPlayerAvatarInitiated(PlayerAvatarInstantiatedEvent _playerAvatarInstantiatedEvent)
    {
        EnablePlayerGUI(_playerAvatarInstantiatedEvent.PlayerIndex, true);
    }

    private void EnablePlayerGUI(int _playerIndex, bool _enable)
    {
        if (_playerIndex == 0)
        {
            player0GUIObject.SetActive(_enable);
        }
        else if (_playerIndex == 1)
        {
            player1GUIObject.SetActive(_enable);
        }
    }

    #region health and lives

    private void HandleHealthWidgetStatusChanges()
    {
        if (!showHealthAndLives) return;
        if (p0HealthWidget.Status == WidgetStatus.Loaded)
        {
            p0HealthAmountProperty = p0HealthWidget.StateMachine.ViewModelInstance.GetNumberProperty(healthAmountPropertyName);
            p0LivesAmountProperty = p0HealthWidget.StateMachine.ViewModelInstance.GetNumberProperty(livesAmountPropertyName);
        }
        if (p1HealthWidget.Status == WidgetStatus.Loaded)
        {
            p1HealthAmountProperty = p1HealthWidget.StateMachine.ViewModelInstance.GetNumberProperty(healthAmountPropertyName);
            p1LivesAmountProperty = p1HealthWidget.StateMachine.ViewModelInstance.GetNumberProperty(livesAmountPropertyName);
        }
    }

    private void SetLivesGUI(PlayerLivesChangedEvent _playerLivesChangedEvent)
    {
        if (!showHealthAndLives) return;
        if (p0LivesAmountProperty != null && _playerLivesChangedEvent.PlayerIndex == 0)
        {
            p0LivesAmountProperty.Value = _playerLivesChangedEvent.NewLives;
        }
        else if (p1LivesAmountProperty != null && _playerLivesChangedEvent.PlayerIndex == 1)
        {
            p1LivesAmountProperty.Value = _playerLivesChangedEvent.NewLives;
        }
    }

    private void SetHealthGUI(PlayerHealthChangedEvent _playerHealthChangedEvent)
    {
        if (!showHealthAndLives) return;
        if (p0HealthAmountProperty != null && _playerHealthChangedEvent.PlayerIndex == 0)
        {
            p0HealthAmountProperty.Value = _playerHealthChangedEvent.NewHealth;
        }
        else if (p1HealthAmountProperty != null && _playerHealthChangedEvent.PlayerIndex == 1)
        {
            p1HealthAmountProperty.Value = _playerHealthChangedEvent.NewHealth;
        }
    }

    private void SetLevelScoreGUI(PlayerScoreChangedEvent _scoreChangedEvent)
    {
        if (!showScoreAndMultiplier) return;
        if (p0LevelScoreAmountProperty != null && _scoreChangedEvent.PlayerIndex == 0)
        {
            p0LevelScoreAmountProperty.Value = _scoreChangedEvent.NewScore;
        }
        else if (p1LevelScoreAmountProperty != null && _scoreChangedEvent.PlayerIndex == 1)
        {
            p1LevelScoreAmountProperty.Value = _scoreChangedEvent.NewScore;
        }
    }

    private void SetMultiplierGUI(PlayerScoreMultiplierChangedEvent _playerScoreMultiplierChangedEvent)
    {
        if (!showScoreAndMultiplier) return;
        if (p0MultiplierAmountProperty != null && _playerScoreMultiplierChangedEvent.Player == 0)
        {
            p0MultiplierAmountProperty.Value = _playerScoreMultiplierChangedEvent.NewMultiplier;
        }
        else if (p1MultiplierAmountProperty != null && _playerScoreMultiplierChangedEvent.Player == 1)
        {
            p1MultiplierAmountProperty.Value = _playerScoreMultiplierChangedEvent.NewMultiplier;
        }
    }

    #endregion

    #region guns and ammo
    private void HandleGunWidgetStatusChanges()
    {
        if (!showGunsAndAmmo) return;

        if (p0GunWidget != null && p0GunWidget.Status == WidgetStatus.Loaded)
            BindGunProperties(p0GunWidget, 0);

        if (p1GunWidget != null && p1GunWidget.Status == WidgetStatus.Loaded)
            BindGunProperties(p1GunWidget, 1);
    }

    private void BindGunProperties(RiveWidget widget, int player)
    {
        ViewModelInstance viewModelInstance = widget.StateMachine.ViewModelInstance;
        if (viewModelInstance == null) { Debug.LogError($"P{player} gun widget has no ViewModelInstance"); return; }

        const int gunCount = 5;
        ViewModelInstanceEnumProperty[] states = new ViewModelInstanceEnumProperty[gunCount];
        ViewModelInstanceEnumProperty[] icons = new ViewModelInstanceEnumProperty[gunCount];
        ViewModelInstanceNumberProperty[] ammos = new ViewModelInstanceNumberProperty[gunCount];
        string[] iconNames = { "Default", "RapidFire", "ProjectileBarrage", "Boomerang", "Homing" };

        for (int i = 0; i < gunCount; i++)
        {
            var gun = viewModelInstance.GetViewModelInstanceProperty(gunInstancePropertyName + (i + 1));
            if (gun == null) { Debug.LogError($"Gun instance {i + 1} not found"); return; }

            states[i] = gun.GetEnumProperty(gunStatePropertyName);
            icons[i] = gun.GetEnumProperty(gunIconPropertyName);
            ammos[i] = gun.GetNumberProperty(gunAmmoPropertyName);

            if (IsGunImplemented(i))
            {
                icons[i].Value = iconNames[i];
            }
            else
            {
                // Gun not in the build yet: show it as locked with no ammo
                states[i].Value = "Unequipped";
                ammos[i].Value = 0;
            }
        }

        if (player == 0) { p0GunStateProperties = states; p0GunIconProperties = icons; p0GunAmmoProperties = ammos; }
        else { p1GunStateProperties = states; p1GunIconProperties = icons; p1GunAmmoProperties = ammos; }
    }


    private void OnGunSwap(PlayerGunSwapEvent _playerGunSwapEvent)
    {
        SwitchGunGUI(_playerGunSwapEvent.Player, _playerGunSwapEvent.GunIndex, _playerGunSwapEvent.AmmoCounts, _playerGunSwapEvent.InfiniteAmmos);
    }

    private void SwitchGunGUI(int _playerIndex, int _gunIndex, int[] _ammos, bool[] _infiniteAmmos)
    {
        if (!showGunsAndAmmo) return;
        if (_playerIndex == 0)
        {
            if (p0GunStateProperties == null) return;
            if (_gunIndex >= p0GunStateProperties.Length || _gunIndex < 0)
            {
                Debug.LogError("GunIndex Out of bounds!");
                return;
            }

            for (int i = 0; p0GunStateProperties.Length > i; i++)
            {
                if (!IsGunImplemented(i))
                {
                    p0GunStateProperties[i].Value = "Unequipped";
                    continue;
                }
                if (i >= _ammos.Length) break;
                if (i == _gunIndex)
                {
                    p0GunStateProperties[i].Value = "Selected";
                    continue;
                }
                if (_ammos[i] > 0 || _infiniteAmmos[i])
                {
                    p0GunStateProperties[i].Value = "Active";
                    continue;
                }
                if (_ammos[i] < 0)
                {
                    p0GunStateProperties[i].Value = "Unequipped";
                    continue;
                }
                p0GunStateProperties[i].Value = "Inactive";
            }
        }
        if (p1GunStateProperties == null) return;
        if (_playerIndex == 1)
        {
            if (_gunIndex >= p1GunStateProperties.Length || _gunIndex < 0)
            {
                Debug.LogError("GunIndex Out of bounds!");
                return;
            }

            for (int i = 0; p1GunStateProperties.Length > i; i++)
            {
                if (i >= _ammos.Length) break;
                if (i == _gunIndex)
                {
                    p1GunStateProperties[i].Value = "Selected";
                    continue;
                }
                if (_ammos[i] > 0 || _infiniteAmmos[i])
                {
                    p1GunStateProperties[i].Value = "Active";
                    continue;
                }
                if (_ammos[i] < 0)
                {
                    p1GunStateProperties[i].Value = "Unequipped";
                    continue;
                }
                p1GunStateProperties[i].Value = "Inactive";
            }
        }
    }

    private void OnAmmoChanged(PlayerGunAmmoChangedEvent _playerGunAmmoChangedEvent)
    {
        if (!showGunsAndAmmo) return;
        if (_playerGunAmmoChangedEvent.PlayerIndex == 0)
        {
            if (p0GunAmmoProperties == null) return;
            if (_playerGunAmmoChangedEvent.GunIndex >= p0GunAmmoProperties.Length || _playerGunAmmoChangedEvent.GunIndex < 0)
            {
                Debug.LogError("GunIndex Out of bounds!");
                return;
            }
            if (_playerGunAmmoChangedEvent.MaxAmmo == 0)
            {
                p0GunAmmoProperties[_playerGunAmmoChangedEvent.GunIndex].Value = 0;
                return;
            }
            p0GunAmmoProperties[_playerGunAmmoChangedEvent.GunIndex].Value =
                100f / _playerGunAmmoChangedEvent.MaxAmmo * _playerGunAmmoChangedEvent.NewAmmo;
        }
        if (_playerGunAmmoChangedEvent.PlayerIndex == 1)
        {
            if (p1GunAmmoProperties == null) return;
            if (_playerGunAmmoChangedEvent.GunIndex >= p1GunAmmoProperties.Length || _playerGunAmmoChangedEvent.GunIndex < 0)
            {
                Debug.LogError("GunIndex Out of bounds!");
                return;
            }
            if (_playerGunAmmoChangedEvent.MaxAmmo == 0)
            {
                p1GunAmmoProperties[_playerGunAmmoChangedEvent.GunIndex].Value = 0;
                return;
            }
            p1GunAmmoProperties[_playerGunAmmoChangedEvent.GunIndex].Value =
                100f / _playerGunAmmoChangedEvent.MaxAmmo * _playerGunAmmoChangedEvent.NewAmmo;
        }
    }

    #endregion

    #region score and multiplier
    private void HandleScoreWidgetStatusChanges()
    {
        if (!showScoreAndMultiplier) return;
        if (p0ScoreWidget.Status == WidgetStatus.Loaded)
        {
            p0LevelScoreAmountProperty = p0ScoreWidget.StateMachine.ViewModelInstance.GetNumberProperty(levelScoreAmountPropertyName);
            p0TotalScoreAmountProperty = p0ScoreWidget.StateMachine.ViewModelInstance.GetNumberProperty(totalScoreAmountPropertyName);
            p0MultiplierAmountProperty = p0ScoreWidget.StateMachine.ViewModelInstance.GetNumberProperty(multiplierAmountPropertyname);
        }
        if (p1ScoreWidget.Status == WidgetStatus.Loaded)
        {
            p1LevelScoreAmountProperty = p1ScoreWidget.StateMachine.ViewModelInstance.GetNumberProperty(levelScoreAmountPropertyName);
            p1TotalScoreAmountProperty = p1ScoreWidget.StateMachine.ViewModelInstance.GetNumberProperty(totalScoreAmountPropertyName);
            p1MultiplierAmountProperty = p1ScoreWidget.StateMachine.ViewModelInstance.GetNumberProperty(multiplierAmountPropertyname);
        }
    }
    #endregion

    #region End stats
    private void HandleLevelEndStatsStatusChanged()
    {
        if (!showLevelEndStats) return;
        if (levelEndStatsWidget.Status == WidgetStatus.Loaded)
        {
            levelEndTwoPlayerBoolProperty = levelEndStatsWidget.StateMachine.ViewModelInstance.GetBooleanProperty(levelEndTwoPlayerBoolPropertyName);

            p0LevelProgressionProperty = levelEndStatsWidget.StateMachine.ViewModelInstance.GetNumberProperty(p0ProgrssionPropertyName);
            p0LevelEnemiesDefeatedStatProperty = levelEndStatsWidget.StateMachine.ViewModelInstance.GetNumberProperty(p0EnemiesDefeatedProprtyName);
            p0LevelObstaclesDestroyedStatProperty = levelEndStatsWidget.StateMachine.ViewModelInstance.GetNumberProperty(p0ObstaclesDestroyedPropertyName);
            p0LevelDamageTakenStatProperty = levelEndStatsWidget.StateMachine.ViewModelInstance.GetNumberProperty(p0DamageTakenPropertyName);
            p0LevelScoreStatProperty = levelEndStatsWidget.StateMachine.ViewModelInstance.GetNumberProperty(p0LevelScorePropertyName);

            p1LevelProgressionProperty = levelEndStatsWidget.StateMachine.ViewModelInstance.GetNumberProperty(p1ProgrssionPropertyName);
            p1LevelEnemiesDefeatedStatProperty = levelEndStatsWidget.StateMachine.ViewModelInstance.GetNumberProperty(p1EnemiesDefeatedProprtyName);
            p1LevelObstaclesDestroyedStatProperty = levelEndStatsWidget.StateMachine.ViewModelInstance.GetNumberProperty(p1ObstaclesDestroyedPropertyName);
            p1LevelDamageTakenStatProperty = levelEndStatsWidget.StateMachine.ViewModelInstance.GetNumberProperty(p1DamageTakenPropertyName);
            p1LevelScoreStatProperty = levelEndStatsWidget.StateMachine.ViewModelInstance.GetNumberProperty(p1LevelScorePropertyName);

            combinedlevelScoreProperty = levelEndStatsWidget.StateMachine.ViewModelInstance.GetNumberProperty(combinedLevelScorePropertyname);
        }
    }

    private void OnLevelFinished(LevelFinishedEvent _levelFinishedEvent)
    {
        if (!showLevelEndStats) return;
        levelEndTwoPlayerBoolProperty.Value = PlayerProfileManager.Instance.PlayersJoined[1];
    }
    #endregion
}
