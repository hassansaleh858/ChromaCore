using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Runs a round of the game: spawning SHARDS, score, lives, difficulty, pause and game over.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum State { Countdown, Playing, Paused, GameOver }

    [Header("Rules")]
    public int startingLives = 3;
    public int pointsPerLevel = 10;

    [Header("Difficulty")]
    public float startSpawnInterval = 0.95f;
    public float startShardSpeed = 5.2f;
    public float spawnIntervalMultiplier = 0.85f; // every level, shards spawn more often
    public float minSpawnInterval = 0.3f;
    public float speedIncrease = 0.6f;            // every level, shards fly faster
    public float maxShardSpeed = 12f;

    public State CurrentState { get; private set; }
    public PlayerCore Player { get; private set; }
    public int Score { get; private set; }
    public int Lives { get; private set; }
    public int Level { get; private set; }
    public int HighScore { get; private set; }
    public int Combo { get; private set; }

    float spawnInterval;
    float shardSpeed;
    float spawnTimer;
    State stateBeforePause;

    Arena arena;
    GameUI ui;

    void Awake()
    {
        Instance = this;
        // Coming back into this scene must never start paused.
        Time.timeScale = 1f;
        AudioListener.pause = false;
        AudioManager.Ensure().SetMusicDucked(false);
    }

    void Start()
    {
        GameFX.Create(Camera.main, true);
        arena = Arena.Build();
        Player = PlayerCore.Create(Arena.HalfSize);
        arena.SetTint(Palette.Get(Player.CurrentColor));

        Lives = startingLives;
        Level = 1;
        spawnInterval = startSpawnInterval;
        shardSpeed = startShardSpeed;
        HighScore = PlayerPrefs.GetInt("HighScore", 0);

        ui = GameUI.Create(this);
        ReadCommandLine();
        StartCoroutine(CountdownRoutine());
    }

    IEnumerator CountdownRoutine()
    {
        CurrentState = State.Countdown;
        string[] steps = { "3", "2", "1" };
        foreach (string s in steps)
        {
            ui.ShowBanner(s, Color.white, 0.6f);
            AudioManager.Instance.PlayClick();
            yield return new WaitForSeconds(0.6f);
        }
        ui.ShowBanner("GO!", Palette.Get(Player.CurrentColor), 0.8f);
        AudioManager.Instance.PlayLevelUp();
        CurrentState = State.Playing;
        spawnTimer = 0.3f;
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (CurrentState == State.Paused) Resume();
            else if (CurrentState == State.Playing || CurrentState == State.Countdown) Pause();
        }

        if (CurrentState == State.Playing)
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f)
            {
                SpawnShard();
                spawnTimer = spawnInterval * Random.Range(0.75f, 1.25f);
            }
        }
    }

    void SpawnShard()
    {
        // Pick a spot on the edge that isn't right on top of the CORE.
        Vector3 start = Arena.RandomEdgePoint();
        for (int i = 0; i < 5 && Vector3.Distance(start, Player.transform.position) < 4f; i++)
        {
            start = Arena.RandomEdgePoint();
        }

        ChromaColor color = Palette.RandomColor();
        Shard.Spawn(color, start, Player.transform.position, shardSpeed, Arena.HalfSize + 3f);
        GameFX.Instance.Burst(start, Palette.Glow(color, 3f), 6, 3f);
    }

    public void OnPlayerSwitchedColor(ChromaColor color)
    {
        arena.SetTint(Palette.Get(color));
        ui.OnColorChanged(color);
    }

    // Called by a SHARD when it touches the CORE.
    public void OnShardTouched(Shard shard)
    {
        if (CurrentState != State.Playing && CurrentState != State.Countdown) return;

        Vector3 p = shard.transform.position;

        if (shard.Color == Player.CurrentColor)
        {
            // Same color: absorb it
            Score++;
            Combo++;
            GameFX.Instance.Burst(p, Palette.Glow(shard.Color, 4f), 28, 7f);
            GameFX.Instance.Shake(0.12f);
            GameFX.Instance.BloomFlash(0.8f);
            AudioManager.Instance.PlayAbsorb(Combo);
            ui.OnScoreChanged(Score, Combo);

            if (Score % pointsPerLevel == 0) LevelUp();
        }
        else if (Player.IsInvulnerable)
        {
            // Wrong color but still flashing from the last hit: it just breaks
            GameFX.Instance.Burst(p, Palette.Glow(shard.Color, 2f), 10, 4f);
            AudioManager.Instance.PlayShatter();
        }
        else
        {
            // Wrong color: lose a life
            Lives--;
            Combo = 0;
            Player.TakeHit();
            GameFX.Instance.HitPulse();
            GameFX.Instance.Burst(p, Palette.Glow(shard.Color, 4f), 40, 9f);
            GameFX.Instance.Burst(Player.transform.position, new Color(4f, 4f, 4f), 20, 6f);
            AudioManager.Instance.PlayHit();
            ui.OnLivesChanged(Lives);

            if (Lives <= 0) GameOver();
        }

        Destroy(shard.gameObject);
    }

    void LevelUp()
    {
        Level++;
        spawnInterval = Mathf.Max(minSpawnInterval, spawnInterval * spawnIntervalMultiplier);
        shardSpeed = Mathf.Min(maxShardSpeed, shardSpeed + speedIncrease);

        ui.OnLevelChanged(Level);
        ui.ShowBanner("LEVEL " + Level, Color.white, 1.2f);
        GameFX.Instance.Ring(Player.transform.position, new Color(4f, 4f, 4f), 48, 12f);
        GameFX.Instance.BloomFlash(1.5f);
        AudioManager.Instance.PlayLevelUp();
    }

    void GameOver()
    {
        CurrentState = State.GameOver;
        Player.InputEnabled = false;

        bool newBest = Score > HighScore;
        if (newBest)
        {
            HighScore = Score;
            PlayerPrefs.SetInt("HighScore", HighScore);
            PlayerPrefs.Save();
        }

        StartCoroutine(GameOverRoutine(newBest));
    }

    IEnumerator GameOverRoutine(bool newBest)
    {
        // Explode the CORE in slow motion
        Vector3 p = Player.transform.position;
        GameFX.Instance.Burst(p, Palette.Glow(Player.CurrentColor, 5f), 120, 14f);
        GameFX.Instance.Ring(p, new Color(5f, 5f, 5f), 64, 16f);
        GameFX.Instance.Shake(1f);
        Player.SetVisible(false);
        AudioManager.Instance.PlayGameOver();
        AudioManager.Instance.SetMusicDucked(true);

        Time.timeScale = 0.25f;
        yield return new WaitForSecondsRealtime(1.2f);
        Time.timeScale = 1f;

        // Break every SHARD still flying
        foreach (Shard s in FindObjectsByType<Shard>())
        {
            GameFX.Instance.Burst(s.transform.position, Palette.Glow(s.Color, 3f), 8, 4f);
            Destroy(s.gameObject);
        }

        ui.ShowGameOver(Score, HighScore, newBest);
    }

    // ---------- Pause and scene buttons ----------

    public void Pause()
    {
        stateBeforePause = CurrentState;
        CurrentState = State.Paused;
        Time.timeScale = 0f;          // freezes movement, spawning and the countdown
        AudioListener.pause = true;   // pauses every sound; they resume where they left off
        Player.InputEnabled = false;  // no moving or switching color while paused
        ui.ShowPause(true);
    }

    public void Resume()
    {
        if (CurrentState != State.Paused) return;
        CurrentState = stateBeforePause;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Player.InputEnabled = true;
        ui.ShowPause(false);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene("Game");
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene("MainMenu");
    }

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // ---------- Demo mode ----------
    // With -autoplay (or while recording with -capture) a bot plays instead of the keyboard.

    void ReadCommandLine()
    {
        bool autoplay = FrameCapture.Active;
        foreach (string arg in System.Environment.GetCommandLineArgs())
        {
            if (arg == "-autoplay") autoplay = true;
        }
        if (autoplay) Player.autoPilot = new AutoPilot(Player);
    }
}
