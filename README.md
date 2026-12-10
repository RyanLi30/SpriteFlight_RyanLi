# Sprite Flight_RyanLi

Unity 6000.5.10f1 - Universal 2D

Open `Assets/Scenes/MyGame.unity` and press Play.

## Survival Scoring (3.1.5)

Survive to earn **10 points per second**. The score appears at the top of the screen as a whole number. A collision destroys the ship, shows **GAME OVER**, and freezes the final score. Stop and restart Play mode for a fresh run.

`Game Manager` runs `Assets/Scripts/GameManager.cs`. Separate methods connect the UI, count survival time with `Time.deltaTime`, calculate `Mathf.FloorToInt(elapsedTime * scoreMultiplier)`, and update the display. The multiplier is adjustable in the Inspector. `PlayerController` sets `GameManager.gameOver` at the instant of impact. `Awake()` clears the static flag and score for every new run, including when domain reload is disabled.

`GameUI` uses a real UI Toolkit `UIDocument`, connected to the manager in the saved scene. Its UI Builder layout, theme and Panel Settings are organized in `Assets/UI Toolkit`. The manager uses `rootVisualElement.Q<Label>("scoreLabel")` to update the label. Inline styles give the centered HUD bright text and a dark rounded background. Panel Settings use Scale With Screen Size at a 1280 x 720 reference resolution. The HUD ignores pointer picking so it does not block mouse steering.

**Submission video:** `Evidence/ScoringGameplay.mp4` shows an 8-second run through an actual loss, with the live score and frozen final value. The recorder sends left-mouse input through Unity's Input System and records actual camera and UI Toolkit panel renders. It changes no collision rules, obstacle positions or scoring values for the recording.

`Evidence/ScoringValidation.txt` records 33 passing checks: active scoring, exact integer HUD values, a normal gameplay collision, frozen timer/score after loss, game-over feedback, reset on a second run, and readable centered labels at 1920 x 1080, 1024 x 768 and 800 x 1200. `SurvivalScore.png` and `SurvivalGameOver.png` show the live HUD and the loss screen.

Use **Sprite Flight > Preview score layout in UI Builder** to edit the layout, or **Test scoring and record game to loss** to repeat the checks and record frames under `Temp/ScoringRecording/frames`. Temporary render targets used by the recorder are released afterward; the saved UI still renders normally to the Game view.

## Player, Steering and Game Over

Hold the **left mouse button** in the Game view to turn toward the cursor and apply thrust. Release it to coast. Avoid both the orange obstacles and the borders. Stop and restart Play mode to try again after a collision.

- The cyan ship starts at (0, -4, 0). Its hull, two fins and white cockpit are child sprites of `Player`.
- One parent Rigidbody2D has Gravity Scale 0. Each child has a fitted PolygonCollider2D.
- `PlayerController.cs` reads the Unity Input System in `Update()`. `FixedUpdate()` smoothly turns the Rigidbody2D and uses `AddForce`. Thrust Force and Turn Speed can be adjusted in the Inspector.
- `OnCollisionEnter2D()` creates one `ExplosionEffect` at the impact position, then destroys the player and its children. It responds to both obstacles and borders.
- The custom particle prefab emits 60 soft round sparks, changes from white to cyan to orange, shrinks and fades, and destroys itself when finished. The saved scene has no explosion template.
- The controller includes a name/date/purpose header and separate methods for input, movement and collision.

`Evidence/PlayerSetup.png` shows the saved scene. `Evidence/PlayerExplosion.png` shows the impact effect. `Evidence/PlayerGameplay.mp4` is an 8-second, 1280 x 720, 30 fps recording of the Unity Play-mode camera.

`Evidence/PlayerValidation.txt` records 28 passing checks, including held/released mouse input, turning, drift, obstacle and border impacts, one explosion per collision, impact position, particle cleanup and restarting the scene. The repeatable test uses a virtual mouse, temporarily ignores obstacle impacts during the input checks, and positions one obstacle for a controlled collision demonstration. These temporary test changes are not saved to the scene.

Run **Sprite Flight > Test player and record gameplay** to repeat the checks and capture frames in `Temp/PlayerRecording/frames`. The MP4 is encoded from those real gameplay frames. **Set up player and explosion** rebuilds the player and its effect if needed.

## Obstacle Controller (3.1.3)

Each of the four obstacle prefab instances starts with a new random size and movement direction. Stopping and starting Play mode generates new values.

`Assets/Scripts/ObstacleController.cs` follows the lesson:
- Four private fields with Inspector sliders, tooltips, and a header.
- Size limits: 0.5 to 2. Speed settings: 50 to 150.
- `Start()` gets the object's Rigidbody2D and calls `RandomizeFields()`.
- `RandomizeFields()` sets a uniform random scale, chooses a random 2D direction, and applies force once.
- Gravity Scale is 0 so obstacles float and rebound from the borders.

The speed settings control the starting force; they do not directly set a fixed velocity.

## Question 24 video

`Evidence/ObstacleControllerGameplay.mp4` is an 8-second, 1280 x 720, 30 fps H.264 video captured from actual Unity Play-mode gameplay. It shows different obstacle sizes and directions.

`Evidence/ObstacleControllerValidation.txt` records the checks, including random sizes, different directions, motion, staying inside the borders, and new random values on a second Play run.

To make a new recording, use Sprite Flight > Prepare randomized obstacle scene, then Sprite Flight > Record randomized obstacle gameplay (8 seconds). The recording helper saves PNG frames under `Temp/ObstacleRecording/frames`; those temporary files are ignored by Git. The submitted MP4 was encoded from those gameplay frames.

## Earlier assignments

The scene contains four linked `Assets/Prefabs/Obstacle.prefab` instances under `Obstacles`, with matching polygon colliders. All four borders under `Borders` have BoxCollider2D components. `Assets/Materials/PhysMat_Bouncy.physicsMaterial2D` uses Bounciness 1 and Friction 0.

The older `Evidence/PhysicsValidation.txt` and `Evidence/PhysicsPlayMode.png` document the previous gravity-and-bounce lesson (3.1.2), when Gravity Scale was 1. The current floating-obstacle lesson uses Gravity Scale 0.

The camera is orthographic, Size 7.5, with a solid background. Use Window > Layouts > Load Layout from File and choose `EditorLayout.wlt` to restore the course layout with a 16:9 Game view.
