using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AudioRestartSetup
{
    [MenuItem("Sprite Flight/Set up audio and restart")]
    public static void Prepare()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Stop Play mode first.");
        EditorSceneManager.OpenScene("Assets/Scenes/MyGame.unity");
        AssetDatabase.Refresh();
        var music=GameObject.Find("Music Manager") ?? new GameObject("Music Manager");
        SetAudio(music,"Assets/Audio/BackgroundMusic.ogg",true,true,.22f);
        SetAudio(GameObject.Find("Player"),"Assets/Audio/Thruster.ogg",false,false,.35f);
        SetAudio(GameObject.Find("Game Manager"),"Assets/Audio/Explosion.ogg",false,false,.65f);
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Selection.activeGameObject=GameObject.Find("Game Manager");
        Debug.Log("AUDIO_RESTART_READY");
    }
    static void SetAudio(GameObject target,string path,bool awake,bool loop,float volume)
    {
        var source=target.GetComponent<AudioSource>();
        if(source==null) source=target.AddComponent<AudioSource>();
        source.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if(source.clip==null) throw new Exception("Missing audio clip "+path);
        source.playOnAwake=awake;source.loop=loop;source.volume=volume;source.spatialBlend=0;
    }
}
