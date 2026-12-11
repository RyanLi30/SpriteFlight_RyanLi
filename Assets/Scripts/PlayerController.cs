/**************************************************************
 * Attached to the parent Player GameObject.
 * Hold the left mouse button to turn and thrust toward the cursor.
 * Thrust audio follows mouse input without overlapping playback.
 * Any collision creates an explosion and removes the whole player.
 * Ryan Li - December 10, 2026 - v1.1
 **************************************************************/
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(AudioSource))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField, Min(0f)] private float thrustForce = 2.5f;
    [SerializeField, Min(0f)] private float turnSpeed = 240f;
    [Header("Game Over")]
    [SerializeField] private GameObject explosionEffect;

    private Rigidbody2D playerRB;
    private AudioSource audioSource;
    private Camera gameCamera;
    private Vector2 direction;
    private bool isThrusting;
    private bool isDestroyed;

    private void Start()
    {
        playerRB = GetComponent<Rigidbody2D>();
        audioSource = GetComponent<AudioSource>();
        gameCamera = Camera.main;
    }

    private void Update()
    {
        ReadMouseInput();
        UpdateThrusterAudio();
    }

    private void FixedUpdate()
    {
        MovePlayerToMouse();
    }

    private void ReadMouseInput()
    {
        isThrusting = false;
        if (Mouse.current == null || gameCamera == null || !Mouse.current.leftButton.isPressed) return;
        Vector3 mousePosition = gameCamera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        Vector2 offset = (Vector2)mousePosition - playerRB.position;
        if (offset.sqrMagnitude < .01f) return;
        direction = offset.normalized;
        isThrusting = true;
    }

    private void UpdateThrusterAudio()
    {
        if (audioSource == null) return;
        if (isThrusting && !isDestroyed && !GameManager.gameOver)
        {
            // Do not start a second copy while this clip is already playing.
            if (!audioSource.isPlaying) audioSource.Play();
        }
        else if (audioSource.isPlaying) audioSource.Stop();
    }

    private void MovePlayerToMouse()
    {
        if (!isThrusting || isDestroyed) return;
        // The triangle's tip is local up. Rotate gently, then apply physics thrust.
        float targetAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        playerRB.MoveRotation(Mathf.MoveTowardsAngle(playerRB.rotation, targetAngle, turnSpeed * Time.fixedDeltaTime));
        playerRB.AddForce(direction * thrustForce);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isDestroyed) return;
        isDestroyed = true; // Compound colliders must produce only one explosion.
        GameManager.gameOver = true; // Freeze survival points on this impact.
        if (explosionEffect != null)
            Instantiate(explosionEffect, transform.position, transform.rotation);
        Destroy(gameObject);
    }
}
