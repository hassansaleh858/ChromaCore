using UnityEngine;

// Records the game to PNG frames for making the gameplay GIF/video.
// Start the build with:  ChromaCore.exe -capture <folder> -frames 600
// It records the main menu for a few seconds, then a bot plays a round.
// Normal play never uses this.
public class FrameCapture : MonoBehaviour
{
    public static bool Active { get; private set; }

    string folder;
    int totalFrames = 600;
    int frame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void CheckCommandLine()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        string dir = null;
        int frames = 600;
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-capture") dir = args[i + 1];
            if (args[i] == "-frames") int.TryParse(args[i + 1], out frames);
        }
        if (dir == null) return;

        GameObject go = new GameObject("FrameCapture");
        DontDestroyOnLoad(go);
        FrameCapture capture = go.AddComponent<FrameCapture>();
        capture.folder = dir;
        capture.totalFrames = frames;
        System.IO.Directory.CreateDirectory(dir);
        Time.captureFramerate = 30; // game time runs at exactly 30 fps no matter how slow saving is
        Active = true;
    }

    void LateUpdate()
    {
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(folder, "frame_" + frame.ToString("D4") + ".png"));
        frame++;
        if (frame >= totalFrames) Application.Quit();
    }
}
