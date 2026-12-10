using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

public static class ScoringSceneSetup
{
    [MenuItem("Sprite Flight/Preview score layout in UI Builder")]
    public static void Preview()
    {
        AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI Toolkit/UILayout.uxml"));
    }

    [MenuItem("Sprite Flight/Set up survival score and HUD")]
    public static void Prepare()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Stop Play mode first.");
        EditorSceneManager.OpenScene("Assets/Scenes/MyGame.unity");
        AssetDatabase.Refresh();
        const string path="Assets/UI Toolkit/ScorePanelSettings.asset";
        var panel=AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
        if(panel==null) { panel=ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(panel,path); }
        panel.scaleMode=PanelScaleMode.ScaleWithScreenSize;
        panel.referenceResolution=new Vector2Int(1280,720);
        panel.screenMatchMode=PanelScreenMatchMode.MatchWidthOrHeight;
        panel.match=.5f;
        panel.themeStyleSheet=AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/UI Toolkit/ScoreTheme.tss");
        EditorUtility.SetDirty(panel);
        var ui=GameObject.Find("GameUI") ?? new GameObject("GameUI");
        var document=ui.GetComponent<UIDocument>() ?? ui.AddComponent<UIDocument>();
        document.panelSettings=panel;
        document.visualTreeAsset=AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI Toolkit/UILayout.uxml");
        var manager=GameObject.Find("Game Manager") ?? new GameObject("Game Manager");
        var script=manager.GetComponent<GameManager>() ?? manager.AddComponent<GameManager>();
        var serialized=new SerializedObject(script);
        serialized.FindProperty("uiDocument").objectReferenceValue=document;
        serialized.FindProperty("scoreMultiplier").floatValue=10f;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Selection.activeGameObject=manager;
        Debug.Log("SURVIVAL_SCORING_READY");
    }
}
