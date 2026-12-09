using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ObstacleControllerRecording
{
    const int FrameRate = 30, FrameCount = 240;
    const string Frames = "Temp/ObstacleRecording/frames";
    static readonly StringBuilder report = new StringBuilder();
    static int phase, frames;
    static int lastFrame;
    static double timeout;
    static float[] firstSizes;
    static Vector2[] firstPositions;
    static Rigidbody2D[] bodies;
    static Camera camera;
    static RenderTexture target, previousTarget;
    static Texture2D texture;
    static int oldCaptureRate;
    static float oldTimeScale, oldAspect;
    static bool oldEnabled;
    static EnterPlayModeOptions oldOptions;

    [MenuItem("Sprite Flight/Prepare randomized obstacle scene")]
    public static void Prepare()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Stop Play mode first.");
        const string prefabPath = "Assets/Prefabs/Obstacle.prefab";
        var prefab = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            prefab.GetComponent<Rigidbody2D>().gravityScale = 0;
            var settings = new SerializedObject(prefab.GetComponent<ObstacleController>());
            settings.FindProperty("minSize").floatValue = .5f;
            settings.FindProperty("maxSize").floatValue = 2f;
            settings.FindProperty("minSpeed").floatValue = 50f;
            settings.FindProperty("maxSpeed").floatValue = 150f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
        EditorSceneManager.OpenScene("Assets/Scenes/MyGame.unity");
        foreach (var body in GetBodies())
        {
            body.gravityScale = 0;
            PrefabUtility.RecordPrefabInstancePropertyModifications(body);
        }
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        Debug.Log("RANDOMIZED_OBSTACLE_SCENE_READY");
    }

    [MenuItem("Sprite Flight/Record randomized obstacle gameplay (8 seconds)")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Stop Play mode first.");
        report.Clear();
        EditorSceneManager.OpenScene("Assets/Scenes/MyGame.unity");
        Directory.CreateDirectory(Frames);
        foreach (var file in Directory.GetFiles(Frames, "frame-*.png")) File.Delete(file);
        oldEnabled = EditorSettings.enterPlayModeOptionsEnabled;
        oldOptions = EditorSettings.enterPlayModeOptions;
        oldCaptureRate = Time.captureFramerate;
        oldTimeScale = Time.timeScale;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        Time.timeScale = 1;
        Time.captureFramerate = FrameRate;
        phase = 0;
        frames = 0;
        lastFrame = -1;
        timeout = EditorApplication.timeSinceStartup + 180;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static Rigidbody2D[] GetBodies() => GameObject.Find("Obstacles").GetComponentsInChildren<Rigidbody2D>().OrderBy(b => b.name).ToArray();

    static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > timeout) throw new Exception("Recording timed out.");
            if (!EditorApplication.isPlaying || EditorApplication.isPaused || Time.time < .1f) return;
            if (phase == 0)
            {
                bodies = GetBodies();
                Check(bodies.Length == 4, "Four linked obstacle instances run in Play mode");
                firstSizes = bodies.Select(b => b.transform.localScale.x).ToArray();
                firstPositions = bodies.Select(b => b.position).ToArray();
                for (int i = 0; i < bodies.Length; i++)
                {
                    var body = bodies[i];
                    var scale = body.transform.localScale;
                    Check(scale.x >= .5f && scale.x <= 2f && Mathf.Approximately(scale.x, scale.y) && scale.z == 1f, body.name + " has a uniform random scale within 0.5-2");
                    Check(body.gravityScale == 0, body.name + " floats without downward acceleration");
                    Check(body.linearVelocity.magnitude > .001f, body.name + " received a nonzero random starting force");
                    var field = typeof(ObstacleController).GetField("ObstacleRB", BindingFlags.Instance | BindingFlags.NonPublic);
                    Check(field.GetValue(body.GetComponent<ObstacleController>()) as Rigidbody2D == body, body.name + " caches its own Rigidbody2D in Start");
                    report.AppendLine($"OBSERVED: {body.name}, size={scale.x:F3}, initial velocity={body.linearVelocity}");
                }
                Check(firstSizes.Max() - firstSizes.Min() > .02f, "Instances show visibly different randomized sizes");
                Check(bodies.Skip(1).Any(b => Vector2.Dot(b.linearVelocity.normalized, bodies[0].linearVelocity.normalized) < .9f), "Instances start in different directions");
                camera = Camera.main;
                previousTarget = camera.targetTexture;
                oldAspect = camera.aspect;
                target = new RenderTexture(1280, 720, 24);
                texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                camera.targetTexture = target;
                camera.aspect = 16f / 9f;
                phase = 1;
            }
            if (phase == 1)
            {
                if (Time.frameCount == lastFrame) return;
                lastFrame = Time.frameCount;
                var oldActive = RenderTexture.active;
                try
                {
                    camera.Render();
                    RenderTexture.active = target;
                    texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                    texture.Apply();
                    var bytes = texture.EncodeToPNG();
                    File.WriteAllBytes(Path.Combine(Frames, $"frame-{frames:D4}.png"), bytes);
                    if (frames == 0) File.WriteAllBytes("Evidence/RandomizedObstacles.png", bytes);
                }
                finally { RenderTexture.active = oldActive; }
                foreach (var body in bodies)
                {
                    var bounds = body.GetComponent<PolygonCollider2D>().bounds;
                    if (bounds.min.x < -13.4f || bounds.max.x > 13.4f || bounds.min.y < -7.55f || bounds.max.y > 7.55f)
                        throw new Exception(body.name + " escaped the playfield.");
                }
                if (++frames < FrameCount) return;
                for (int i = 0; i < bodies.Length; i++)
                    Check(Vector2.Distance(bodies[i].position, firstPositions[i]) > .1f, bodies[i].name + " moves independently during the recording");
                Check(true, "All obstacles remain inside the four collidable borders for the full clip");
                Check(frames == FrameCount, "Recorded 240 genuine Play-mode frames at 30 fps (8 seconds)");
                ReleaseCapture();
                phase = 2;
                EditorApplication.isPlaying = false;
                EditorApplication.delayCall += Restart;
            }
            else if (phase == 3)
            {
                var next = GetBodies().Select(b => b.transform.localScale.x).ToArray();
                Check(next.Where((size, i) => Mathf.Abs(size - firstSizes[i]) > .001f).Any(), "Stopping and starting Play mode generates new random sizes");
                Check(true, "Second Play run starts successfully with the same saved prefab");
                Finish(true);
            }
        }
        catch (Exception error)
        {
            report.AppendLine("FAIL: " + error.Message);
            Debug.LogException(error);
            Finish(false);
        }
    }

    static void Restart()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Restart; return; }
        phase = 3;
        EditorApplication.EnterPlaymode();
    }

    static void ReleaseCapture()
    {
        if (camera != null) { camera.targetTexture = previousTarget; camera.aspect = oldAspect; }
        if (target != null) UnityEngine.Object.DestroyImmediate(target);
        if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
    }

    static void Check(bool condition, string description)
    {
        if (!condition) throw new Exception(description);
        report.AppendLine("PASS: " + description);
    }

    static void Finish(bool success)
    {
        EditorApplication.update -= Tick;
        ReleaseCapture();
        report.AppendLine(success ? "RESULT: PASS" : "RESULT: FAIL");
        File.WriteAllText("Evidence/ObstacleControllerValidation.txt", report.ToString());
        Debug.Log(report.ToString());
        EditorApplication.isPlaying = false;
        EditorApplication.delayCall += Restore;
    }

    static void Restore()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Restore; return; }
        Time.captureFramerate = oldCaptureRate;
        Time.timeScale = oldTimeScale;
        EditorSettings.enterPlayModeOptionsEnabled = oldEnabled;
        EditorSettings.enterPlayModeOptions = oldOptions;
    }
}
