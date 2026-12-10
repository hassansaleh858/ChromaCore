using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The title screen: Play, How to Play, Settings and Quit,
// with the arena and drifting SHARDS animating behind it.
public class MainMenu : MonoBehaviour
{
    GameObject mainPanel;
    GameObject howToPanel;
    GameObject settingsPanel;
    Button playButton;
    Button howToBack;
    Button settingsBack;
    Text title;
    Text fullscreenLabel;

    Arena arena;
    Transform demoCore;
    Material demoMaterial;
    Light demoLight;
    float spawnTimer;
    float colorTimer;
    ChromaColor demoColor = ChromaColor.Red;

    void Awake()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        AudioManager.Ensure().SetMusicDucked(false);
    }

    void Start()
    {
        GameFX.Create(Camera.main, true);
        arena = Arena.Build();
        BuildDemoCore();
        BuildUI();
        ShowPanel(mainPanel, playButton);
    }

    // ---------- Background ----------

    void BuildDemoCore()
    {
        GameObject go = GameAssets.GlowPrimitive(PrimitiveType.Cube, "DemoCore", Color.white, null);
        go.transform.position = new Vector3(0f, 0.6f, -1.5f);
        go.transform.localScale = Vector3.one * 1.3f;
        demoCore = go.transform;
        demoMaterial = go.GetComponent<MeshRenderer>().sharedMaterial;

        GameObject l = new GameObject("DemoLight");
        l.transform.position = new Vector3(0f, 1.6f, -1.5f);
        demoLight = l.AddComponent<Light>();
        demoLight.type = LightType.Point;
        demoLight.range = 9f;
        demoLight.intensity = 8f;
        SetDemoColor(demoColor);
    }

    void SetDemoColor(ChromaColor c)
    {
        demoColor = c;
        GameAssets.SetGlow(demoMaterial, Palette.Glow(c, 2.4f));
        demoLight.color = Palette.Get(c);
        arena.SetTint(Palette.Get(c));
        if (GameFX.Instance != null) GameFX.Instance.Ring(demoCore.position, Palette.Glow(c, 3f), 30, 7f);
    }

    void Update()
    {
        demoCore.Rotate(20f * Time.deltaTime, 60f * Time.deltaTime, 0f);

        // Switch the demo cube's color every so often
        colorTimer += Time.deltaTime;
        if (colorTimer > 1.6f)
        {
            colorTimer = 0f;
            SetDemoColor(Palette.Next(demoColor));
        }

        // SHARDS drifting across the arena (no collisions on the menu)
        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            spawnTimer = Random.Range(0.4f, 0.9f);
            Vector3 start = Arena.RandomEdgePoint();
            Vector3 target = new Vector3(Random.Range(-6f, 6f), 0f, Random.Range(-6f, 6f));
            Shard.Spawn(Palette.RandomColor(), start, target, Random.Range(3f, 5f), Arena.HalfSize + 3f, false);
        }

        AnimateTitle();

        // When recording the gameplay video, show the menu briefly, then start a round.
        demoTimer += Time.deltaTime;
        if ((FrameCapture.Active || autoplay) && demoTimer > 3f) SceneManager.LoadScene("Game");
    }

    float demoTimer;
    bool autoplay = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-autoplay") >= 0;

    // Each letter of the title cycles through the three colors.
    void AnimateTitle()
    {
        const string word = "CHROMA CORE";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (int i = 0; i < word.Length; i++)
        {
            if (word[i] == ' ') { sb.Append(' '); continue; }
            float t = Time.time * 1.5f - i * 0.18f;
            int a = Mathf.FloorToInt(t) % 3;
            if (a < 0) a += 3;
            Color c = Color.Lerp(Palette.Get((ChromaColor)a), Palette.Get(Palette.Next((ChromaColor)a)), t - Mathf.Floor(t));
            c = Color.Lerp(c, Color.white, 0.25f);
            sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(c)).Append('>').Append(word[i]).Append("</color>");
        }
        title.text = sb.ToString();
    }

    // ---------- UI ----------

    void BuildUI()
    {
        Canvas canvas = UIKit.CreateCanvas("MenuCanvas", 0);
        Transform root = canvas.transform;

        // Dark gradient behind the menu so text reads over the arena
        Image shade = UIKit.Panel(root, new Color(0.01f, 0.01f, 0.04f, 0.45f));
        shade.raycastTarget = false;

        title = UIKit.Label(root, "CHROMA CORE", 170, new Vector2(0.5f, 0.5f), new Vector2(0f, 320f), new Vector2(1600f, 220f), TextAnchor.MiddleCenter, Color.white);
        title.fontStyle = FontStyle.Bold;
        UIKit.AddGlow(title, Color.white, 4f);
        UIKit.Label(root, "Match the color. Dodge the rest.", 40, new Vector2(0.5f, 0.5f), new Vector2(0f, 190f), new Vector2(1200f, 60f), TextAnchor.MiddleCenter, UIKit.DimText);

        mainPanel = MakeGroup(root, "Main");
        howToPanel = MakeGroup(root, "HowTo");
        settingsPanel = MakeGroup(root, "Settings");

        // Main buttons
        Vector2 size = new Vector2(440f, 80f);
        playButton = UIKit.Button(mainPanel.transform, "PLAY", new Vector2(0f, 40f), size, () => SceneManager.LoadScene("Game"));
        UIKit.Button(mainPanel.transform, "HOW TO PLAY", new Vector2(0f, -60f), size, () => ShowPanel(howToPanel, howToBack));
        UIKit.Button(mainPanel.transform, "SETTINGS", new Vector2(0f, -160f), size, () => ShowPanel(settingsPanel, settingsBack));
        UIKit.Button(mainPanel.transform, "QUIT", new Vector2(0f, -260f), size, Quit);
        int best = PlayerPrefs.GetInt("HighScore", 0);
        UIKit.Label(mainPanel.transform, "BEST SCORE  " + best, 32, new Vector2(0.5f, 0.5f), new Vector2(0f, -360f), new Vector2(800f, 50f), TextAnchor.MiddleCenter, UIKit.DimText);

        // How to play
        UIKit.Box(howToPanel.transform, UIKit.PanelColor, new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(1100f, 520f));
        string[] lines =
        {
            "<b>WASD / ARROWS</b>   move the CORE",
            "<b>SPACE</b>   switch color:  <color=#FF2A3A>RED</color>  >  <color=#3A70FF>BLUE</color>  >  <color=#2AFF50>GREEN</color>",
            "Touch a SHARD of <b>your color</b> to absorb it:  +1 point",
            "Touch a SHARD of a <b>different color</b>:  lose a life",
            "You have <b>3 lives</b>. Every 10 points the SHARDS come faster.",
            "<b>ESC</b>   pause"
        };
        for (int i = 0; i < lines.Length; i++)
        {
            UIKit.Label(howToPanel.transform, lines[i], 34, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f - i * 62f), new Vector2(1000f, 50f), TextAnchor.MiddleCenter, UIKit.TextColor);
        }
        howToBack = UIKit.Button(howToPanel.transform, "BACK", new Vector2(0f, -380f), size, () => ShowPanel(mainPanel, playButton));

        // Settings
        UIKit.Box(settingsPanel.transform, UIKit.PanelColor, new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(900f, 440f));
        AudioManager audio = AudioManager.Instance;
        UIKit.Slider(settingsPanel.transform, "VOLUME", new Vector2(0f, 90f), audio.MasterVolume, audio.SetMasterVolume);
        UIKit.Slider(settingsPanel.transform, "MUSIC", new Vector2(0f, 10f), audio.MusicVolume, audio.SetMusicVolume);
        Button fs = UIKit.Button(settingsPanel.transform, "", new Vector2(0f, -80f), new Vector2(560f, 70f), ToggleFullscreen);
        fullscreenLabel = fs.GetComponentInChildren<Text>();
        UpdateFullscreenLabel(Screen.fullScreen);
        UIKit.Button(settingsPanel.transform, "RESET BEST SCORE", new Vector2(0f, -170f), new Vector2(560f, 70f), ResetBest);
        settingsBack = UIKit.Button(settingsPanel.transform, "BACK", new Vector2(0f, -380f), size, () => ShowPanel(mainPanel, playButton));
    }

    GameObject MakeGroup(Transform parent, string name)
    {
        GameObject g = new GameObject(name);
        UIKit.Stretch(g, parent);
        return g;
    }

    void ShowPanel(GameObject panel, Button select)
    {
        mainPanel.SetActive(panel == mainPanel);
        howToPanel.SetActive(panel == howToPanel);
        settingsPanel.SetActive(panel == settingsPanel);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(select.gameObject);
    }

    void ToggleFullscreen()
    {
        bool full = !Screen.fullScreen;
        Screen.fullScreenMode = full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        if (!full) Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
        UpdateFullscreenLabel(full);
    }

    void UpdateFullscreenLabel(bool full)
    {
        fullscreenLabel.text = "FULLSCREEN:  " + (full ? "ON" : "OFF");
    }

    void ResetBest()
    {
        PlayerPrefs.SetInt("HighScore", 0);
        PlayerPrefs.Save();
        SceneManager.LoadScene("MainMenu");
    }

    void Quit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
