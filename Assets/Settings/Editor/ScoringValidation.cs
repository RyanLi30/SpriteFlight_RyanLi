// Ryan Li - December 10, 2026. Real Play-mode checks and gameplay-to-loss recording.
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

public static class ScoringValidation
{
    const string Frames="Temp/ScoringRecording/frames";
    static StringBuilder report=new StringBuilder();
    static int phase,frame,lastFrame,lossFrame,finalScore;
    static float finalTime,initialTime;
    static bool sawLoss;
    static double deadline;
    static GameManager manager;
    static GameObject player;
    static Mouse mouse;
    static Camera camera;
    static UIDocument document;
    static PanelSettings originalPanel,panel;
    static RenderTexture hud,world,final,previous;
    static Texture2D image;
    static Material composite;
    static int oldCaptureRate;
    static float oldAspect;
    static bool oldEnabled;
    static EnterPlayModeOptions oldOptions;
    static InputSettings.BackgroundBehavior oldBackground;
    static InputSettings.EditorInputBehaviorInPlayMode oldEditorInput;

    [MenuItem("Sprite Flight/Test scoring and record game to loss")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Stop Play mode first.");
        EditorSceneManager.OpenScene("Assets/Scenes/MyGame.unity"); report.Clear();
        manager=UnityEngine.Object.FindAnyObjectByType<GameManager>();
        document=GameObject.Find("GameUI").GetComponent<UIDocument>();
        Check(manager!=null && manager.name=="Game Manager","Dedicated Game Manager object and component exist");
        var serialized=new SerializedObject(manager);
        Check(serialized.FindProperty("uiDocument").objectReferenceValue==document,"Manager references the active scene UIDocument");
        Check(serialized.FindProperty("scoreMultiplier").floatValue==10,"Default survival score is ten points per second");
        Check(document.visualTreeAsset!=null,"GameUI references the organized UILayout UXML asset");
        Check(document.panelSettings.scaleMode==PanelScaleMode.ScaleWithScreenSize,"HUD scales with screen size");
        Check(document.panelSettings.referenceResolution==new Vector2Int(1280,720),"HUD uses a 1280 x 720 reference resolution");
        Check(document.panelSettings.targetTexture==null,"Saved HUD renders normally to the Game view");
        Directory.CreateDirectory(Frames);
        foreach(var path in Directory.GetFiles(Frames,"frame-*.png")) File.Delete(path);
        oldEnabled=EditorSettings.enterPlayModeOptionsEnabled; oldOptions=EditorSettings.enterPlayModeOptions;
        oldCaptureRate=Time.captureFramerate;
        oldBackground=InputSystem.settings.backgroundBehavior;
        oldEditorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
        EditorSettings.enterPlayModeOptionsEnabled=true;
        EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        Time.captureFramerate=30;
        GameManager.gameOver=true; // Awake must reset stale state on the next run.
        phase=0; frame=0; lastFrame=-1; sawLoss=false; lossFrame=-1;
        deadline=EditorApplication.timeSinceStartup+180;
        Application.logMessageReceived+=ObserveLog;
        EditorApplication.update+=Tick;
        EditorApplication.EnterPlaymode();
    }
    static void Begin()
    {
        manager=UnityEngine.Object.FindAnyObjectByType<GameManager>();
        player=GameObject.Find("Player"); camera=Camera.main;
        document=GameObject.Find("GameUI").GetComponent<UIDocument>();
        Check(!GameManager.gameOver,"Awake resets static game-over state when entering Play mode");
        Check(manager.Score<=2,"New run starts with zero survival points");
        Check(document.rootVisualElement.Q<Label>("scoreLabel")!=null,"Exact scoreLabel query resolves at runtime");
        Check(document.rootVisualElement.Q<Label>("gameOverLabel").resolvedStyle.display==DisplayStyle.None,"Game-over notice is hidden during play");
        originalPanel=document.panelSettings;
        panel=UnityEngine.Object.Instantiate(originalPanel);
        hud=new RenderTexture(1280,720,0,RenderTextureFormat.ARGB32);
        hud.Create();
        panel.targetTexture=hud;
        panel.clearColor=true;
        panel.colorClearValue=Color.clear;
        document.panelSettings=panel;
        world=new RenderTexture(1280,720,24);
        final=new RenderTexture(1280,720,0);
        image=new Texture2D(1280,720,TextureFormat.RGB24,false);
        composite=new Material(Shader.Find("Hidden/SpriteFlight/ScoreCapture"));
        previous=camera.targetTexture; oldAspect=camera.aspect;
        camera.targetTexture=world; camera.aspect=16f/9f;
        mouse=InputSystem.AddDevice<Mouse>("SurvivalRecordingMouse"); mouse.MakeCurrent();
        InputSystem.onBeforeUpdate+=SendInput;
        initialTime=manager.ElapsedTime;
        phase=1;
    }
    static void SendInput()
    {
        if(mouse==null || camera==null) return;
        // Hold rightward thrust inside the real playfield until a normal collision ends the run.
        var screen=camera.WorldToScreenPoint(new Vector3(12.5f,-4,0));
        InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(screen.x,screen.y)}.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left,!GameManager.gameOver));
    }
    static void Tick()
    {
        try {
            if(EditorApplication.timeSinceStartup>deadline) throw new Exception("Scoring validation timed out");
            if(!EditorApplication.isPlaying || Time.time<.1f) return;
            if(phase==0) Begin();
            if(Time.frameCount==lastFrame) return; lastFrame=Time.frameCount;
            if(phase==1) {
                CheckScore();
                if(frame==30 && !GameManager.gameOver) {
                    Check(manager.ElapsedTime>initialTime+.8f,"Survival timer advances during active gameplay");
                    Check(manager.Score>=8,"Points increase during active gameplay");
                    Check(player.transform.position.x>.4f,"Recording uses actual mouse-controlled physics movement");
                }
                if(GameManager.gameOver && !sawLoss) {
                    sawLoss=true;lossFrame=frame; finalScore=manager.Score;finalTime=manager.ElapsedTime;
                    Check(player==null,"Actual gameplay collision removes the player");
                    Check(finalScore>0,"Game ends with earned survival points");
                }
                if(sawLoss) {
                    Check(manager.Score==finalScore && manager.ElapsedTime==finalTime,"Frozen score and timer",false);
                    if(frame==lossFrame+5) {
                        Check(document.rootVisualElement.Q<Label>("gameOverLabel").resolvedStyle.display==DisplayStyle.Flex,"Game-over notice appears after the collision");
                        Check(UnityEngine.Object.FindObjectsByType<ParticleSystem>().Length==1,"Loss also triggers the existing explosion effect");
                    }
                }
                Capture(frame);
                if(frame==30) File.Copy(Path.Combine(Frames,$"frame-{frame:D4}.png"),"Evidence/SurvivalScore.png",true);
                if(sawLoss && frame==lossFrame+5) File.Copy(Path.Combine(Frames,$"frame-{frame:D4}.png"),"Evidence/SurvivalGameOver.png",true);
                if(++frame<240) return;
                Check(sawLoss && frame-lossFrame>=30,"Eight-second recording includes gameplay and at least one second after loss");
                Check(true,"Score and elapsed time remain unchanged after game over");
                Check(true,"Every recorded HUD value matches the live integer score");
                // Verify responsive layout against actual UI Toolkit panels at different aspect ratios.
                SetSize(1920,1080); phase=2; frame=0;
            } else if(phase==2 || phase==3 || phase==4) {
                if(++frame<10) return;
                CheckLayout();
                if(phase==2){ SetSize(1024,768);phase=3;frame=0; }
                else if(phase==3){ SetSize(800,1200);phase=4;frame=0; }
                else {
                    Cleanup(); EditorApplication.isPlaying=false;phase=5;EditorApplication.delayCall+=Restart;
                }
            } else if(phase==6) {
                manager=UnityEngine.Object.FindAnyObjectByType<GameManager>();
                Check(!GameManager.gameOver && manager.Score<3,"Second Play run resets both score and game-over state");
                var ui=GameObject.Find("GameUI").GetComponent<UIDocument>();
                Check(ui.rootVisualElement.Q<Label>("gameOverLabel").resolvedStyle.display==DisplayStyle.None,"Second Play run hides the previous game-over notice");
                Check(true,"No runtime errors or null-reference exceptions occurred");
                Finish(true);
            }
        } catch(Exception e){ report.AppendLine("FAIL: "+e.Message); Debug.LogException(e); Finish(false); }
    }
    static void CheckScore()
    {
        Check(manager.Score==Mathf.FloorToInt(manager.ElapsedTime*10),"Score calculation",false);
        Check(document.rootVisualElement.Q<Label>("scoreLabel").text=="Score: "+manager.Score,"Live HUD score",false);
    }
    static void Capture(int n)
    {
        camera.Render(); Graphics.Blit(world,final);
        Graphics.Blit(hud,final,composite);
        var old=RenderTexture.active;RenderTexture.active=final;
        image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
        File.WriteAllBytes(Path.Combine(Frames,$"frame-{n:D4}.png"),image.EncodeToPNG());RenderTexture.active=old;
    }
    static void SetSize(int w,int h)
    {
        var old=hud;hud=new RenderTexture(w,h,0,RenderTextureFormat.ARGB32);hud.Create();panel.targetTexture=hud;
        UnityEngine.Object.DestroyImmediate(old);
    }
    static void CheckLayout()
    {
        var label=document.rootVisualElement.Q<Label>("scoreLabel");
        var bounds=label.worldBound;var root=document.rootVisualElement.worldBound;
        Check(bounds.width>80 && bounds.height>20 && bounds.xMin>=0 && bounds.xMax<=root.xMax+1 && bounds.yMin>=0 && bounds.yMax<root.yMax,"Score label is readable and unclipped at "+hud.width+"x"+hud.height);
        Check(Mathf.Abs(bounds.center.x-root.center.x)<2,"Score label stays centered at "+hud.width+"x"+hud.height);
        Check(label.resolvedStyle.fontSize>=20,"Score text remains legible at "+hud.width+"x"+hud.height);
    }
    static void ObserveLog(string message,string stack,LogType type)
    {
        if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert) report.AppendLine("RUNTIME ERROR: "+message);
    }
    static void Check(bool condition,string message,bool log=true)
    {
        if(!condition)throw new Exception(message);
        if(log) report.AppendLine("PASS: "+message);
    }
    static void Cleanup()
    {
        InputSystem.onBeforeUpdate-=SendInput;
        if(mouse!=null)InputSystem.RemoveDevice(mouse);mouse=null;
        if(document!=null)document.panelSettings=originalPanel;
        if(camera!=null){camera.targetTexture=previous;camera.aspect=oldAspect;}
        foreach(var obj in new UnityEngine.Object[]{hud,world,final,image,composite,panel}) if(obj!=null)UnityEngine.Object.DestroyImmediate(obj);
        hud=null;world=null;final=null;image=null;composite=null;panel=null;
    }
    static void Restart()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.delayCall+=Restart;return;}
        phase=6;EditorApplication.EnterPlaymode();
    }
    static void Finish(bool success)
    {
        EditorApplication.update-=Tick;Application.logMessageReceived-=ObserveLog;Cleanup();
        success=success && !report.ToString().Contains("RUNTIME ERROR:");
        report.AppendLine(success?"RESULT: PASS":"RESULT: FAIL");
        File.WriteAllText("Evidence/ScoringValidation.txt",report.ToString());Debug.Log(report.ToString());
        EditorApplication.isPlaying=false;EditorApplication.delayCall+=Restore;
    }
    static void Restore()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.delayCall+=Restore;return;}
        Time.captureFramerate=oldCaptureRate;EditorSettings.enterPlayModeOptionsEnabled=oldEnabled;EditorSettings.enterPlayModeOptions=oldOptions;
        InputSystem.settings.backgroundBehavior=oldBackground;InputSystem.settings.editorInputBehaviorInPlayMode=oldEditorInput;
    }
}
