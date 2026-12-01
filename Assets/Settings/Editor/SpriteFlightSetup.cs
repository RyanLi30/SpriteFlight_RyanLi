using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class SpriteFlightSetup
{
    const string ScenePath = "Assets/Scenes/MyGame.unity";
    const string ShapePath = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/";

    [MenuItem("Sprite Flight/Set up assignment scene")]
    public static void Create()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0, 0, -10);
        var camera = cameraObject.GetComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 7.5f;
        camera.aspect = 16f / 9f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.07f, 0.12f, 0.2f);
        cameraObject.AddComponent<UniversalAdditionalCameraData>().SetRenderer(0);

        var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null) throw new Exception("Universal 2D shader missing");
        const string materialPath = "Assets/Settings/SpriteUnlit.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, materialPath);
        }
        var hex = AssetDatabase.LoadAssetAtPath<Sprite>(ShapePath + "HexagonFlatTop.png");
        var square = AssetDatabase.LoadAssetAtPath<Sprite>(ShapePath + "Square.png");
        if (hex == null || square == null) throw new Exception("Built-in 2D sprites missing");
        SpriteObject("Obstacle", hex, material, Vector3.zero, Vector2.one, new Color(1f, 0.72f, 0.22f), null);
        var borders = new GameObject("Borders").transform;
        const float halfWidth = 7.5f * 16f / 9f, thickness = .3f;
        var color = new Color(.66f, .85f, .97f);
        SpriteObject("Border_Bottom", square, material, new Vector3(0, -7.5f + thickness / 2, 0), new Vector2(halfWidth * 2, thickness), color, borders);
        SpriteObject("Border_Top", square, material, new Vector3(0, 7.5f - thickness / 2, 0), new Vector2(halfWidth * 2, thickness), color, borders);
        SpriteObject("Border_Left", square, material, new Vector3(-halfWidth + thickness / 2, 0, 0), new Vector2(thickness, 15), color, borders);
        SpriteObject("Border_Right", square, material, new Vector3(halfWidth - thickness / 2, 0, 0), new Vector2(thickness, 15), color, borders);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/SampleScene.unity") != null)
            AssetDatabase.DeleteAsset("Assets/Scenes/SampleScene.unity");
        PlayerSettings.productName = "Sprite Flight_RyanLi";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;
        EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
        AssetDatabase.SaveAssets();
        SceneView.lastActiveSceneView?.LookAt(Vector3.zero, Quaternion.identity, 8.5f, true);

        Validate();
        Directory.CreateDirectory("Evidence");
        var target = new RenderTexture(1280, 720, 24);
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        texture.Apply();
        File.WriteAllBytes("Evidence/MyGame.png", texture.EncodeToPNG());
        camera.targetTexture = null;
        RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(target);
        UnityEngine.Object.DestroyImmediate(texture);
        Debug.Log("SPRITE_FLIGHT_SETUP_PASS");
    }

    static void SpriteObject(string name, Sprite sprite, Material material, Vector3 position, Vector2 size, Color color, Transform parent)
    {
        var go = new GameObject(name, typeof(SpriteRenderer));
        go.transform.SetParent(parent);
        go.transform.position = position;
        go.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1);
        var renderer = go.GetComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = material;
        renderer.color = color;
    }

    public static void Validate()
    {
        var scene = SceneManager.GetActiveScene();
        Require(scene.path == ScenePath, "MyGame scene saved");
        var camera = Camera.main;
        Require(camera != null && camera.orthographic && Mathf.Approximately(camera.orthographicSize, 7.5f), "Orthographic camera size 7.5");
        Require(camera.clearFlags == CameraClearFlags.SolidColor, "Solid background");
        var obstacle = GameObject.Find("Obstacle");
        Require(obstacle != null && obstacle.transform.position == Vector3.zero && AssetDatabase.GetAssetPath(obstacle.GetComponent<SpriteRenderer>().sprite).EndsWith("HexagonFlatTop.png"), "Flat-top hexagon centered at origin");
        var borders = GameObject.Find("Borders");
        Require(borders != null && borders.transform.childCount == 4, "Four grouped borders");
        foreach (var name in new[] { "Bottom", "Top", "Left", "Right" })
            Require(borders.transform.Find("Border_" + name)?.GetComponent<SpriteRenderer>() != null, "Border_" + name);
        Require(UnityEngine.Object.FindObjectsByType<SpriteRenderer>().Length == 5, "Five 2D sprites");
        Require(AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/SampleScene.unity") == null, "Unused sample scene removed");
        Debug.Log("SPRITE_FLIGHT_VALIDATION_PASS");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        Debug.Log("PASS: " + message);
    }
}
