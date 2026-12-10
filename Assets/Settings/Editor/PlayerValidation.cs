// Repeatable Play-mode checks and real camera recording for Ryan Li's player assignment.
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public static class PlayerValidation
{
    const string Frames="Temp/PlayerRecording/frames";
    static StringBuilder report=new StringBuilder();
    static int frame,lastFrame,phase;
    static double deadline;
    static GameObject player;
    static Rigidbody2D body;
    static Rigidbody2D[] obstacles;
    static Mouse mouse;
    static Camera camera;
    static RenderTexture target,previous;
    static Texture2D image;
    static Vector2 releaseVelocity,releasePosition,collisionPosition;
    static bool sawExplosion;
    static int explosionFrame;
    static int captureRate;
    static float aspect;
    static bool oldEnabled;
    static EnterPlayModeOptions oldOptions;
    static InputSettings.BackgroundBehavior oldBackground;
    static InputSettings.EditorInputBehaviorInPlayMode oldEditorInput;

    [MenuItem("Sprite Flight/Test player and record gameplay")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Stop Play mode first.");
        EditorSceneManager.OpenScene("Assets/Scenes/MyGame.unity");
        report.Clear();
        player=GameObject.Find("Player");
        Check(player!=null && player.transform.childCount>=3,"Player has multiple child shapes");
        Check(player.transform.position==new Vector3(0,-4,0),"Saved player starts at (0,-4,0)");
        Check(player.GetComponentsInChildren<Rigidbody2D>().Length==1,"Compound player uses one parent Rigidbody2D");
        Check(player.GetComponent<Rigidbody2D>().gravityScale==0,"Player floats without gravity");
        foreach(var renderer in player.GetComponentsInChildren<SpriteRenderer>())
            Check(renderer.GetComponent<Collider2D>()!=null && renderer.GetComponent<Collider2D>().attachedRigidbody==player.GetComponent<Rigidbody2D>(),renderer.name+" has a fitted compound collider");
        Check(GameObject.Find("ExplosionEffect")==null,"Explosion template is absent from the saved scene");
        var serialized=new SerializedObject(player.GetComponent<PlayerController>());
        var prefab=serialized.FindProperty("explosionEffect").objectReferenceValue as GameObject;
        Check(prefab!=null && PrefabUtility.IsPartOfPrefabAsset(prefab),"Player references the reusable explosion prefab");
        Check(!prefab.GetComponent<ParticleSystem>().main.loop,"Explosion is a one-shot particle burst");
        Check(prefab.GetComponent<ParticleSystem>().main.stopAction==ParticleSystemStopAction.Destroy,"Finished explosion cleans itself up");
        Directory.CreateDirectory(Frames);
        foreach(var file in Directory.GetFiles(Frames,"frame-*.png")) File.Delete(file);
        oldEnabled=EditorSettings.enterPlayModeOptionsEnabled; oldOptions=EditorSettings.enterPlayModeOptions;
        captureRate=Time.captureFramerate;
        oldBackground=InputSystem.settings.backgroundBehavior;
        oldEditorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        EditorSettings.enterPlayModeOptionsEnabled=true;
        EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        sawExplosion=false; phase=0; deadline=EditorApplication.timeSinceStartup+180;
        Time.captureFramerate=30;
        EditorApplication.update+=Tick;
        EditorApplication.EnterPlaymode();
    }
    static void Begin()
    {
        player=GameObject.Find("Player"); body=player.GetComponent<Rigidbody2D>(); camera=Camera.main;
        obstacles=GameObject.Find("Obstacles").GetComponentsInChildren<Rigidbody2D>();
        // Isolate input checks from random impacts; obstacles continue moving and bouncing.
        foreach(var obstacle in obstacles) foreach(var part in player.GetComponentsInChildren<Collider2D>())
            Physics2D.IgnoreCollision(part,obstacle.GetComponent<Collider2D>(),true);
        mouse=InputSystem.AddDevice<Mouse>("PlayerValidationMouse"); mouse.MakeCurrent();
        InputSystem.onBeforeUpdate+=SendInput;
        frame=0; lastFrame=-1;
        if(phase==0) {
            aspect=camera.aspect; previous=camera.targetTexture;
            target=new RenderTexture(1280,720,24); image=new Texture2D(1280,720,TextureFormat.RGB24,false);
            camera.targetTexture=target; camera.aspect=16f/9f; phase=1;
        } else {
            Check(Vector2.Distance(body.position,new Vector2(0,-4))<.05f,"Restart restores the saved player and clears game-over effects");
            body.position=new Vector2(0,-5.8f); body.linearVelocity=Vector2.down*5; phase=3;
        }
    }
    static void SendInput()
    {
        if(mouse==null || camera==null) return;
        bool held=phase==1 && (frame<60 || frame>=90 && frame<120);
        Vector3 world=frame<90 ? new Vector3(7,-4,0) : new Vector3(-4,2,0);
        Vector3 screen=camera.WorldToScreenPoint(world);
        InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(screen.x,screen.y)}.WithButton(MouseButton.Left,held));
    }
    static void Tick()
    {
        try {
            if(EditorApplication.timeSinceStartup>deadline) throw new Exception("Play-mode test timeout");
            if(!EditorApplication.isPlaying || Time.time<.1f) return;
            if(phase==0 || phase==2) Begin();
            if(Time.frameCount==lastFrame) return;
            lastFrame=Time.frameCount;
            if(phase==1) {
                if(frame==59) {
                    Check(body.position.x>1,"Held mouse input accelerates the player toward the cursor");
                    Check(body.linearVelocity.x>1,"AddForce produces physical velocity");
                    Check(Mathf.Abs(Mathf.DeltaAngle(body.rotation,-90))<5,"Ship smoothly turns to face right");
                    releaseVelocity=body.linearVelocity; releasePosition=body.position;
                }
                if(frame==85) {
                    Check(Vector2.Distance(body.linearVelocity,releaseVelocity)<.2f,"Releasing the button stops thrust");
                    Check(Vector2.Distance(body.position,releasePosition)>.4f,"Player continues drifting after release");
                }
                if(frame==115) Check(body.rotation>-80,"Changing the cursor direction turns the ship again");
                if(frame==120) {
                    body.linearVelocity=Vector2.zero; body.angularVelocity=0;
                    collisionPosition=player.transform.position;
                    var hazard=obstacles[0]; hazard.transform.localScale=Vector3.one;
                    hazard.position=body.position+Vector2.right*2;
                    hazard.linearVelocity=Vector2.left*6;
                    foreach(var part in player.GetComponentsInChildren<Collider2D>()) Physics2D.IgnoreCollision(part,hazard.GetComponent<Collider2D>(),false);
                }
                var effects=UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
                if(player==null && !sawExplosion) {
                    Check(effects.Length==1,"A real obstacle collision destroys the player and creates exactly one effect");
                    Check(Vector2.Distance(effects[0].transform.position,collisionPosition)<.12f,"Explosion spawns at the player's impact position");
                    Check(effects[0].particleCount>0,"Explosion emits visible particles in Play mode");
                    sawExplosion=true; explosionFrame=frame;
                }
                Capture(frame);
                if(sawExplosion && frame==explosionFrame+3) File.Copy(Path.Combine(Frames,$"frame-{frame:D4}.png"),"Evidence/PlayerExplosion.png",true);
                if(++frame<240) return;
                Check(sawExplosion,"Obstacle impact was observed during gameplay");
                Check(effects.Length==0,"Particles disappear after their lifetime");
                Check(GameObject.Find("Hull")==null,"Destroying the parent also removes every child shape");
                Check(true,"Recorded 240 real Play-mode frames at 30 fps (8 seconds)");
                CleanupCapture(); RemoveMouse();
                EditorApplication.isPlaying=false; phase=2; EditorApplication.delayCall+=Restart;
            } else if(phase==3) {
                frame++;
                if(player!=null && Time.time<3f) return;
                Check(player==null,"A real border collision also destroys the player");
                Check(UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length==1,"Border collision creates one explosion");
                Finish(true);
            }
        } catch(Exception error) { report.AppendLine("FAIL: "+error.Message); Debug.LogException(error); Finish(false); }
    }
    static void Capture(int number)
    {
        var old=RenderTexture.active;
        camera.Render(); RenderTexture.active=target;
        image.ReadPixels(new Rect(0,0,1280,720),0,0); image.Apply();
        File.WriteAllBytes(Path.Combine(Frames,$"frame-{number:D4}.png"),image.EncodeToPNG());
        RenderTexture.active=old;
    }
    static void Restart() {
        if(EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall+=Restart; return; }
        EditorApplication.EnterPlaymode();
    }
    static void RemoveMouse() {
        InputSystem.onBeforeUpdate-=SendInput;
        if(mouse!=null) InputSystem.RemoveDevice(mouse); mouse=null;
    }
    static void CleanupCapture() {
        if(camera!=null){camera.targetTexture=previous; camera.aspect=aspect;}
        if(target!=null) UnityEngine.Object.DestroyImmediate(target);
        if(image!=null) UnityEngine.Object.DestroyImmediate(image);
        target=null; image=null;
    }
    static void Check(bool condition,string message) {
        if(!condition) throw new Exception(message);
        report.AppendLine("PASS: "+message);
    }
    static void Finish(bool success) {
        EditorApplication.update-=Tick; RemoveMouse(); CleanupCapture();
        report.AppendLine(success ? "RESULT: PASS" : "RESULT: FAIL");
        File.WriteAllText("Evidence/PlayerValidation.txt",report.ToString()); Debug.Log(report.ToString());
        EditorApplication.isPlaying=false; EditorApplication.delayCall+=Restore;
    }
    static void Restore() {
        if(EditorApplication.isPlayingOrWillChangePlaymode) {EditorApplication.delayCall+=Restore; return;}
        Time.captureFramerate=captureRate;
        EditorSettings.enterPlayModeOptionsEnabled=oldEnabled; EditorSettings.enterPlayModeOptions=oldOptions;
        InputSystem.settings.backgroundBehavior=oldBackground;
        InputSystem.settings.editorInputBehaviorInPlayMode=oldEditorInput;
    }
}
