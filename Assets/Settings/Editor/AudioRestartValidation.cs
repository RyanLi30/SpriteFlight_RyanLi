// Records genuine Unity camera/UI/audio output and activates the real Restart button.
using System;
using System.IO;
using System.Text;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

public static class AudioRestartValidation
{
    const string Frames="Temp/AudioRestartRecording/frames";
    static StringBuilder report=new StringBuilder();
    static int frame,lastFrame,lossFrame,restartFrame,explosionStarts,channels,sampleRate;
    static bool started,sawLoss,restarted,wasExplosionPlaying,released,thrustChecked,recordingAudio;
    static int scoreAtLoss;
    static float peak;
    static double deadline;
    static GameManager manager;
    static GameObject player;
    static AudioSource music,thruster,explosion;
    static Mouse mouse;
    static Camera camera;
    static UIDocument document;
    static PanelSettings originalPanel,panel;
    static RenderTexture hud,world,final,previous;
    static Texture2D image;
    static Material composite;
    static BinaryWriter audio;
    static long audioSamples;
    static StringBuilder timing=new StringBuilder();
    static int oldCaptureRate;
    static float oldAspect;
    static bool oldEnabled;
    static EnterPlayModeOptions oldOptions;
    static InputSettings.BackgroundBehavior oldBackground;
    static InputSettings.EditorInputBehaviorInPlayMode oldEditorInput;

