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


    [Header("GUNS AND AMMO"), SerializeField]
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


    [Header("SCORE AND COMBO"), SerializeField]
    private bool showScoreAndMultiplier = false;
    [SerializeField] private RiveWidget scoreWidget;

    [Header("Score property names")]
    [SerializeField] private string multiplayerPropertyName = "multiplayer";
    [SerializeField] private string overallScorePropertyName = "overallScore";
    [SerializeField] private string p1ScorePropertyName = "p1Score";
    [SerializeField] private string p2ScorePropertyName = "p2Score";

    [Header("Combo slot property names")]
    [SerializeField] private string p1SlotPropertyName = "player1Slot";
    [SerializeField] private string p2SlotPropertyName = "player2Slot";
    [SerializeField] private string comboActivePropertyName = "combo";
    [SerializeField] private string multiplierActivePropertyName = "multiplier";
    [SerializeField] private string comboNumPropertyName = "comboNum";
    [SerializeField] private string timePercentPropertyName = "timePercent";

    private ViewModelInstanceBooleanProperty multiplayerProperty;
    private ViewModelInstanceNumberProperty overallScoreProperty, p1ScoreProperty, p2ScoreProperty;

    private class ComboBindings
    {
        public ViewModelInstanceBooleanProperty Combo, Multiplier;
        public ViewModelInstanceNumberProperty ComboNum, TimePercent;
    }
    private readonly ComboBindings[] comboBindings = new ComboBindings[2];

    // Cached state so values can be pushed once the widget finishes loading
    private readonly int[] playerScores = new int[2];
    private readonly bool[] playerJoined = new bool[2];

    // Time left on the pickup multiplier (purple state), driven by PlayerScoreMultiplierPickupEvent.Duration
    private readonly float[] multiplierTimeLeft = new float[2];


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

        if (showScoreAndMultiplier)
        {
            if (scoreWidget != null) scoreWidget.OnWidgetStatusChanged += HandleScoreWidgetStatusChanges;
            EventBus<PlayerScoreChangedEvent>.Subscribe(SetLevelScoreGUI);
            EventBus<PlayerScoreMultiplierChangedEvent>.Subscribe(SetMultiplierGUI);
            EventBus<PlayerScoreMultiplierPickupEvent>.Subscribe(OnMultiplierPickup);
            EventBus<PlayerMultiplierCountDownEvent>.Subscribe(OnMultiplierCountDown);
        }

        if (showLevelEndStats)
        {
            if (levelEndStatsWidget != null) levelEndStatsWidget.OnWidgetStatusChanged += HandleLevelEndStatsStatusChanged;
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
            if (scoreWidget != null) scoreWidget.OnWidgetStatusChanged -= HandleScoreWidgetStatusChanges;
            EventBus<PlayerScoreChangedEvent>.UnSubscribe(SetLevelScoreGUI);
            EventBus<PlayerScoreMultiplierChangedEvent>.UnSubscribe(SetMultiplierGUI);
            EventBus<PlayerScoreMultiplierPickupEvent>.UnSubscribe(OnMultiplierPickup);
            EventBus<PlayerMultiplierCountDownEvent>.UnSubscribe(OnMultiplierCountDown);
        }

        if (showLevelEndStats)
        {
            if (levelEndStatsWidget != null) levelEndStatsWidget.OnWidgetStatusChanged -= HandleLevelEndStatsStatusChanged;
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
        int i = _playerAvatarInstantiatedEvent.PlayerIndex;
        EnablePlayerGUI(i, true);

        if (i >= 0 && i < playerJoined.Length)
        {
            playerJoined[i] = true;
            RefreshScoreGUI(); // updates the "multiplayer" boolean
        }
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
        if (_playerIndex == 1)
        {
            if (p1GunStateProperties == null) return;
            if (_gunIndex >= p1GunStateProperties.Length || _gunIndex < 0)
            {
                Debug.LogError("GunIndex Out of bounds!");
                return;
            }

            for (int i = 0; p1GunStateProperties.Length > i; i++)
            {
                if (!IsGunImplemented(i))
                {
                    p1GunStateProperties[i].Value = "Unequipped";
                    continue;
                }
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
        if (!IsGunImplemented(_playerGunAmmoChangedEvent.GunIndex)) return;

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

    #region score and combo
    private void HandleScoreWidgetStatusChanges()
    {
        if (!showScoreAndMultiplier) return;
        if (scoreWidget == null || scoreWidget.Status != WidgetStatus.Loaded) return;

        ViewModelInstance vm = scoreWidget.StateMachine.ViewModelInstance;
        if (vm == null) { Debug.LogError("Score widget has no ViewModelInstance"); return; }

        multiplayerProperty = vm.GetBooleanProperty(multiplayerPropertyName);
        overallScoreProperty = vm.GetNumberProperty(overallScorePropertyName);
        p1ScoreProperty = vm.GetNumberProperty(p1ScorePropertyName);
        p2ScoreProperty = vm.GetNumberProperty(p2ScorePropertyName);

        comboBindings[0] = BindCombo(vm, p1SlotPropertyName);
        comboBindings[1] = BindCombo(vm, p2SlotPropertyName);

        RefreshScoreGUI(); // push anything that arrived before the widget loaded
    }

    private ComboBindings BindCombo(ViewModelInstance vm, string slotName)
    {
        var slot = vm.GetViewModelInstanceProperty(slotName);
        if (slot == null) { Debug.LogError($"Combo slot '{slotName}' not found"); return null; }

        return new ComboBindings
        {
            Combo = slot.GetBooleanProperty(comboActivePropertyName),
            Multiplier = slot.GetBooleanProperty(multiplierActivePropertyName),
            ComboNum = slot.GetNumberProperty(comboNumPropertyName),
            TimePercent = slot.GetNumberProperty(timePercentPropertyName),
        };
    }

    private void RefreshScoreGUI()
    {
        if (!showScoreAndMultiplier) return;

        if (multiplayerProperty != null)
            multiplayerProperty.Value = playerJoined[0] && playerJoined[1];

        if (p1ScoreProperty != null) p1ScoreProperty.Value = playerScores[0];
        if (p2ScoreProperty != null) p2ScoreProperty.Value = playerScores[1];
        if (overallScoreProperty != null) overallScoreProperty.Value = playerScores[0] + playerScores[1];
    }

    private void SetLevelScoreGUI(PlayerScoreChangedEvent _scoreChangedEvent)
    {
        if (!showScoreAndMultiplier) return;
        int i = _scoreChangedEvent.PlayerIndex;
        if (i < 0 || i > 1) return;

        playerScores[i] = _scoreChangedEvent.NewScore;
        RefreshScoreGUI();
    }

    // comboNum (the number after the "x") and the combo flag
    private void SetMultiplierGUI(PlayerScoreMultiplierChangedEvent _playerScoreMultiplierChangedEvent)
    {
        if (!showScoreAndMultiplier) return;
        int i = _playerScoreMultiplierChangedEvent.Player;
        if (i < 0 || i > 1) return;

        var b = comboBindings[i];
        if (b == null) return;

        if (b.ComboNum != null) b.ComboNum.Value = _playerScoreMultiplierChangedEvent.NewMultiplier;
        if (b.Combo != null) b.Combo.Value = _playerScoreMultiplierChangedEvent.NewMultiplier > 1;
    }

    // turns the purple multiplier state on for the pickup's duration
    private void OnMultiplierPickup(PlayerScoreMultiplierPickupEvent _e)
    {
        if (!showScoreAndMultiplier) return;
        int i = _e.PlayerIndex;
        if (i < 0 || i > 1 || _e.Duration <= 0f) return;

        multiplierTimeLeft[i] = _e.Duration;

        var b = comboBindings[i];
        if (b?.Multiplier != null) b.Multiplier.Value = true;
    }

    // circular timer: time until the combo starts decreasing
    private void OnMultiplierCountDown(PlayerMultiplierCountDownEvent _e)
    {
        if (!showScoreAndMultiplier) return;
        int i = _e.PlayerIndex;
        if (i < 0 || i > 1) return;

        var b = comboBindings[i];
        if (b?.TimePercent == null) return;

        // event value is 0-1, Rive expects 0-100
        b.TimePercent.Value = Mathf.Clamp01(_e.NewMultiplierDuration) * 100f;
    }

    // switches the purple multiplier state off when the pickup runs out
    private void Update()
    {
        if (!showScoreAndMultiplier) return;

        for (int i = 0; i < 2; i++)
        {
            if (multiplierTimeLeft[i] <= 0f) continue;

            multiplierTimeLeft[i] -= Time.deltaTime;
            if (multiplierTimeLeft[i] > 0f) continue;

            multiplierTimeLeft[i] = 0f;
            var b = comboBindings[i];
            if (b?.Multiplier != null) b.Multiplier.Value = false;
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
        if (levelEndTwoPlayerBoolProperty == null) return;
        levelEndTwoPlayerBoolProperty.Value = PlayerProfileManager.Instance.PlayersJoined[1];
    }
    #endregion
}