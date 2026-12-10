using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PlayerSceneSetup
{
    const string SpriteFolder = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/";
    [MenuItem("Sprite Flight/Set up player and explosion")]
    public static void Prepare()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Stop Play mode first.");
        EditorSceneManager.OpenScene("Assets/Scenes/MyGame.unity");
        Directory.CreateDirectory("Assets/Prefabs");
        Directory.CreateDirectory("Assets/Materials");
        AssetDatabase.Refresh();
        CreateExplosion();
        var old = GameObject.Find("Player");
        if (old != null) UnityEngine.Object.DestroyImmediate(old);
        var player = new GameObject("Player");
        player.transform.position = new Vector3(0, -4, 0);
        var body = player.AddComponent<Rigidbody2D>();
        body.gravityScale = 0;
        body.linearDamping = 0;
        body.angularDamping = 1;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        // Bright arrow-like ship, with a clear nose, cockpit and two rear fins.
        Shape(player, "Hull", "Triangle", Vector2.zero, new Vector2(1.0f, 1.5f), new Color(.12f,.85f,1f), 0);
        Shape(player, "LeftFin", "Triangle", new Vector2(-.43f,-.4f), new Vector2(.48f,.7f), new Color(.12f,.4f,.85f), 0);
        Shape(player, "RightFin", "Triangle", new Vector2(.43f,-.4f), new Vector2(.48f,.7f), new Color(.12f,.4f,.85f), 0);
        Shape(player, "Cockpit", "Capsule", new Vector2(0,-.05f), new Vector2(.25f,.5f), Color.white, 1);
        var controller = player.AddComponent<PlayerController>();
        var settings = new SerializedObject(controller);
        settings.FindProperty("explosionEffect").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ExplosionEffect.prefab");
        settings.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        SpriteFlightPhysicsSetup.Capture("Evidence/PlayerSetup.png");
        Selection.activeGameObject = player;
        Debug.Log("PLAYER_SCENE_READY");
    }
    static void Shape(GameObject parent, string name, string spriteName, Vector2 position, Vector2 size, Color color, int order)
    {
        var child = new GameObject(name);
        child.transform.SetParent(parent.transform, false);
        child.transform.localPosition = position;
        child.transform.localScale = new Vector3(size.x,size.y,1);
        var renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + spriteName + ".png");
        renderer.color = color;
        renderer.sortingOrder = order + 2;
        renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/SpriteUnlit.mat");
        child.AddComponent<PolygonCollider2D>();
    }
    static void CreateExplosion()
    {
        // Soft round particle texture generated locally for this custom burst.
        var texture = new Texture2D(32,32,TextureFormat.RGBA32,false);
        for (int y=0;y<32;y++) for(int x=0;x<32;x++)
        {
            float radius = Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(16,16))/16f;
            texture.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01((1-radius)*3)));
        }
        texture.Apply();
        File.WriteAllBytes("Assets/Materials/ExplosionParticle.png",texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset("Assets/Materials/ExplosionParticle.png");
        var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/Materials/ExplosionParticle.png");
        importer.alphaIsTransparency=true;
        importer.SaveAndReimport();
        const string materialPath="Assets/Materials/ExplosionParticles.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(material==null) {
            material=new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
            AssetDatabase.CreateAsset(material,materialPath);
        }
        material.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Materials/ExplosionParticle.png");
        EditorUtility.SetDirty(material);
        var effect = new GameObject("ExplosionEffect");
        var particles=effect.AddComponent<ParticleSystem>();
        particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=particles.main;
        main.duration=.15f; main.loop=false; main.playOnAwake=true;
        main.startLifetime=new ParticleSystem.MinMaxCurve(.6f,1.25f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(3f,9f);
        main.startSize=new ParticleSystem.MinMaxCurve(.08f,.25f);
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.gravityModifier=0;
        main.stopAction=ParticleSystemStopAction.Destroy;
        var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(.1f,.9f,1),.3f),new GradientColorKey(new Color(1,.42f,.1f),1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});
        main.startColor=Color.white;
        var colors=particles.colorOverLifetime; colors.enabled=true; colors.color=gradient;
        var sizes=particles.sizeOverLifetime; sizes.enabled=true; sizes.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,0));
        var emission=particles.emission; emission.rateOverTime=0; emission.SetBursts(new[]{new ParticleSystem.Burst(0,60)});
        var shape=particles.shape; shape.shapeType=ParticleSystemShapeType.Circle; shape.radius=.15f;
        var renderer=particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial=material; renderer.sortingOrder=10;
        PrefabUtility.SaveAsPrefabAsset(effect,"Assets/Prefabs/ExplosionEffect.prefab");
        UnityEngine.Object.DestroyImmediate(effect);
    }
}
