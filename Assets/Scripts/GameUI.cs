using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Everything on screen during a round: score, lives, level, current color,
// banners, the pause menu and the game over screen.
public class GameUI : MonoBehaviour
{
    GameManager game;

    Text scoreText;
    Text bestText;
    Text levelText;
    Text comboText;
    Image[] lifeIcons;
    Image[] colorSlots;
    Text banner;
    Image hitFlash;

    GameObject pausePanel;
    GameObject gameOverPanel;
    Text finalScoreText;
    Text finalBestText;
    Text newBestText;
    Button resumeButton;
    Button playAgainButton;

    float bannerTimer;
    float bannerDuration;
    float scorePunch;
    float flashAlpha;

    public static GameUI Create(GameManager game)
    {
        GameObject go = new GameObject("GameUI");
        GameUI ui = go.AddComponent<GameUI>();
        ui.game = game;
        ui.Build();
        return ui;
    }

    void Build()
    {
        Canvas canvas = UIKit.CreateCanvas("HUD", 0);
        canvas.transform.SetParent(transform);
        Transform root = canvas.transform;

        // Red screen flash when hit
        hitFlash = UIKit.Panel(root, new Color(1f, 0.1f, 0.2f, 0f));
        hitFlash.raycastTarget = false;

        // Score, top left
        scoreText = UIKit.Label(root, "0", 84, new Vector2(0f, 1f), new Vector2(190f, -80f), new Vector2(300f, 100f), TextAnchor.MiddleLeft, UIKit.TextColor);
        scoreText.fontStyle = FontStyle.Bold;
        UIKit.AddGlow(scoreText, Color.white, 2f);
        UIKit.Label(root, "SCORE", 26, new Vector2(0f, 1f), new Vector2(190f, -20f), new Vector2(300f, 40f), TextAnchor.MiddleLeft, UIKit.DimText);
        bestText = UIKit.Label(root, "BEST " + game.HighScore, 26, new Vector2(0f, 1f), new Vector2(190f, -140f), new Vector2(300f, 40f), TextAnchor.MiddleLeft, UIKit.DimText);
        comboText = UIKit.Label(root, "", 30, new Vector2(0f, 1f), new Vector2(190f, -180f), new Vector2(300f, 40f), TextAnchor.MiddleLeft, UIKit.TextColor);

        // Level, top middle
        levelText = UIKit.Label(root, "LEVEL 1", 40, new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(400f, 60f), TextAnchor.MiddleCenter, UIKit.TextColor);
        levelText.fontStyle = FontStyle.Bold;

        // Lives, top right
        UIKit.Label(root, "LIVES", 26, new Vector2(1f, 1f), new Vector2(-150f, -20f), new Vector2(240f, 40f), TextAnchor.MiddleRight, UIKit.DimText);
        lifeIcons = new Image[game.startingLives];
        for (int i = 0; i < lifeIcons.Length; i++)
        {
            lifeIcons[i] = UIKit.Box(root, Color.white, new Vector2(1f, 1f), new Vector2(-70f - i * 62f, -75f), new Vector2(44f, 44f));
            lifeIcons[i].transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        // Current color, bottom middle: three slots, the active one is big and bright
        colorSlots = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            colorSlots[i] = UIKit.Box(root, Palette.Get((ChromaColor)i), new Vector2(0.5f, 0f), new Vector2((i - 1) * 90f, 95f), new Vector2(56f, 56f));
        }
        UIKit.Label(root, "SPACE  switch color        ESC  pause", 24, new Vector2(0.5f, 0f), new Vector2(0f, 35f), new Vector2(900f, 40f), TextAnchor.MiddleCenter, UIKit.DimText);

        // Center banner for countdown and level ups
        banner = UIKit.Label(root, "", 150, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1200f, 200f), TextAnchor.MiddleCenter, Color.white);
        banner.fontStyle = FontStyle.Bold;
        UIKit.AddGlow(banner, Color.white, 4f);

        BuildPauseMenu();
        BuildGameOverScreen();

