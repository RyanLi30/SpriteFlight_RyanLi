/**************************************************************
 * Attached to Game Manager. Counts survival points and updates
 * the UI Toolkit HUD, Restart button and one-shot crash audio.
 * PlayerController signals when play ends.
 * Ryan Li - December 10, 2026 - v1.1
 **************************************************************/
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(AudioSource))]
public class GameManager : MonoBehaviour
{
    [SerializeField] private UIDocument uiDocument;
    [SerializeField, Min(0f)] private float scoreMultiplier = 10f;
    public static bool gameOver;

    private float elapsedTime;
    private int score;
    private Label scoreText;
    private Label gameOverText;
    private Button restartButton;
    private AudioSource audioSource;
    private bool restartReady;
    private bool reloading;

    public int Score => score;
    public float ElapsedTime => elapsedTime;

    private void Awake()
    {
        // Static values must reset even when the Editor skips domain reload.
        gameOver = false;
        elapsedTime = 0f;
        score = 0;
    }

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
        ConnectUI();
        UpdateDisplay();
    }

    private void Update()
    {
        Scorekeeper();
        RestartGame();
        UpdateDisplay();
    }

    private void ConnectUI()
    {
        if (uiDocument == null)
        {
            Debug.LogError("Assign GameUI to the Game Manager's UI Document field.", this);
            enabled = false;
            return;
        }
        scoreText = uiDocument.rootVisualElement.Q<Label>("scoreLabel");
        gameOverText = uiDocument.rootVisualElement.Q<Label>("gameOverLabel");
        restartButton = uiDocument.rootVisualElement.Q<Button>("RestartButton");
        if (restartButton != null)
        {
            restartButton.style.display = DisplayStyle.None;
            restartButton.clicked += ReloadScene;
        }
        if (scoreText == null)
        {
            Debug.LogError("UILayout needs a Label named scoreLabel.", this);
            enabled = false;
        }
    }

    private void Scorekeeper()
    {
        if (gameOver) return;
        // Ten points per second by default; only display whole points earned.
        elapsedTime += Time.deltaTime;
        score = Mathf.FloorToInt(elapsedTime * scoreMultiplier);
    }

    private void RestartGame()
    {
        if (!gameOver || restartReady) return;
        restartReady = true; // Show the button and play the crash only once.
        if (restartButton != null) restartButton.style.display = DisplayStyle.Flex;
        if (audioSource != null && audioSource.clip != null) audioSource.Play();
    }

    private void ReloadScene()
    {
        if (!restartReady || reloading) return;
        reloading = true;
        gameOver = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnDestroy()
    {
        if (restartButton != null) restartButton.clicked -= ReloadScene;
    }

    private void UpdateDisplay()
    {
        if (scoreText != null) scoreText.text = "Score: " + score;
        if (gameOverText != null)
            gameOverText.style.display = gameOver ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
