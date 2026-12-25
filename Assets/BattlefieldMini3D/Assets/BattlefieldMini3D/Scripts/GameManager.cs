using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum GameState
{
    MainMenu,
    Playing,
    Paused,
    GameOver,
    Victory
}

/// <summary>
/// Pusat pengatur game: menu utama, pause, game over, victory, HUD, dan misi.
/// Misi: kalahkan semua musuh -> Victory. HP pemain habis -> Game Over.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public static bool restartRequested; // true setelah Restart supaya langsung main tanpa menu

    /// <summary>True jika game sedang berjalan (bukan menu/pause/game over).</summary>
    public static bool Playing
    {
        get { return Instance == null || Instance.State == GameState.Playing; }
    }

    /// <summary>True jika input pemain (mouse/tembak/gerak) boleh dipakai.</summary>
    public static bool InputActive
    {
        get { return Instance == null || (Instance.State == GameState.Playing && !Instance.cursorFree); }
    }

    public GameState State { get; private set; }

    [Header("Referensi Game")]
    public Health playerHealth;
    public Weapon playerWeapon;

    [Header("Panel UI")]
    public GameObject mainMenuPanel;
    public GameObject hudPanel;
    public GameObject pausePanel;
    public GameObject gameOverPanel;
    public GameObject victoryPanel;

    [Header("HUD")]
    public RectTransform hpFill;
    public TMP_Text hpText;
    public TMP_Text ammoText;
    public TMP_Text enemyText;
    public TMP_Text missionText;
    public Image damageFlash;

    [Header("Tombol")]
    public Button playButton;
    public Button quitButton;
    public Button pauseButton;
    public Button resumeButton;
    public Button pauseRestartButton;
    public Button gameOverRestartButton;
    public Button victoryRestartButton;

    int enemiesAlive;
    int enemiesTotal;
    bool cursorFree;
    float flashAlpha;
    Image hpFillImage;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        restartRequested = false;
    }

    void Awake()
    {
        Instance = this;
        Application.targetFrameRate = 60;

        Bind(playButton, StartGame);
        Bind(quitButton, QuitGame);
        Bind(pauseButton, Pause);
        Bind(resumeButton, Resume);
        Bind(pauseRestartButton, Restart);
        Bind(gameOverRestartButton, Restart);
        Bind(victoryRestartButton, Restart);
    }

    void Start()
    {
        if (hpFill != null) hpFillImage = hpFill.GetComponent<Image>();
        if (missionText != null) missionText.text = "MISI: Kalahkan seluruh pasukan musuh!";

        if (playerHealth != null)
        {
            playerHealth.OnDamaged += OnPlayerDamaged;
            playerHealth.OnDeath += OnPlayerDied;
        }

        if (restartRequested)
        {
            restartRequested = false;
            StartGame();
        }
        else
        {
            SetState(GameState.MainMenu);
        }
    }

    static void Bind(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null) button.onClick.AddListener(action);
    }

    // ---------------- Update ----------------

    void Update()
    {
        // Efek layar merah saat terkena tembakan
        if (damageFlash != null)
        {
            flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, Time.unscaledDeltaTime * 1.5f);
            damageFlash.color = new Color(0.8f, 0f, 0f, flashAlpha);
        }

        if (State == GameState.Playing)
        {
            // Tahan ALT untuk memakai kursor (misalnya klik tombol Pause)
            cursorFree = Input.GetKey(KeyCode.LeftAlt);
            Cursor.lockState = cursorFree ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = cursorFree;

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) Pause();
            UpdateHUD();
        }
        else if (State == GameState.Paused)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) Resume();
        }
    }

    void UpdateHUD()
    {
        if (playerHealth != null)
        {
            float ratio = Mathf.Clamp01(playerHealth.Current / playerHealth.maxHealth);
            if (hpFill != null) hpFill.anchorMax = new Vector2(ratio, 1f);
            if (hpFillImage != null)
            {
                hpFillImage.color = Color.Lerp(new Color(0.85f, 0.15f, 0.12f), new Color(0.25f, 0.8f, 0.25f), ratio);
            }
            if (hpText != null)
            {
                hpText.text = "HP  " + Mathf.CeilToInt(playerHealth.Current) + " / " + Mathf.CeilToInt(playerHealth.maxHealth);
            }
        }

        if (playerWeapon != null && ammoText != null)
        {
            ammoText.text = playerWeapon.IsReloading ? "RELOAD..." : playerWeapon.Ammo + " / " + playerWeapon.Reserve;
        }

        if (enemyText != null)
        {
            enemyText.text = "Musuh tersisa: " + enemiesAlive + " / " + enemiesTotal;
        }
    }

    // ---------------- Misi ----------------

    public void RegisterEnemy()
    {
        enemiesAlive++;
        enemiesTotal++;
    }

    public void EnemyKilled()
    {
        enemiesAlive = Mathf.Max(0, enemiesAlive - 1);
        if (enemiesAlive == 0 && State == GameState.Playing)
        {
            SetState(GameState.Victory);
        }
    }

    void OnPlayerDamaged(float amount)
    {
        flashAlpha = 0.45f;
    }

    void OnPlayerDied()
    {
        if (State == GameState.Playing) SetState(GameState.GameOver);
    }

    // ---------------- Kontrol state ----------------

    public void StartGame()
    {
        SetState(GameState.Playing);
    }

    public void Pause()
    {
        if (State != GameState.Playing) return;
        cursorFree = false;
        SetState(GameState.Paused);
    }

    public void Resume()
    {
        if (State != GameState.Paused) return;
        SetState(GameState.Playing);
    }

    public void Restart()
    {
        restartRequested = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void SetState(GameState newState)
    {
        State = newState;

        SetActive(mainMenuPanel, newState == GameState.MainMenu);
        SetActive(hudPanel, newState != GameState.MainMenu);
        SetActive(pausePanel, newState == GameState.Paused);
        SetActive(gameOverPanel, newState == GameState.GameOver);
        SetActive(victoryPanel, newState == GameState.Victory);

        // Waktu berhenti hanya di menu & pause
        Time.timeScale = (newState == GameState.MainMenu || newState == GameState.Paused) ? 0f : 1f;

        if (newState == GameState.Playing)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    static void SetActive(GameObject go, bool active)
    {
        if (go != null) go.SetActive(active);
    }
}
