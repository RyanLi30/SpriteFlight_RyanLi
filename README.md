# Sprite Flight_RyanLi

Unity 6000.5.10f1 - Universal 2D

Open `Assets/Scenes/MyGame.unity` and press Play.

## Flying obstacle prefab (3.1.2)

- Four linked instances of `Assets/Prefabs/Obstacle.prefab`, grouped under `Obstacles`.
- Different positions, rotations, and sizes for each instance.
- Dynamic Rigidbody2D components with Gravity Scale 1.
- PolygonCollider2D shapes that match the hexagon sprites.
- BoxCollider2D components on all four borders.
- `Assets/Materials/PhysMat_Bouncy.physicsMaterial2D`: Bounciness 1, Friction 0, applied to the obstacle colliders.
- `Assets/Scripts/ObstacleController.cs`: matching class name and the required purpose, object, author, and date header. Random size and speed behavior is reserved for the next lesson.

The obstacles fall and bounce independently. Changing Gravity Scale to 0 during Play mode preserves existing motion but removes downward acceleration. Stopping Play mode restores the saved Gravity Scale of 1.

## Scene and layout (3.1.1)

The scene has an orthographic camera with Size 7.5, a solid background, and four screen borders under `Borders`.

Use Window > Layouts > Load Layout from File and choose `EditorLayout.wlt`. It places Project in one-column view below Hierarchy, keeps Scene above Game, and selects 16:9 Aspect.

## Verification

Use Sprite Flight > Validate flying obstacle physics to run the Play-mode checks. Results are saved in `Evidence/PhysicsValidation.txt`. Scene images are in `Evidence/MyGame.png` and `Evidence/PhysicsPlayMode.png`.
