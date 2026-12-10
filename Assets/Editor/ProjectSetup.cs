using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Creates the materials, textures and scenes the game needs, and makes the Windows build.
// Menu: Chroma Core > Set Up Project   /   Chroma Core > Build Windows
public static class ProjectSetup
{
    const string ResourceFolder = "Assets/Resources";
    const string MaterialFolder = "Assets/Resources/Materials";
    const string TextureFolder = "Assets/Resources/Textures";
    const string SceneFolder = "Assets/Scenes";
    const string MenuScene = "Assets/Scenes/MainMenu.unity";
    const string GameScene = "Assets/Scenes/Game.unity";
    const string BuildPath = "Builds/Windows/ChromaCore.exe";

    [MenuItem("Chroma Core/Set Up Project")]
    public static void SetUp()
    {
        Directory.CreateDirectory(MaterialFolder);
        Directory.CreateDirectory(TextureFolder);
        Directory.CreateDirectory(SceneFolder);

        Texture2D soft = MakeTexture("SoftDot", 64, SoftDotPixel, TextureWrapMode.Clamp, true);
        Texture2D grid = MakeTexture("Grid", 128, GridPixel, TextureWrapMode.Repeat, false);
        Texture2D icon = MakeTexture("Icon", 256, IconPixel, TextureWrapMode.Clamp, true);

        CreateGlowMaterial();
        CreateParticleMaterial(soft);
        CreateFloorMaterial(grid);
        Material sky = CreateSkyboxMaterial();
        VolumeProfile post = CreatePostProfile();

        CreateScene(MenuScene, typeof(MainMenu), sky, post);
        CreateScene(GameScene, typeof(GameManager), sky, post);

        if (File.Exists("Assets/Scenes/SampleScene.unity")) AssetDatabase.DeleteAsset("Assets/Scenes/SampleScene.unity");

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuScene, true),
            new EditorBuildSettingsScene(GameScene, true)
        };

        PlayerSettings.productName = "Chroma Core";
        PlayerSettings.companyName = "Saleh";
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene(MenuScene);
        Debug.Log("[ProjectSetup] Done.");
    }

    [MenuItem("Chroma Core/Build Windows")]
    public static void BuildWindows()
    {
        SetUp();
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { MenuScene, GameScene },
            locationPathName = BuildPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log("[ProjectSetup] Build result: " + report.summary.result + ", size " + report.summary.totalSize);
    }

    // Used from the command line: Unity.exe -projectPath ... -executeMethod ProjectSetup.BuildFromCommandLine
    public static void BuildFromCommandLine()
    {
        int code = 0;
        try
        {
            SetUp();
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { MenuScene, GameScene },
                locationPathName = BuildPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[ProjectSetup] Build result: " + report.summary.result + ", size " + report.summary.totalSize);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) code = 2;
        }
        catch (System.Exception e)
        {
            Debug.LogError("[ProjectSetup] " + e);
            code = 1;
        }
        EditorApplication.Exit(code);
    }

    // ---------- Scenes ----------

    static void CreateScene(string path, System.Type controller, Material sky, VolumeProfile post)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        camGo.AddComponent<AudioListener>();
        UniversalAdditionalCameraData data = camGo.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.backgroundColor = new Color(0.01f, 0.01f, 0.025f);
        cam.fieldOfView = 38f;
        cam.farClipPlane = 120f;
        cam.allowHDR = true;
        cam.transform.position = new Vector3(0f, 32f, -9f);
        cam.transform.LookAt(new Vector3(0f, 0f, -1.2f));

        // Global post processing (bloom, vignette, color split...)
        GameObject volGo = new GameObject("Global Volume");
        Volume volume = volGo.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10;
        volume.sharedProfile = post;

        GameObject lightGo = new GameObject("Directional Light");
        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 0.35f;
        light.color = new Color(0.6f, 0.7f, 1f);
        light.shadows = LightShadows.None;
        lightGo.transform.rotation = Quaternion.Euler(55f, -30f, 0f);

        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.05f, 0.06f, 0.1f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.01f, 0.01f, 0.03f);
        RenderSettings.fogStartDistance = 26f;
        RenderSettings.fogEndDistance = 55f;

        new GameObject(controller.Name).AddComponent(controller);

        EditorSceneManager.SaveScene(scene, path);
    }

    // ---------- Post processing ----------

    static VolumeProfile CreatePostProfile()
    {
        string path = "Assets/Settings/GamePostProfile.asset";
        if (File.Exists(path)) AssetDatabase.DeleteAsset(path);

        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);

        Bloom bloom = profile.Add<Bloom>(true);
        bloom.intensity.value = 1.5f;
        bloom.threshold.value = 0.9f;
        bloom.scatter.value = 0.75f;
        bloom.highQualityFiltering.value = true;

        Vignette vignette = profile.Add<Vignette>(true);
        vignette.intensity.value = 0.4f;
        vignette.smoothness.value = 0.5f;

        ChromaticAberration chroma = profile.Add<ChromaticAberration>(true);
        chroma.intensity.value = 0.1f;

        LensDistortion lens = profile.Add<LensDistortion>(true);
        lens.intensity.value = 0f;

        ColorAdjustments color = profile.Add<ColorAdjustments>(true);
        color.contrast.value = 15f;
        color.saturation.value = 20f;

        FilmGrain grain = profile.Add<FilmGrain>(true);
        grain.intensity.value = 0.12f;

        // The effects have to be saved inside the profile asset
        foreach (VolumeComponent c in profile.components)
        {
            c.name = c.GetType().Name;
            AssetDatabase.AddObjectToAsset(c, profile);
        }
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    // ---------- Materials ----------

    static void SaveMaterial(Material m, string name)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
    }

    static void CreateGlowMaterial()
    {
        Material m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.SetColor("_BaseColor", Color.white);
        SaveMaterial(m, "Glow");
    }

    static void CreateParticleMaterial(Texture2D soft)
    {
        Material m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        m.SetTexture("_BaseMap", soft);
        m.SetColor("_BaseColor", Color.white);
        // Transparent, additive blending so overlapping sparks get brighter
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 2f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.One);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        SaveMaterial(m, "ParticleAdd");
    }

    static void CreateFloorMaterial(Texture2D grid)
    {
        Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetTexture("_BaseMap", grid);
        m.SetTextureScale("_BaseMap", new Vector2(18f, 18f));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", 0.8f);
        m.SetFloat("_Metallic", 0f);
        m.SetTexture("_EmissionMap", grid);
        m.SetColor("_EmissionColor", new Color(0.9f, 0.95f, 1.2f));
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        SaveMaterial(m, "Floor");
    }

    static Material CreateSkyboxMaterial()
    {
        Material m = new Material(Shader.Find("Skybox/Procedural"));
        m.SetColor("_SkyTint", new Color(0.12f, 0.1f, 0.3f));
        m.SetColor("_GroundColor", new Color(0.01f, 0.01f, 0.03f));
        m.SetFloat("_Exposure", 0.35f);
        m.SetFloat("_SunSize", 0f);
        m.SetFloat("_AtmosphereThickness", 0.6f);
        SaveMaterial(m, "NightSky");
        return m;
    }

    // ---------- Textures ----------

    delegate Color PixelFunc(float u, float v, int size, int x, int y);

    static Texture2D MakeTexture(string name, int size, PixelFunc pixel, TextureWrapMode wrap, bool alpha)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                tex.SetPixel(x, y, pixel((x + 0.5f) / size, (y + 0.5f) / size, size, x, y));
            }
        }
        tex.Apply();

        string path = TextureFolder + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = wrap;
        importer.alphaIsTransparency = alpha;
        importer.mipmapEnabled = true;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = 8;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // Round soft dot used by particles and trails.
    static Color SoftDotPixel(float u, float v, int size, int x, int y)
    {
        float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
        float a = Mathf.Clamp01(1f - d);
        a = a * a;
        return new Color(1f, 1f, 1f, a);
    }

    // One floor tile: dark with a thin line along two edges (tiles into a grid).
    static Color GridPixel(float u, float v, int size, int x, int y)
    {
        bool line = x < 2 || y < 2;
        bool dot = x < 4 && y < 4;
        if (dot) return new Color(0.5f, 0.6f, 1f);
        if (line) return new Color(0.2f, 0.26f, 0.5f);
        return new Color(0.035f, 0.04f, 0.08f);
    }

    // App icon: a blue square with a red and a green triangle.
    static Color IconPixel(float u, float v, int size, int x, int y)
    {
        Color bg = new Color(0.03f, 0.03f, 0.08f);
        Vector2 p = new Vector2(u, v);
        if (Mathf.Abs(p.x - 0.5f) < 0.17f && Mathf.Abs(p.y - 0.5f) < 0.17f) return new Color(0.3f, 0.65f, 1f);
        if (InTriangle(p, new Vector2(0.12f, 0.88f), new Vector2(0.32f, 0.88f), new Vector2(0.22f, 0.7f))) return new Color(1f, 0.25f, 0.35f);
        if (InTriangle(p, new Vector2(0.68f, 0.12f), new Vector2(0.88f, 0.12f), new Vector2(0.78f, 0.3f))) return new Color(0.3f, 1f, 0.5f);
        float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
        return edge < 0.03f ? new Color(0.5f, 0.6f, 1f) : bg;
    }

    static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Cross(p, a, b), d2 = Cross(p, b, c), d3 = Cross(p, c, a);
        bool neg = d1 < 0 || d2 < 0 || d3 < 0;
        bool pos = d1 > 0 || d2 > 0 || d3 > 0;
        return !(neg && pos);
    }

    static float Cross(Vector2 p, Vector2 a, Vector2 b)
    {
        return (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
    }
}