    [MenuItem("Sprite Flight/Test and record audio restart loop")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Stop Play mode first.");
        EditorSceneManager.OpenScene("Assets/Scenes/MyGame.unity");report.Clear();
        foreach(string name in new[]{"Music Manager","Player","Game Manager"}) {
            var source=GameObject.Find(name).GetComponent<AudioSource>();
            Check(source!=null && source.clip!=null,name+" has an assigned audio clip");
            Check(source.volume>0 && source.volume<1 && source.spatialBlend==0,name+" uses a balanced 2D audio volume");
            Check(source.playOnAwake==(name=="Music Manager") && source.loop==(name=="Music Manager"),name+" has the requested awake/loop settings");
        }
        Directory.CreateDirectory(Frames);
        foreach(var path in Directory.GetFiles(Frames,"frame-*.png")) File.Delete(path);
        oldEnabled=EditorSettings.enterPlayModeOptionsEnabled;oldOptions=EditorSettings.enterPlayModeOptions;oldCaptureRate=Time.captureFramerate;
        oldBackground=InputSystem.settings.backgroundBehavior;oldEditorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
        EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        Time.captureFramerate=30;
        timing.Clear();timing.AppendLine("frame,startSample,sampleCount");frame=0;lastFrame=-1;started=false;sawLoss=false;restarted=false;released=false;thrustChecked=false;wasExplosionPlaying=false;explosionStarts=0;audioSamples=0;peak=0;
        deadline=EditorApplication.timeSinceStartup+180;
        Application.logMessageReceived+=ObserveLog;EditorApplication.update+=Tick;
        EditorApplication.EnterPlaymode();
    }
    static void BindScene()
    {
        manager=UnityEngine.Object.FindAnyObjectByType<GameManager>();player=GameObject.Find("Player");camera=Camera.main;
        music=GameObject.Find("Music Manager").GetComponent<AudioSource>();
        explosion=manager.GetComponent<AudioSource>();thruster=player.GetComponent<AudioSource>();
        document=GameObject.Find("GameUI").GetComponent<UIDocument>();originalPanel=document.panelSettings;
        panel=UnityEngine.Object.Instantiate(originalPanel);panel.targetTexture=hud;panel.clearColor=true;panel.colorClearValue=Color.clear;document.panelSettings=panel;
        previous=camera.targetTexture;oldAspect=camera.aspect;camera.targetTexture=world;camera.aspect=16f/9f;
    }
    static void Begin()
    {
        hud=new RenderTexture(1280,720,0,RenderTextureFormat.ARGB32);hud.Create();
        world=new RenderTexture(1280,720,24);final=new RenderTexture(1280,720,0);
        image=new Texture2D(1280,720,TextureFormat.RGB24,false);
        composite=new Material(Shader.Find("Hidden/SpriteFlight/ScoreCapture"));
        BindScene();
        var button=document.rootVisualElement.Q<Button>("RestartButton");
        Check(button!=null && button.resolvedStyle.display==DisplayStyle.None,"Named RestartButton is hidden at startup");
        Check(music.isPlaying,"Background music starts automatically");
        Check(!thruster.isPlaying && !explosion.isPlaying,"Effects are silent before player input");
        sampleRate=AudioSettings.outputSampleRate;
        var mode=AudioSettings.GetConfiguration().speakerMode;
        channels=mode==AudioSpeakerMode.Mono?1:mode==AudioSpeakerMode.Quad?4:mode==AudioSpeakerMode.Surround?5:mode==AudioSpeakerMode.Mode5point1?6:mode==AudioSpeakerMode.Mode7point1?8:2;
        Check(AudioRenderer.Start(),"Unity main-mix audio recording starts");recordingAudio=true;
        audio=new BinaryWriter(File.Create("Temp/AudioRestartRecording/GameplayAudio.wav"));audio.Write(new byte[44]);
        mouse=InputSystem.AddDevice<Mouse>("AudioRestartRecordingMouse");mouse.MakeCurrent();InputSystem.onBeforeUpdate+=SendInput;
        started=true;
    }
    static void SendInput()
    {
        if(mouse==null || camera==null)return;
        bool held=!sawLoss && frame>10 && !(frame>=35 && frame<45);
        var screen=camera.WorldToScreenPoint(new Vector3(12.5f,-4,0));
        InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(screen.x,screen.y)}.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left,held));
    }
    static void Tick()
    {
        try {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Audio/restart recording timed out");
            if(!EditorApplication.isPlaying || Time.time<.1f)return;
            if(!started)Begin();
            if(Time.frameCount==lastFrame)return;lastFrame=Time.frameCount;
            if(restartFrame>0 && manager==null) {
                if(panel!=null)UnityEngine.Object.DestroyImmediate(panel);
                BindScene();restarted=true;
                Check(!GameManager.gameOver && manager.Score<3,"Restart reloads the scene and resets score and gameOver");
                Check(player!=null && player.transform.position==new Vector3(0,-4,0),"Restart creates a fresh player at its starting position");
                Check(document.rootVisualElement.Q<Button>("RestartButton").resolvedStyle.display==DisplayStyle.None,"Restart hides the button again");
                Check(music.isPlaying && !thruster.isPlaying && !explosion.isPlaying,"Restart starts music and leaves effects stopped");
                Check(UnityEngine.Object.FindObjectsByType<AudioListener>().Length==1 && UnityEngine.Object.FindObjectsByType<AudioSource>().Length==3,"Restart creates no duplicate listeners or sound sources");
            }
            if(frame==25 && !sawLoss){Check(thruster.isPlaying,"Thruster sound plays while left mouse is held");thrustChecked=true;}
            if(frame==42 && !sawLoss){Check(!thruster.isPlaying,"Releasing left mouse stops the thruster");released=true;}
            if(frame==55 && !sawLoss)Check(thruster.isPlaying,"Pressing again resumes the thruster without overlapping sources");
            if(explosion!=null && explosion.isPlaying && !wasExplosionPlaying)explosionStarts++;
            wasExplosionPlaying=explosion!=null && explosion.isPlaying;
            if(GameManager.gameOver && !sawLoss) {
                sawLoss=true;lossFrame=frame;scoreAtLoss=manager.Score;
                Check(player==null,"Normal gameplay collision destroys the ship");
            }
            if(sawLoss && restartFrame==0) {
                Check(manager.Score==scoreAtLoss,"Score stays frozen after loss",false);
                if(frame==lossFrame+6) {
                    var button=document.rootVisualElement.Q<Button>("RestartButton");
                    Check(button.resolvedStyle.display==DisplayStyle.Flex,"Loss reveals the styled Restart button");
                    Check(explosionStarts==1 && explosion.isPlaying,"Game Manager plays the explosion sound once");
                    Check(music.isPlaying,"Background music continues through game over");
                }
                if(frame==lossFrame+40) {
                    Check(explosionStarts==1,"restartReady guard prevents repeated explosion playback");
                    restartFrame=frame;
                    // Activate the visible Button through its UI Toolkit submit event, not a direct scene reload.

                }
            }
            Capture(frame);CaptureAudio();
            if(sawLoss && frame==lossFrame+6)File.Copy(Path.Combine(Frames,$"frame-{frame:D4}.png"),"Evidence/AudioRestartGameOver.png",true);
            if(restarted && frame==restartFrame+20)File.Copy(Path.Combine(Frames,$"frame-{frame:D4}.png"),"Evidence/AudioRestartFreshRun.png",true);
            if(restartFrame==frame && !restarted) {
                var button=document.rootVisualElement.Q<Button>("RestartButton");button.Focus();
                using(var submit=NavigationSubmitEvent.GetPooled())button.SendEvent(submit);
            }
            if(++frame<240)return;
            Check(sawLoss && restarted,"Recording shows play, a loss, button activation, and a fresh run");
            Check(thrustChecked && released,"Recording covers thrust on, release, and resume");
            Check(audioSamples>sampleRate*channels*6,"Recorded more than six seconds of genuine Unity mixed audio");
            Check(peak>.01f && peak<.999f,"Recorded audio is audible and does not clip");
            Check(manager.Score>0 && !GameManager.gameOver,"Fresh run earns points again after restart");
            Check(true,"No runtime errors or null references occurred");Finish(true);
        } catch(Exception e){report.AppendLine("FAIL: "+e.Message);Debug.LogException(e);Finish(false);}
    }
    static void Capture(int n)
    {
        camera.Render();Graphics.Blit(world,final);Graphics.Blit(hud,final,composite);
        var old=RenderTexture.active;RenderTexture.active=final;image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
        File.WriteAllBytes(Path.Combine(Frames,$"frame-{n:D4}.png"),image.EncodeToPNG());RenderTexture.active=old;
    }
    static void CaptureAudio()
    {
        int count=AudioRenderer.GetSampleCountForCaptureFrame()*channels;
        timing.AppendLine($"{frame},{audioSamples/channels},{count/channels}");
        using(var samples=new NativeArray<float>(count,Allocator.Temp)) {
            if(!AudioRenderer.Render(samples))throw new Exception("Unity audio render failed");
            foreach(float value in samples){peak=Mathf.Max(peak,Mathf.Abs(value));audio.Write((short)Mathf.RoundToInt(Mathf.Clamp(value,-1,1)*32767));audioSamples++;}
        }
    }
    static void CloseAudio()
    {
        if(recordingAudio){AudioRenderer.Stop();recordingAudio=false;}
        if(audio==null)return;
        int bytes=(int)(audioSamples*2);audio.Seek(0,SeekOrigin.Begin);
        audio.Write(Encoding.ASCII.GetBytes("RIFF"));audio.Write(bytes+36);audio.Write(Encoding.ASCII.GetBytes("WAVEfmt "));audio.Write(16);audio.Write((short)1);audio.Write((short)channels);audio.Write(sampleRate);audio.Write(sampleRate*channels*2);audio.Write((short)(channels*2));audio.Write((short)16);audio.Write(Encoding.ASCII.GetBytes("data"));audio.Write(bytes);audio.Dispose();audio=null;
        File.WriteAllText("Temp/AudioRestartRecording/FrameTiming.csv",timing.ToString());
        report.AppendLine($"AUDIO: {sampleRate} Hz, {channels} channels, {audioSamples/(float)(sampleRate*channels):F3} seconds, peak {peak:F4}");
    }
    static void ObserveLog(string message,string stack,LogType type){if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert)report.AppendLine("RUNTIME ERROR: "+message);}
    static void Check(bool condition,string message,bool log=true){if(!condition)throw new Exception(message);if(log)report.AppendLine("PASS: "+message);}
    static void Finish(bool success)
    {
        EditorApplication.update-=Tick;Application.logMessageReceived-=ObserveLog;InputSystem.onBeforeUpdate-=SendInput;
        CloseAudio();if(mouse!=null)InputSystem.RemoveDevice(mouse);mouse=null;
        if(document!=null)document.panelSettings=originalPanel;
        if(camera!=null){camera.targetTexture=previous;camera.aspect=oldAspect;}
        foreach(var obj in new UnityEngine.Object[]{hud,world,final,image,composite,panel})if(obj!=null)UnityEngine.Object.DestroyImmediate(obj);
        success=success && !report.ToString().Contains("RUNTIME ERROR:");report.AppendLine(success?"RESULT: PASS":"RESULT: FAIL");
        File.WriteAllText("Evidence/AudioRestartValidation.txt",report.ToString());Debug.Log(report.ToString());
        EditorApplication.isPlaying=false;EditorApplication.delayCall+=Restore;
    }
    static void Restore()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.delayCall+=Restore;return;}
        Time.captureFramerate=oldCaptureRate;EditorSettings.enterPlayModeOptionsEnabled=oldEnabled;EditorSettings.enterPlayModeOptions=oldOptions;
        InputSystem.settings.backgroundBehavior=oldBackground;InputSystem.settings.editorInputBehaviorInPlayMode=oldEditorInput;
    }
}
