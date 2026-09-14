using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public sealed class GameManager : MonoBehaviour
{
    enum GameState { Waiting, Playing, GameOver }

    [SerializeField] UIDocument hud;
    [SerializeField] BirdController bird;
    [SerializeField] ObstacleSpawner spawner;
    [SerializeField] AudioSource musicSource;
    [SerializeField] AudioSource effectsSource;
    [SerializeField] AudioClip pointClip;
    [SerializeField] AudioClip collisionClip;

    GameState state = GameState.Waiting;
    Label scoreLabel;
    Label messageLabel;
    int score;

    public bool IsWaiting => state == GameState.Waiting;
    public bool IsPlaying => state == GameState.Playing;

    void Start()
    {
        VisualElement root = hud.rootVisualElement;
        scoreLabel = root.Q<Label>("score");
        messageLabel = root.Q<Label>("message");
        UpdateHud("PRESS ANY KEY TO START");
        if (musicSource != null) musicSource.Play();
    }

    public void BeginPlay()
    {
        if (!IsWaiting) return;
        state = GameState.Playing;
        bird.EnableGravity();
        spawner.StartSpawning();
        UpdateHud(string.Empty);
    }

    public void AddScore()
    {
        if (!IsPlaying) return;
        score++;
        effectsSource?.PlayOneShot(pointClip);
        UpdateHud(string.Empty);
    }

    public void GameOver()
    {
        if (!IsPlaying) return;
        state = GameState.GameOver;
        Debug.Log("Game over!");
        bird.Die();
        spawner.StopSpawning();
        effectsSource?.PlayOneShot(collisionClip);
        UpdateHud($"GAME OVER\nFINAL SCORE: {score}");
        StartCoroutine(RestartAfterDelay());
    }

    IEnumerator RestartAfterDelay()
    {
        yield return new WaitForSeconds(2.25f);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void UpdateHud(string message)
    {
        if (scoreLabel != null) scoreLabel.text = $"SCORE  {score:000}";
        if (messageLabel != null) messageLabel.text = message;
    }
}
