/**************************************************************
 * Attached to Game Manager. Counts survival points and updates
 * the UI Toolkit HUD. PlayerController signals when play ends.
 * Ryan Li - December 10, 2026 - v1.0
 **************************************************************/
using UnityEngine;
using UnityEngine.UIElements;

public class GameManager : MonoBehaviour
{
    [SerializeField] private UIDocument uiDocument;
    [SerializeField, Min(0f)] private float scoreMultiplier = 10f;
    public static bool gameOver;

    private float elapsedTime;
    private int score;
    private Label scoreText;
    private Label gameOverText;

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
        ConnectUI();
        UpdateDisplay();
    }

    private void Update()
    {
        Scorekeeper();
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

    private void UpdateDisplay()
    {
        if (scoreText != null) scoreText.text = "Score: " + score;
        if (gameOverText != null)
            gameOverText.style.display = gameOver ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
