using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SpriteFlightPhysicsSetup
{
    public const string ScenePath = "Assets/Scenes/MyGame.unity";
    public const string PrefabPath = "Assets/Prefabs/Obstacle.prefab";
    public const string MaterialPath = "Assets/Materials/PhysMat_Bouncy.physicsMaterial2D";

    [MenuItem("Sprite Flight/Apply flying obstacle prefab setup")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play mode before editing the scene.");
        EditorSceneManager.OpenScene(ScenePath);
        Directory.CreateDirectory("Assets/Materials");
        Directory.CreateDirectory("Assets/Prefabs");
        AssetDatabase.Refresh();
        var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(MaterialPath);
        if (material == null)
        {
            material = new PhysicsMaterial2D("PhysMat_Bouncy");
            AssetDatabase.CreateAsset(material, MaterialPath);
        }
        material.bounciness = 1f;
        material.friction = 0f;
        EditorUtility.SetDirty(material);

        var borders = GameObject.Find("Borders");
        if (borders == null || borders.transform.childCount != 4)
            throw new InvalidOperationException("Expected four existing borders.");
        foreach (Transform border in borders.transform)
        {
            var collider = border.GetComponent<BoxCollider2D>();
            if (collider == null) collider = border.gameObject.AddComponent<BoxCollider2D>();
            var sprite = border.GetComponent<SpriteRenderer>().sprite;
            collider.size = sprite.bounds.size;
            collider.offset = sprite.bounds.center;
            collider.isTrigger = false;
        }

        var group = GameObject.Find("Obstacles") ?? new GameObject("Obstacles");
        var original = GameObject.Find("Obstacle");
        if (original == null) throw new InvalidOperationException("Original Obstacle not found.");
        original.transform.SetParent(group.transform, true);
        var body = original.GetComponent<Rigidbody2D>();
        if (body == null) body = original.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 1f;
        body.mass = 1f;
        body.linearDamping = 0f;
        body.angularDamping = .05f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        var polygon = original.GetComponent<PolygonCollider2D>();
        if (polygon == null) polygon = original.AddComponent<PolygonCollider2D>();
        polygon.sharedMaterial = material;
        polygon.isTrigger = false;
        if (original.GetComponent<ObstacleController>() == null) original.AddComponent<ObstacleController>();

        PrefabUtility.SaveAsPrefabAssetAndConnect(original, PrefabPath, InteractionMode.AutomatedAction);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var positions = new[] { new Vector3(-7, 3, 0), new Vector3(6, 4, 0), new Vector3(9, 1, 0) };
        var angles = new[] { 20f, -25f, 45f };
        var sizes = new[] { .8f, 1.25f, .95f };
        for (int i = 0; i < positions.Length; i++)
        {
            string name = "Obstacle (" + (i + 1) + ")";
            var copy = group.transform.Find(name)?.gameObject;
            if (copy == null) copy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group.transform);
            copy.name = name;
            copy.transform.position = positions[i];
            copy.transform.rotation = Quaternion.Euler(0, 0, angles[i]);
            copy.transform.localScale = original.transform.localScale * sizes[i];
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Capture("Evidence/MyGame.png");
        Selection.activeGameObject = original;
        Debug.Log("FLYING_OBSTACLE_SETUP_PASS: 4 prefab instances; 4 borders; gravity 1; bounce 1; friction 0.");
    }

    public static void Capture(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var camera = Camera.main;
        float oldAspect = camera.aspect;
        var previousTarget = camera.targetTexture;
        var previousActive = RenderTexture.active;
        var target = new RenderTexture(1280, 720, 24);
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        try
        {
            camera.aspect = 16f / 9f;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = previousTarget;
            camera.aspect = oldAspect;
            RenderTexture.active = previousActive;
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(image);
        }
    }
}
