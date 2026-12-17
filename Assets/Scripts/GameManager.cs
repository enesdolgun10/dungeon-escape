using System.Collections;
using UnityEngine;

/// <summary>
/// Oyunun ana yöneticisi (GDD 2.2, 2.6, 5.1).
///  - Oyun durumu: Ana Menü / Oynanıyor / Duraklatıldı / Bölüm Tamamlandı / Başarısız / Zafer
///  - Bölüm akışı: 1 Öğretici -> 2 Zamanlı tuzaklar -> 3 Devriye ve kutu -> 4 İki renk anahtar -> 5 Final
///  - Puan: bölüm +100, kristal +20, hasarsız +50, oyunu bitirme +200.
///    Puan sadece başarıyla tamamlanan denemede toplam skora işlenir.
///  - Kaybetme: 0 can -> bölüm baştan. Kazanma: 5. bölümün çıkışı.
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum GameState { MainMenu, Playing, Paused, LevelComplete, GameOver, Victory }

    public static GameManager Instance { get; private set; }

    public const int LevelCount = 5;
    public const int MaxHealth = 3;
    public const int ScoreLevel = 100;
    public const int ScoreCrystal = 20;
    public const int ScoreNoDamage = 50;
    public const int ScoreGame = 200;

    public GameState State { get; private set; }
    public int CurrentLevel { get; private set; }
    public int TotalScore { get; private set; }      // kaydedilmiş (onaylanmış) puan
    public int LevelScore { get; private set; }      // bu denemede toplanan geçici puan
    public int CrystalsCollected { get; private set; }
    public int RunCrystals { get; private set; }
    public bool TookDamage { get; private set; }
    public float RunTime { get; private set; }
    public float LevelTimer { get; private set; }
    public int Deaths { get; private set; }
    public int[] Keys = new int[3];                  // altın, mavi, kırmızı

    public int UnlockedLevel
    {
        get
        {
            // Editörde ve test (development) build'lerinde tüm bölümler açık; yayın sürümünde kilitli.
            if (Debug.isDebugBuild) return LevelCount;
            return Mathf.Clamp(PlayerPrefs.GetInt("unlocked", 1), 1, LevelCount);
        }
    }
    public int BestScore { get { return PlayerPrefs.GetInt("best", 0); } }

    LevelLoader loader;
    UIManager ui;
    AudioManager audioManager;
    CameraFollow camFollow;
    bool fullRun;           // 1. bölümden başlandıysa rekor sayılır
    float menuPan;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        // Sahnede GameManager yoksa (ör. boş sahne) otomatik oluştur.
        if (FindAnyObjectByType<GameManager>() == null)
            new GameObject("GameManager").AddComponent<GameManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Application.targetFrameRate = 60;
        Application.runInBackground = true;

        var cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
        }
        camFollow = cam.GetComponent<CameraFollow>();
        if (camFollow == null) camFollow = cam.gameObject.AddComponent<CameraFollow>();

        audioManager = GetOrAdd<AudioManager>();
        loader = GetOrAdd<LevelLoader>();
        ui = GetOrAdd<UIManager>();
    }

    T GetOrAdd<T>() where T : Component
    {
        var c = GetComponent<T>();
        return c != null ? c : gameObject.AddComponent<T>();
    }

    void Start()
    {
        GoToMainMenu();
    }

    void Update()
    {
        switch (State)
        {
            case GameState.Playing:
                RunTime += Time.deltaTime;
                LevelTimer += Time.deltaTime;
                if (GameInput.PausePressed) Pause();
                else if (GameInput.RestartPressed) RestartLevel();
                break;
            case GameState.Paused:
                if (GameInput.PausePressed && !ui.Back()) Resume();
                break;
            case GameState.GameOver:
                if (GameInput.RestartPressed) RestartLevel();
                break;
            case GameState.MainMenu:
                if (GameInput.PausePressed) ui.Back();
                // menü arka planında yavaş kamera hareketi
                menuPan += Time.unscaledDeltaTime * 0.12f;
                if (loader.Width > 0)
                {
                    var cam = camFollow.transform;
                    var c = camFollow.GetComponent<Camera>();
                    float halfW = c.orthographicSize * c.aspect;
                    float amp = Mathf.Max(0f, loader.Width * 0.5f - halfW);
                    float x = loader.Width * 0.5f + Mathf.Sin(menuPan) * amp;
                    cam.position = new Vector3(x, loader.Height * 0.5f, -10f);
                }
                break;
        }
    }

    // =====================================================================
    // AKIŞ
    // =====================================================================
    public void StartNewGame(int level)
    {
        TotalScore = 0;
        RunTime = 0f;
        Deaths = 0;
        RunCrystals = 0;
        fullRun = level == 1;
        LoadLevel(level);
    }

    void LoadLevel(int n)
    {
        StopAllCoroutines();
        Time.timeScale = 1f;
        CurrentLevel = Mathf.Clamp(n, 1, LevelCount);
        LevelScore = 0;
        CrystalsCollected = 0;
        TookDamage = false;
        LevelTimer = 0f;
        Keys = new int[3];

        loader.Build(CurrentLevel);
        camFollow.target = loader.Player != null ? loader.Player.transform : null;
        camFollow.SetBounds(loader.Width, loader.Height);
        camFollow.SnapToTarget();

        if (CurrentLevel > PlayerPrefs.GetInt("unlocked", 1)) PlayerPrefs.SetInt("unlocked", CurrentLevel);
        PlayerPrefs.Save();

        State = GameState.Playing;
        ui.ShowHUD();
        ui.ShowLevelIntro(CurrentLevel, loader.LevelName, loader.Goal);
        audioManager.PlayMusic(false);
    }

    public void AddCrystal()
    {
        CrystalsCollected++;
        LevelScore += ScoreCrystal;
    }

    public void OnPlayerDamaged(int health)
    {
        TookDamage = true;
        if (health <= 0 && State == GameState.Playing)
        {
            State = GameState.GameOver;
            Deaths++;
            StartCoroutine(GameOverRoutine());
        }
    }

    IEnumerator GameOverRoutine()
    {
        yield return new WaitForSecondsRealtime(0.9f);
        audioManager.Play(AudioManager.Sfx.GameOver);
        ui.ShowGameOver(LevelScore);
    }

    public void OnExitReached()
    {
        if (State != GameState.Playing) return;
        bool last = CurrentLevel >= LevelCount;
        int crystalPts = CrystalsCollected * ScoreCrystal;
        int noDamage = TookDamage ? 0 : ScoreNoDamage;
        int gameBonus = last ? ScoreGame : 0;
        int levelTotal = ScoreLevel + crystalPts + noDamage + gameBonus;
        TotalScore += levelTotal;
        RunCrystals += CrystalsCollected;
        LevelScore = 0;

        var summary = new UIManager.LevelSummary
        {
            level = CurrentLevel,
            name = loader.LevelName,
            crystals = CrystalsCollected,
            crystalMax = loader.CrystalCount,
            crystalPoints = crystalPts,
            noDamagePoints = noDamage,
            gameBonus = gameBonus,
            levelTotal = levelTotal,
            total = TotalScore,
            time = LevelTimer,
        };

        if (last)
        {
            State = GameState.Victory;
            bool record = false;
            if (fullRun && TotalScore > BestScore) { PlayerPrefs.SetInt("best", TotalScore); record = true; }
            PlayerPrefs.Save();
            audioManager.Play(AudioManager.Sfx.Victory);
            ui.ShowVictory(summary, RunTime, Deaths, RunCrystals, record);
        }
        else
        {
            State = GameState.LevelComplete;
            if (CurrentLevel + 1 > PlayerPrefs.GetInt("unlocked", 1)) PlayerPrefs.SetInt("unlocked", CurrentLevel + 1);
            PlayerPrefs.Save();
            audioManager.Play(AudioManager.Sfx.LevelComplete);
            ui.ShowLevelComplete(summary);
        }
    }

    public void Pause()
    {
        if (State != GameState.Playing) return;
        State = GameState.Paused;
        Time.timeScale = 0f;
        ui.ShowPause();
    }

    public void Resume()
    {
        if (State != GameState.Paused) return;
        State = GameState.Playing;
        Time.timeScale = 1f;
        ui.ShowHUD();
    }

    /// Bölümü baştan başlatır; bu denemede toplanan geçici puan kaydedilmez.
    public void RestartLevel()
    {
        LoadLevel(CurrentLevel);
    }

    public void NextLevel()
    {
        if (CurrentLevel < LevelCount) LoadLevel(CurrentLevel + 1);
        else GoToMainMenu();
    }

    public void GoToMainMenu()
    {
        StopAllCoroutines();
        Time.timeScale = 1f;
        State = GameState.MainMenu;
        // Menü arka planında 1. bölüm görünür
        loader.Build(1);
        loader.HidePlayer();
        camFollow.target = null;
        camFollow.SetBounds(loader.Width, loader.Height);
        ui.ShowMainMenu();
        audioManager.PlayMusic(true);
    }
}
