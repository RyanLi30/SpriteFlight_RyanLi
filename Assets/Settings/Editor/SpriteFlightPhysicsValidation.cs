using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SpriteFlightPhysicsValidation
{
    static readonly StringBuilder report = new StringBuilder();
    static Rigidbody2D[] bodies;
    static Vector2[] starts;
    static float[] previousY;
    static bool[] fell, bounced;
    static Rigidbody2D subject;
    static PhysicsMaterial2D bouncy;
    static int stage, wall;
    static float stageStart;
    static bool sawBounce, oldEnabled;
    static EnterPlayModeOptions oldOptions;
    static double timeout;

    [MenuItem("Sprite Flight/Validate flying obstacle physics")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Stop Play mode first.");
        report.Clear();
        stage = 0;
        wall = 0;
        EditorSceneManager.OpenScene(SpriteFlightPhysicsSetup.ScenePath);
        var group = GameObject.Find("Obstacles");
        Check(group != null && group.transform.childCount == 4, "Four obstacles grouped under Obstacles");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SpriteFlightPhysicsSetup.PrefabPath);
        Check(prefab != null, "Reusable Obstacle prefab saved in Assets/Prefabs");
        foreach (Transform obstacle in group.transform)
        {
            Check(PrefabUtility.GetCorrespondingObjectFromSource(obstacle.gameObject) == prefab, obstacle.name + " links to the shared prefab");
            var body = obstacle.GetComponent<Rigidbody2D>();
            Check(body != null && body.bodyType == RigidbodyType2D.Dynamic && body.gravityScale == 1, obstacle.name + " has normal dynamic 2D gravity");
            Check(obstacle.GetComponent<PolygonCollider2D>()?.pathCount > 0, obstacle.name + " has a fitted polygon collider");
            Check(obstacle.GetComponent<ObstacleController>() != null, obstacle.name + " has ObstacleController");
        }
        var borders = GameObject.Find("Borders");
        foreach (Transform border in borders.transform)
            Check(border.GetComponent<BoxCollider2D>() != null && !border.GetComponent<BoxCollider2D>().isTrigger, border.name + " has a solid BoxCollider2D");
        bouncy = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(SpriteFlightPhysicsSetup.MaterialPath);
        Check(bouncy != null && bouncy.bounciness == 1f && bouncy.friction == 0f, "Bouncy material uses bounce 1 and friction 0");
        Check(prefab.GetComponent<PolygonCollider2D>().sharedMaterial == bouncy, "Prefab collider uses the shared physics material");
        string script = File.ReadAllText("Assets/Scripts/ObstacleController.cs");
        string header = script.Split(new[] { "using UnityEngine;" }, StringSplitOptions.None)[0];
        Check(header.Contains("Ryan Li") && header.Contains("December 1, 2026") && header.Contains("purpose") && header.Contains("attached"), "Script header includes purpose, target, author, and date before using UnityEngine");
        oldEnabled = EditorSettings.enterPlayModeOptionsEnabled;
        oldOptions = EditorSettings.enterPlayModeOptions;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        timeout = EditorApplication.timeSinceStartup + 90;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > timeout) throw new Exception("Play-mode validation timed out.");
            if (!EditorApplication.isPlaying || EditorApplication.isPaused) return;
            if (stage == 0)
            {
                bodies = GameObject.Find("Obstacles").GetComponentsInChildren<Rigidbody2D>();
                starts = bodies.Select(b => b.position).ToArray();
                previousY = new float[bodies.Length];
                fell = new bool[bodies.Length];
                bounced = new bool[bodies.Length];
                stageStart = Time.time;
                stage = 1;
            }
            float elapsed = Time.time - stageStart;
            if (stage == 1)
            {
                for (int i = 0; i < bodies.Length; i++)
                {
                    var body = bodies[i];
                    fell[i] |= body.position.y < starts[i].y - .3f && body.linearVelocity.y < -1;
                    bounced[i] |= previousY[i] < -1 && body.linearVelocity.y > 1;
                    previousY[i] = body.linearVelocity.y;
                    var bounds = body.GetComponent<PolygonCollider2D>().bounds;
                    if (bounds.min.x < -13.4f || bounds.max.x > 13.4f || bounds.min.y < -7.55f || bounds.max.y > 7.55f)
                        throw new Exception(body.name + " escaped a border.");
                }
                if (elapsed < 5) return;
                for (int i = 0; i < bodies.Length; i++)
                {
                    Check(fell[i], bodies[i].name + " falls under gravity in Play mode");
                    Check(bounced[i], bodies[i].name + " rebounds in Play mode");
                }
                Check(true, "All four independent bodies remain inside the borders for five seconds");
                SpriteFlightPhysicsSetup.Capture("Evidence/PhysicsPlayMode.png");
                subject = bodies[0];
                foreach (var body in bodies.Skip(1)) body.simulated = false;
                ResetSubject(new Vector2(0, 3), Vector2.zero, 1);
                subject.GetComponent<PolygonCollider2D>().sharedMaterial = null;
                Next(2);
            }
            else if (stage == 2 && elapsed > 1.8f)
            {
                Check(Mathf.Abs(subject.linearVelocity.y) < .3f && subject.position.y < -6, "Without material, the obstacle lands and stops");
                subject.GetComponent<PolygonCollider2D>().sharedMaterial = bouncy;
                ResetSubject(new Vector2(0, 3), Vector2.zero, 1);
                sawBounce = false;
                Next(3);
            }
            else if (stage == 3)
            {
                sawBounce |= subject.linearVelocity.y > 2;
                if (elapsed < 1.8f) return;
                Check(sawBounce, "With material, the same drop rebounds instead of stopping");
                ResetSubject(new Vector2(0, 2), new Vector2(2, -2), 0);
                Next(4);
            }
            else if (stage == 4 && elapsed > .5f)
            {
                Check(Mathf.Abs(subject.linearVelocity.y + 2) < .05f && subject.position.y < 1.5f, "Zero gravity preserves existing downward motion without accelerating it");
                StartWall();
            }
            else if (stage == 5 && elapsed > .45f)
            {
                bool passed = wall == 0 ? subject.linearVelocity.x < -2 : wall == 1 ? subject.linearVelocity.x > 2 : wall == 2 ? subject.linearVelocity.y < -2 : subject.linearVelocity.y > 2;
                Check(passed, "Rebounds from " + new[] { "right", "left", "top", "bottom" }[wall] + " boundary without passing through");
                if (++wall < 4) StartWall(); else Finish(true);
            }
        }
        catch (Exception error)
        {
            report.AppendLine("FAIL: " + error.Message);
            Debug.LogException(error);
            Finish(false);
        }
    }

    static void ResetSubject(Vector2 position, Vector2 velocity, float gravity)
    {
        subject.position = position;
        subject.rotation = 0;
        subject.constraints = RigidbodyConstraints2D.FreezeRotation;
        subject.linearVelocity = velocity;
        subject.angularVelocity = 0;
        subject.gravityScale = gravity;
        subject.WakeUp();
    }
    static void StartWall()
    {
        var positions = new[] { new Vector2(11, 0), new Vector2(-11, 0), new Vector2(0, 5), new Vector2(0, -5) };
        var velocities = new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down };
        ResetSubject(positions[wall], velocities[wall] * 10, 0);
        Next(5);
    }
    static void Next(int next) { stage = next; stageStart = Time.time; }
    static void Check(bool passed, string description)
    {
        if (!passed) throw new Exception(description);
        report.AppendLine("PASS: " + description);
    }
    static void Finish(bool success)
    {
        EditorApplication.update -= Tick;
        Directory.CreateDirectory("Evidence");
        report.AppendLine(success ? "RESULT: PASS" : "RESULT: FAIL");
        File.WriteAllText("Evidence/PhysicsValidation.txt", report.ToString());
        Debug.Log(report.ToString());
        EditorApplication.isPlaying = false;
        EditorApplication.delayCall += Restore;
    }
    static void Restore()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Restore; return; }
        EditorSettings.enterPlayModeOptionsEnabled = oldEnabled;
        EditorSettings.enterPlayModeOptions = oldOptions;
    }
}