        OnColorChanged(game.Player.CurrentColor);
        OnLivesChanged(game.startingLives);
    }

    void BuildPauseMenu()
    {
        Canvas canvas = UIKit.CreateCanvas("PauseMenu", 10);
        canvas.transform.SetParent(transform);
        pausePanel = canvas.gameObject;
        Transform root = UIKit.Panel(canvas.transform, UIKit.PanelColor).transform;

        Text title = UIKit.Label(root, "PAUSED", 120, new Vector2(0.5f, 0.5f), new Vector2(0f, 260f), new Vector2(900f, 160f), TextAnchor.MiddleCenter, UIKit.TextColor);
        title.fontStyle = FontStyle.Bold;
        UIKit.AddGlow(title, Color.white, 3f);

        Vector2 size = new Vector2(440f, 80f);
        resumeButton = UIKit.Button(root, "RESUME", new Vector2(0f, 80f), size, game.Resume);
        UIKit.Button(root, "RESTART", new Vector2(0f, -20f), size, game.Restart);
        UIKit.Button(root, "MAIN MENU", new Vector2(0f, -120f), size, game.GoToMainMenu);
        UIKit.Button(root, "QUIT GAME", new Vector2(0f, -220f), size, game.QuitGame);

        pausePanel.SetActive(false);
    }

    void BuildGameOverScreen()
    {
        Canvas canvas = UIKit.CreateCanvas("GameOver", 20);
        canvas.transform.SetParent(transform);
        gameOverPanel = canvas.gameObject;
        Transform root = UIKit.Panel(canvas.transform, UIKit.PanelColor).transform;

        Text title = UIKit.Label(root, "GAME OVER", 130, new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1200f, 170f), TextAnchor.MiddleCenter, new Color(1f, 0.35f, 0.45f));
        title.fontStyle = FontStyle.Bold;
        UIKit.AddGlow(title, new Color(1f, 0.2f, 0.3f), 4f);

        finalScoreText = UIKit.Label(root, "", 64, new Vector2(0.5f, 0.5f), new Vector2(0f, 160f), new Vector2(900f, 90f), TextAnchor.MiddleCenter, UIKit.TextColor);
        finalBestText = UIKit.Label(root, "", 36, new Vector2(0.5f, 0.5f), new Vector2(0f, 95f), new Vector2(900f, 60f), TextAnchor.MiddleCenter, UIKit.DimText);
        newBestText = UIKit.Label(root, "NEW BEST!", 44, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(900f, 60f), TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.3f));
        newBestText.fontStyle = FontStyle.Bold;

        Vector2 size = new Vector2(440f, 80f);
        playAgainButton = UIKit.Button(root, "PLAY AGAIN", new Vector2(0f, -70f), size, game.Restart);
        UIKit.Button(root, "MAIN MENU", new Vector2(0f, -170f), size, game.GoToMainMenu);
        UIKit.Button(root, "QUIT GAME", new Vector2(0f, -270f), size, game.QuitGame);

        gameOverPanel.SetActive(false);
    }

    void Update()
    {
        // Banner fades and shrinks
        if (bannerTimer > 0f)
        {
            bannerTimer -= Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(bannerTimer / bannerDuration);
            Color c = banner.color;
            c.a = Mathf.Clamp01(t * 2f);
            banner.color = c;
            float s = Mathf.Lerp(1f, 1.3f, t * t);
            banner.transform.localScale = new Vector3(s, s, 1f);
        }
        else if (banner.text != "")
        {
            banner.text = "";
        }

        // Score punch
        scorePunch = Mathf.MoveTowards(scorePunch, 0f, Time.unscaledDeltaTime * 4f);
        float p = 1f + scorePunch * 0.3f;
        scoreText.transform.localScale = new Vector3(p, p, 1f);

        // Hit flash fade
        flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, Time.unscaledDeltaTime * 2f);
        Color f = hitFlash.color;
        f.a = flashAlpha;
        hitFlash.color = f;

        if (newBestText.gameObject.activeInHierarchy)
        {
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.06f;
            newBestText.transform.localScale = new Vector3(pulse, pulse, 1f);
        }
    }

    public void ShowBanner(string text, Color color, float duration)
    {
        banner.text = text;
        color.a = 1f;
        banner.color = color;
        bannerDuration = duration;
        bannerTimer = duration;
    }

    public void OnScoreChanged(int score, int combo)
    {
        scoreText.text = score.ToString();
        scorePunch = 1f;
        comboText.text = combo >= 3 ? "COMBO x" + combo : "";
        if (score > game.HighScore) bestText.text = "BEST " + score;
    }

    public void OnLivesChanged(int lives)
    {
        for (int i = 0; i < lifeIcons.Length; i++)
        {
            lifeIcons[i].color = i < lives ? new Color(1f, 0.3f, 0.4f) : new Color(1f, 1f, 1f, 0.12f);
        }
        if (lives < game.startingLives)
        {
            flashAlpha = 0.35f;
            comboText.text = "";
        }
    }

    public void OnLevelChanged(int level)
    {
        levelText.text = "LEVEL " + level;
    }

    public void OnColorChanged(ChromaColor color)
    {
        for (int i = 0; i < 3; i++)
        {
            bool active = (int)color == i;
            Color c = Palette.Get((ChromaColor)i);
            c.a = active ? 1f : 0.25f;
            colorSlots[i].color = c;
            float s = active ? 1.35f : 0.85f;
            colorSlots[i].transform.localScale = new Vector3(s, s, 1f);
        }
    }

    public void ShowPause(bool show)
    {
        pausePanel.SetActive(show);
        if (show) EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
    }

    public void ShowGameOver(int score, int best, bool newBest)
    {
        finalScoreText.text = "SCORE  " + score;
        finalBestText.text = "BEST  " + best;
        newBestText.gameObject.SetActive(newBest);
        gameOverPanel.SetActive(true);
        EventSystem.current.SetSelectedGameObject(playAgainButton.gameObject);
    }
}
