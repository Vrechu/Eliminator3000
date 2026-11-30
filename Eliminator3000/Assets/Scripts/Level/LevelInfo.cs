using UnityEngine;
using UnityEngine.InputSystem;


public class LevelInfo : MonoBehaviour
{
    [SerializeField] private string levelName;
    [TextArea(15, 20), SerializeField]
    private string Info;
    [SerializeField] private int levelIndex;
    [Header("Next level variables"), SerializeField] private float timeTillNextLevel = 10;
    [SerializeField] private string nextLevelSceneName = "MenuScene";
    Timer nextLevelTimer;
    private bool levelFinished = false;

    private void Start()
    {
        if (levelIndex < 1) EventBus<MainMenuEnterEvent>.Publish(new MainMenuEnterEvent()); 
        else EventBus<LevelEnteredEvent>.Publish(new LevelEnteredEvent(levelIndex));
        nextLevelTimer = new Timer(timeTillNextLevel);
    }

    private void Update()
    {
        if ((levelFinished && nextLevelTimer.IsFinished())
            || (Keyboard.current.fKey.isPressed && Keyboard.current.gKey.wasPressedThisFrame))
        {
            EventBus<LoadSceneEvent>.Publish(new LoadSceneEvent(nextLevelSceneName));
        }
    }
}
