# Sprite Flight_RyanLi

Unity 6000.5.10f1 - Universal 2D

Open `Assets/Scenes/MyGame.unity` and press Play.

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
