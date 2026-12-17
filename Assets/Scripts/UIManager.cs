using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

/// <summary>
/// Tüm arayüzü kodla kurar ve yönetir (GDD 5.1).
///  - Ana menü: Oyuna Başla, Bölüm Seç, Nasıl Oynanır, Ayarlar
///  - HUD: sol üstte 3 kalp, üst ortada bölüm, sağ üstte puan; altta görev metni ve anahtar sayıları
///  - Duraklatma (ESC): Devam Et / Yeniden Başlat / Ayarlar / Ana Menü
///  - Başarısızlık, Bölüm Tamamlandı ve Final (zafer) ekranları
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    public struct LevelSummary
    {
        public int level;
        public string name;
        public int crystals, crystalMax, crystalPoints, noDamagePoints, gameBonus, levelTotal, total;
        public float time;
    }

    static readonly Color GoldText = new Color(1f, 0.82f, 0.35f);
    static readonly Color SoftWhite = new Color(0.92f, 0.92f, 0.97f);
    static readonly Color DimText = new Color(0.65f, 0.67f, 0.78f);
    static readonly Color ButtonText = new Color(0.17f, 0.1f, 0.03f);

    Font font;
    RectTransform canvasRt;
    RectTransform floatLayer;

    // Paneller
    GameObject hud, mainMenu, levelSelect, howTo, settings, pause, gameOver, levelComplete, victory, dim;
    GameObject currentPanel;
    GameObject settingsReturn;

    // HUD öğeleri
    Image[] hearts = new Image[3];
    Text levelText, scoreText, timeText, crystalText, goalText;
    Text[] keyCounts = new Text[3];
    GameObject[] keySlots = new GameObject[3];
    GameObject hintBox;
    Text hintText, promptText;
    CanvasGroup introGroup;
    Text introTitle, introGoal;
    float introTimer;

    // Dinamik metinler
    Text bestText, gameOverText, completeTitle, completeBody, victoryBody;
    readonly List<Button> levelButtons = new List<Button>();
    readonly List<Text> levelButtonTexts = new List<Text>();
    Slider musicSlider, sfxSlider;
    Button pauseFirst, menuFirst, completeFirst, gameOverFirst, victoryFirst, settingsFirst, howToFirst, levelSelectFirst;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        BuildCanvas();
        BuildHUD();
        BuildMenus();
        HideAll();
    }

    // =====================================================================
    // YARDIMCI OLUŞTURUCULAR
    // =====================================================================
    void BuildCanvas()
    {
        var canvasGo = new GameObject("UI Canvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        canvasRt = (RectTransform)canvasGo.transform;

        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.transform.SetParent(transform, false);
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        // Vinyet (köşeleri karartan atmosfer katmanı)
        var vig = NewRect("Vignette", canvasRt);
        Stretch(vig);
        var vimg = vig.gameObject.AddComponent<Image>();
        vimg.sprite = SpriteFactory.Vignette();
        vimg.raycastTarget = false;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform rt, float pad = 0f)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(pad, pad); rt.offsetMax = new Vector2(-pad, -pad);
    }

    static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    Image Box(Transform parent, string name, int style, Vector2 anchor, Vector2 pos, Vector2 size, Color? tint = null)
    {
        var rt = Place(NewRect(name, parent), anchor, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = SpriteFactory.UIBox(style);
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1.6f;
        img.color = tint ?? Color.white;
        return img;
    }

    Text Label(Transform parent, string text, int size, Color color, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 boxSize, bool bold = false)
    {
        var rt = Place(NewRect("Text", parent), anchor, pos, boxSize);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.supportRichText = true;
        t.raycastTarget = false;
        var sh = rt.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
        sh.effectDistance = new Vector2(3f, -3f);
        return t;
    }

    Button MakeButton(Transform parent, string text, Vector2 pos, Vector2 size, UnityAction action, int fontSize = 40)
    {
        var img = Box(parent, "Button " + text, 0, new Vector2(0.5f, 0.5f), pos, size);
        var btn = img.gameObject.AddComponent<Button>();
        var colors = btn.colors;
        colors.normalColor = new Color(0.88f, 0.88f, 0.88f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
        colors.disabledColor = new Color(0.45f, 0.45f, 0.5f);
        colors.fadeDuration = 0.05f;
        btn.colors = colors;
        btn.targetGraphic = img;
        var t = Label(img.transform, text, fontSize, ButtonText, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, size, true);
        t.GetComponent<Shadow>().effectColor = new Color(1f, 0.9f, 0.6f, 0.5f);
        t.GetComponent<Shadow>().effectDistance = new Vector2(1f, -2f);
        btn.onClick.AddListener(() =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.Play(AudioManager.Sfx.Click);
            action();
        });
        // fare üzerine gelince seçili yap (klavye ve fare birlikte çalışsın)
        var trigger = img.gameObject.AddComponent<EventTrigger>();
        var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        entry.callback.AddListener(_ => { if (btn.interactable && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(btn.gameObject); });
        trigger.triggers.Add(entry);
        return btn;
    }

    Slider MakeSlider(Transform parent, Vector2 pos, float value, UnityAction<float> onChange)
    {
        var rt = Place(NewRect("Slider", parent), new Vector2(0.5f, 0.5f), pos, new Vector2(560, 44));
        var bg = rt.gameObject.AddComponent<Image>();
        bg.sprite = SpriteFactory.UIBox(3); bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 1.6f;

        var fillArea = NewRect("Fill Area", rt); Stretch(fillArea, 8f);
        var fill = NewRect("Fill", fillArea);
        fill.sizeDelta = Vector2.zero;
        var fimg = fill.gameObject.AddComponent<Image>();
        fimg.sprite = SpriteFactory.UIBox(0); fimg.type = Image.Type.Sliced; fimg.pixelsPerUnitMultiplier = 1.6f;

        var handleArea = NewRect("Handle Area", rt); Stretch(handleArea, 8f);
        var handle = NewRect("Handle", handleArea);
        handle.anchorMin = new Vector2(0f, 0f); handle.anchorMax = new Vector2(0f, 1f);
        handle.sizeDelta = new Vector2(30f, 24f);
        var himg = handle.gameObject.AddComponent<Image>();
        himg.sprite = SpriteFactory.UIBox(0); himg.type = Image.Type.Sliced; himg.pixelsPerUnitMultiplier = 1.6f;

        var s = rt.gameObject.AddComponent<Slider>();
        s.fillRect = fill;
        s.handleRect = handle;
        s.targetGraphic = himg;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = 0f; s.maxValue = 1f;
        s.value = value;
        s.onValueChanged.AddListener(onChange);
        return s;
    }

    GameObject Panel(string name, Vector2 size, bool withDim = true)
    {
        var root = NewRect(name, canvasRt);
        Stretch(root);
        if (withDim)
        {
            var dimImg = root.gameObject.AddComponent<Image>();
            dimImg.color = new Color(0.02f, 0.02f, 0.04f, 0.72f);
        }
        Box(root, "Frame", 1, new Vector2(0.5f, 0.5f), Vector2.zero, size, new Color(1f, 1f, 1f, 0.97f));
        return root.gameObject;
    }

    /// WebGL'de kültür verisi olmadığı için (invariant mod) Türkçe büyük harfe çevirme elle yapılır.
    static string TurkishUpper(string s)
    {
        var sb = new System.Text.StringBuilder(s.Length);
        foreach (char ch in s)
        {
            if (ch == 'i') sb.Append('İ');
            else if (ch == 'ı') sb.Append('I');
            else sb.Append(char.ToUpperInvariant(ch));
        }
        return sb.ToString();
    }

    static string FormatTime(float s)
    {
        int m = Mathf.FloorToInt(s / 60f);
        int sec = Mathf.FloorToInt(s % 60f);
        return m.ToString("00") + ":" + sec.ToString("00");
    }

    // =====================================================================
    // HUD
    // =====================================================================
    void BuildHUD()
    {
        var root = NewRect("HUD", canvasRt);
        Stretch(root);
        hud = root.gameObject;

        // Üst bar
        Box(root, "TopBar", 1, new Vector2(0.5f, 1f), new Vector2(0, -12), new Vector2(1880, 96), new Color(1, 1, 1, 0.9f));
        for (int i = 0; i < 3; i++)
        {
            var rt = Place(NewRect("Heart" + i, root), new Vector2(0f, 1f), new Vector2(44 + i * 76, -26), new Vector2(68, 68));
            hearts[i] = rt.gameObject.AddComponent<Image>();
            hearts[i].sprite = SpriteFactory.Heart(true);
            hearts[i].preserveAspect = true;
        }
        levelText = Label(root, "", 38, GoldText, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -36), new Vector2(1000, 56), true);
        scoreText = Label(root, "", 38, SoftWhite, TextAnchor.MiddleRight, new Vector2(1f, 1f), new Vector2(-44, -22), new Vector2(520, 50), true);
        timeText = Label(root, "", 24, DimText, TextAnchor.MiddleRight, new Vector2(1f, 1f), new Vector2(-44, -66), new Vector2(300, 34));

        var crystalIcon = Place(NewRect("CrystalIcon", root), new Vector2(0f, 1f), new Vector2(290, -30), new Vector2(56, 56));
        var ci = crystalIcon.gameObject.AddComponent<Image>();
        ci.sprite = SpriteFactory.Crystal(0);
        crystalText = Label(root, "", 34, SpriteFactory.Cyan, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(350, -36), new Vector2(160, 50), true);

        // Alt bar: görev + anahtarlar
        Box(root, "BottomBar", 1, new Vector2(0.5f, 0f), new Vector2(0, 12), new Vector2(1880, 92), new Color(1, 1, 1, 0.9f));
        goalText = Label(root, "", 28, SoftWhite, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(44, 20), new Vector2(1380, 76));
        Label(root, "Anahtarlar:", 26, DimText, TextAnchor.MiddleRight, new Vector2(1f, 0f), new Vector2(-330, 30), new Vector2(200, 50));
        for (int i = 0; i < 3; i++)
        {
            var slot = Place(NewRect("KeySlot" + i, root), new Vector2(1f, 0f), new Vector2(-230 + i * 95, 26), new Vector2(90, 60));
            keySlots[i] = slot.gameObject;
            var icon = Place(NewRect("Icon", slot), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(56, 56));
            var img = icon.gameObject.AddComponent<Image>();
            img.sprite = SpriteFactory.Key(i);
            keyCounts[i] = Label(slot, "0", 30, SoftWhite, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(54, 0), new Vector2(40, 50), true);
        }

        // İpucu kutusu (tabela metni + etkileşim istemi)
        var hb = Box(root, "HintBox", 1, new Vector2(0.5f, 0f), new Vector2(0, 120), new Vector2(1240, 130), new Color(1f, 0.95f, 0.85f, 0.95f));
        hintBox = hb.gameObject;
        hintText = Label(hb.transform, "", 30, SoftWhite, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(1180, 100));
        promptText = Label(root, "", 32, GoldText, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0, 260), new Vector2(900, 50), true);

        // Bölüm giriş afişi
        var intro = NewRect("LevelIntro", root);
        Place(intro, new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(1300, 260));
        introGroup = intro.gameObject.AddComponent<CanvasGroup>();
        introGroup.blocksRaycasts = false;
        Box(intro, "Bg", 1, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1300, 260), new Color(1, 1, 1, 0.92f));
        introTitle = Label(intro, "", 64, GoldText, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 50), new Vector2(1240, 90), true);
        introGoal = Label(intro, "", 32, SoftWhite, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(1200, 110));

        floatLayer = NewRect("FloatingTexts", canvasRt);
        Stretch(floatLayer);
    }

    public void SetContext(string hint, string prompt)
    {
        bool show = !string.IsNullOrEmpty(hint);
        if (hintBox.activeSelf != show) hintBox.SetActive(show);
        if (show) hintText.text = hint;
        promptText.text = prompt ?? "";
    }

    public void ShowLevelIntro(int level, string name, string goal)
    {
        introTitle.text = "BÖLÜM " + level + "  -  " + TurkishUpper(name);
        introGoal.text = goal;
        introTimer = 4f;
        introGroup.alpha = 1f;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        if (hud.activeSelf)
        {
            var lvl = LevelLoader.Instance;
            var player = lvl != null ? lvl.Player : null;
            int hp = player != null ? player.Health : 0;
            for (int i = 0; i < 3; i++) hearts[i].sprite = SpriteFactory.Heart(i < hp);
            levelText.text = "BÖLÜM " + gm.CurrentLevel + " / " + GameManager.LevelCount + "   " + (lvl != null ? lvl.LevelName : "");
            scoreText.text = gm.LevelScore > 0
                ? "PUAN: " + gm.TotalScore + " <color=#6ee6ff>(+" + gm.LevelScore + ")</color>"
                : "PUAN: " + gm.TotalScore;
            timeText.text = "Süre " + FormatTime(gm.LevelTimer);
            crystalText.text = gm.CrystalsCollected + " / " + (lvl != null ? lvl.CrystalCount : 3);
            goalText.text = "<color=#f2c14e><b>Görev:</b></color> " + (lvl != null ? lvl.Goal : "");
            for (int i = 0; i < 3; i++)
            {
                keyCounts[i].text = gm.Keys[i].ToString();
                float a = gm.Keys[i] > 0 ? 1f : 0.3f;
                foreach (var g in keySlots[i].GetComponentsInChildren<Graphic>()) { var c = g.color; c.a = a; g.color = c; }
            }
            if (introTimer > 0f)
            {
                introTimer -= Time.unscaledDeltaTime;
                introGroup.alpha = Mathf.Clamp01(introTimer / 0.8f);
            }
            if (gm.State != GameManager.GameState.Playing) promptText.text = "";
        }
    }

    public void SpawnFloatingText(Vector3 worldPos, string text, Color color, float scale)
    {
        var t = Label(floatLayer, text, Mathf.RoundToInt(34 * Mathf.Max(0.6f, scale)), color, TextAnchor.MiddleCenter,
                      new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600, 60), true);
        t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        var ft = t.gameObject.AddComponent<FloatingText>();
        ft.Init(t, worldPos);
    }

    // =====================================================================
    // MENÜLER
    // =====================================================================
    void BuildMenus()
    {
        var c = new Vector2(0.5f, 0.5f);

        // ---------- ANA MENÜ ----------
        {
            var root = NewRect("MainMenu", canvasRt);
            Stretch(root);
            var dimImg = root.gameObject.AddComponent<Image>();
            dimImg.color = new Color(0.02f, 0.02f, 0.05f, 0.55f);
            mainMenu = root.gameObject;
            Label(root, "DUNGEON ESCAPE", 130, GoldText, TextAnchor.MiddleCenter, c, new Vector2(0, 330), new Vector2(1600, 160), true)
                .GetComponent<Shadow>().effectDistance = new Vector2(6, -6);
            Label(root, "THE LOST KEY", 54, SoftWhite, TextAnchor.MiddleCenter, c, new Vector2(0, 225), new Vector2(1200, 70), true);
            Label(root, "Zindanda uyandın. Anahtarları topla, bulmacaları çöz, muhafızlardan kaç ve 5 bölümü geçerek özgürlüğüne kavuş!",
                28, DimText, TextAnchor.MiddleCenter, c, new Vector2(0, 150), new Vector2(1300, 80));
            menuFirst = MakeButton(root, "Oyuna Başla", new Vector2(0, 40), new Vector2(460, 84), () => GameManager.Instance.StartNewGame(1), 42);
            MakeButton(root, "Bölüm Seç", new Vector2(0, -60), new Vector2(460, 84), () => ShowPanel(levelSelect, levelSelectFirst));
            MakeButton(root, "Nasıl Oynanır", new Vector2(0, -160), new Vector2(460, 84), () => ShowPanel(howTo, howToFirst));
            MakeButton(root, "Ayarlar", new Vector2(0, -260), new Vector2(460, 84), () => { settingsReturn = mainMenu; ShowPanel(settings, settingsFirst); });
            bestText = Label(root, "", 30, GoldText, TextAnchor.MiddleCenter, c, new Vector2(0, -365), new Vector2(900, 50));
            Label(root, "WASD / Oklar: Hareket   •   E: Etkileşim   •   ESC: Duraklat   •   R: Yeniden Başlat",
                24, DimText, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0, 70), new Vector2(1600, 40));
            Label(root, "Enes Dolgun  •  Oyun Programlama Proje Ödevi",
                22, DimText, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0, 28), new Vector2(1600, 36));
        }

        // ---------- BÖLÜM SEÇ ----------
        {
            levelSelect = Panel("LevelSelect", new Vector2(1500, 620));
            var root = levelSelect.transform;
            Label(root, "BÖLÜM SEÇ", 64, GoldText, TextAnchor.MiddleCenter, c, new Vector2(0, 230), new Vector2(1000, 80), true);
            Label(root, "Tamamladığın bölümleri tekrar oynayabilirsin. (Rekor puan sadece 1. bölümden başlayan oyunlarda sayılır.)",
                26, DimText, TextAnchor.MiddleCenter, c, new Vector2(0, 160), new Vector2(1300, 60));
            for (int i = 0; i < GameManager.LevelCount; i++)
            {
                int lvl = i + 1;
                var b = MakeButton(root, "", new Vector2(-520 + i * 260, 10), new Vector2(230, 170), () => GameManager.Instance.StartNewGame(lvl), 30);
                var t = b.GetComponentInChildren<Text>();
                levelButtons.Add(b);
                levelButtonTexts.Add(t);
                if (i == 0) levelSelectFirst = b;
            }
            MakeButton(root, "Geri", new Vector2(0, -210), new Vector2(360, 80), () => ShowPanel(mainMenu, menuFirst));
        }

        // ---------- NASIL OYNANIR ----------
        {
            howTo = Panel("HowToPlay", new Vector2(1640, 900));
            var root = howTo.transform;
            Label(root, "NASIL OYNANIR", 60, GoldText, TextAnchor.MiddleCenter, c, new Vector2(0, 385), new Vector2(1000, 80), true);
            string body =
                "<color=#f2c14e><b>AMAÇ</b></color>\n" +
                "Zindanın 5 bölümünü geç ve son bölümdeki <b>Özgürlük Kapısı</b>ndan kaç! Her bölümde çıkış merdivenine (altın çerçeveli kare) ulaşmalısın.\n\n" +
                "<color=#f2c14e><b>KONTROLLER</b></color>\n" +
                "WASD / Ok tuşları: Hareket   •   E: Kapı aç / kol çek   •   ESC: Duraklat   •   R: Bölümü yeniden başlat\n\n" +
                "<color=#f2c14e><b>KURALLAR</b></color>\n" +
                "• Her bölüme 3 canla başlarsın. Muhafıza ya da açık dikene dokunmak 1 can götürür; ardından 1,5 sn korunursun.\n" +
                "• Canın biterse bölüm baştan başlar (önceki bölümleri kaybetmezsin). Kırmızı iksir 1 can yeniler.\n" +
                "• Anahtarlar aynı renkteki kapıları açar. Kapının yanına gidip E'ye bas.\n" +
                "• Kutuları itebilirsin ama çekemezsin. Plakanın üzerinde kutu veya sen varken bağlı geçit açık kalır.\n" +
                "• Mor işaretli geçitler bir kol ile açılır. Dikenler kırmızı yanıp sönerek açılacaklarını haber verir.\n\n" +
                "<color=#f2c14e><b>PUANLAMA</b></color>\n" +
                "Bölüm bitirme <b>+100</b>   •   Kristal <b>+20</b> (her bölümde 3 tane, isteğe bağlı)   •   Hasarsız bitirme <b>+50</b>   •   Oyunu bitirme <b>+200</b>\n" +
                "Puanlar yalnızca bölüm başarıyla tamamlandığında kaydedilir; başarısız denemedeki geçici puanlar silinir.";
            var t = Label(root, body, 28, SoftWhite, TextAnchor.UpperLeft, c, new Vector2(0, -10), new Vector2(1520, 680));
            t.lineSpacing = 1.05f;
            howToFirst = MakeButton(root, "Geri", new Vector2(0, -385), new Vector2(360, 76), () => ShowPanel(mainMenu, menuFirst));
        }

        // ---------- AYARLAR ----------
        {
            settings = Panel("Settings", new Vector2(1100, 640));
            var root = settings.transform;
            Label(root, "AYARLAR", 64, GoldText, TextAnchor.MiddleCenter, c, new Vector2(0, 230), new Vector2(1000, 80), true);
            Label(root, "Müzik", 36, SoftWhite, TextAnchor.MiddleLeft, c, new Vector2(-240, 110), new Vector2(300, 50), true);
            musicSlider = MakeSlider(root, new Vector2(130, 110), 0.6f, v => AudioManager.Instance.SetMusicVolume(v));
            Label(root, "Efektler", 36, SoftWhite, TextAnchor.MiddleLeft, c, new Vector2(-240, 20), new Vector2(300, 50), true);
            sfxSlider = MakeSlider(root, new Vector2(130, 20), 0.8f, v =>
            {
                AudioManager.Instance.SetSfxVolume(v);
                AudioManager.Instance.Play(AudioManager.Sfx.Crystal, 0.5f, 0.25f);
            });
            settingsFirst = MakeButton(root, "Tam Ekran Aç / Kapat", new Vector2(0, -90), new Vector2(520, 80), () => Screen.fullScreen = !Screen.fullScreen, 36);
            MakeButton(root, "Geri", new Vector2(0, -200), new Vector2(360, 80), () => Back());
        }

        // ---------- DURAKLATMA ----------
        {
            pause = Panel("Pause", new Vector2(800, 640));
            var root = pause.transform;
            Label(root, "DURAKLATILDI", 64, GoldText, TextAnchor.MiddleCenter, c, new Vector2(0, 230), new Vector2(760, 80), true);
            pauseFirst = MakeButton(root, "Devam Et", new Vector2(0, 100), new Vector2(460, 84), () => GameManager.Instance.Resume());
            MakeButton(root, "Yeniden Başlat", new Vector2(0, 0), new Vector2(460, 84), () => GameManager.Instance.RestartLevel());
            MakeButton(root, "Ayarlar", new Vector2(0, -100), new Vector2(460, 84), () => { settingsReturn = pause; ShowPanel(settings, settingsFirst); });
            MakeButton(root, "Ana Menü", new Vector2(0, -200), new Vector2(460, 84), () => GameManager.Instance.GoToMainMenu());
        }

        // ---------- BAŞARISIZLIK ----------
        {
            gameOver = Panel("GameOver", new Vector2(1100, 560));
            var root = gameOver.transform;
            Label(root, "CANIN TÜKENDİ!", 72, new Color(1f, 0.45f, 0.45f), TextAnchor.MiddleCenter, c, new Vector2(0, 190), new Vector2(1000, 90), true);
            gameOverText = Label(root, "", 30, SoftWhite, TextAnchor.MiddleCenter, c, new Vector2(0, 60), new Vector2(980, 140));
            gameOverFirst = MakeButton(root, "Tekrar Dene (R)", new Vector2(0, -80), new Vector2(480, 84), () => GameManager.Instance.RestartLevel());
            MakeButton(root, "Ana Menü", new Vector2(0, -185), new Vector2(480, 84), () => GameManager.Instance.GoToMainMenu());
        }

        // ---------- BÖLÜM TAMAMLANDI ----------
        {
            levelComplete = Panel("LevelComplete", new Vector2(1100, 760));
            var root = levelComplete.transform;
            completeTitle = Label(root, "", 64, GoldText, TextAnchor.MiddleCenter, c, new Vector2(0, 290), new Vector2(1040, 90), true);
            completeBody = Label(root, "", 34, SoftWhite, TextAnchor.UpperCenter, c, new Vector2(0, 20), new Vector2(900, 420));
            completeFirst = MakeButton(root, "Sonraki Bölüm", new Vector2(-240, -300), new Vector2(440, 84), () => GameManager.Instance.NextLevel());
            MakeButton(root, "Ana Menü", new Vector2(240, -300), new Vector2(440, 84), () => GameManager.Instance.GoToMainMenu());
        }

        // ---------- ZAFER ----------
        {
            victory = Panel("Victory", new Vector2(1200, 860));
            var root = victory.transform;
            Label(root, "ÖZGÜRSÜN!", 96, GoldText, TextAnchor.MiddleCenter, c, new Vector2(0, 330), new Vector2(1100, 120), true);
            Label(root, "Özgürlük Kapısından geçtin ve zindandan kaçmayı başardın.", 32, DimText, TextAnchor.MiddleCenter, c, new Vector2(0, 245), new Vector2(1100, 50));
            victoryBody = Label(root, "", 34, SoftWhite, TextAnchor.UpperCenter, c, new Vector2(0, -10), new Vector2(1000, 460));
            victoryFirst = MakeButton(root, "Tekrar Oyna", new Vector2(-240, -350), new Vector2(440, 84), () => GameManager.Instance.StartNewGame(1));
            MakeButton(root, "Ana Menü", new Vector2(240, -350), new Vector2(440, 84), () => GameManager.Instance.GoToMainMenu());
        }
    }

    // =====================================================================
    // PANEL YÖNETİMİ
    // =====================================================================
    void HideAll()
    {
        hud.SetActive(false);
        mainMenu.SetActive(false); levelSelect.SetActive(false); howTo.SetActive(false); settings.SetActive(false);
        pause.SetActive(false); gameOver.SetActive(false); levelComplete.SetActive(false); victory.SetActive(false);
        currentPanel = null;
    }

    void ShowPanel(GameObject panel, Button first)
    {
        if (currentPanel != null && currentPanel != panel) currentPanel.SetActive(false);
        if (panel == mainMenu || panel == levelSelect || panel == howTo || (panel == settings && settingsReturn == mainMenu))
            hud.SetActive(false);
        panel.SetActive(true);
        panel.transform.SetAsLastSibling();
        currentPanel = panel;
        if (panel == levelSelect) RefreshLevelSelect();
        if (panel == settings)
        {
            musicSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
            sfxSlider.SetValueWithoutNotify(AudioManager.Instance.SfxVolume);
        }
        if (panel == mainMenu)
        {
            int best = GameManager.Instance != null ? GameManager.Instance.BestScore : 0;
            bestText.text = best > 0 ? "En Yüksek Puan: " + best : "";
        }
        Select(first);
    }

    static void Select(Button b)
    {
        if (EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(b != null ? b.gameObject : null);
    }

    void RefreshLevelSelect()
    {
        int unlocked = GameManager.Instance.UnlockedLevel;
        string[] names = { "İlk Kaçış", "Tuzaklı Koridor", "Muhafızların Gölgesi", "Kayıp Anahtarlar", "Özgürlük Kapısı" };
        for (int i = 0; i < levelButtons.Count; i++)
        {
            bool open = i + 1 <= unlocked;
            levelButtons[i].interactable = open;
            levelButtons[i].GetComponent<Image>().sprite = SpriteFactory.UIBox(open ? 0 : 2);
            levelButtonTexts[i].text = "<size=56>" + (i + 1) + "</size>\n" + (open ? names[i] : "Kilitli");
        }
    }

    /// ESC ile alt panelden geri dönüş. Bir şey kapandıysa true döner.
    public bool Back()
    {
        if (currentPanel == settings)
        {
            if (settingsReturn == pause) ShowPanel(pause, pauseFirst);
            else ShowPanel(mainMenu, menuFirst);
            return true;
        }
        if (currentPanel == levelSelect || currentPanel == howTo)
        {
            ShowPanel(mainMenu, menuFirst);
            return true;
        }
        return false;
    }

    public void ShowMainMenu()
    {
        HideAll();
        ShowPanel(mainMenu, menuFirst);
    }

    public void ShowHUD()
    {
        if (currentPanel != null) currentPanel.SetActive(false);
        currentPanel = null;
        hud.SetActive(true);
        SetContext(null, null);
        Select(null);
    }

    public void ShowPause()
    {
        introTimer = 0f;
        introGroup.alpha = 0f;
        ShowPanel(pause, pauseFirst);
    }

    public void ShowGameOver(int lostPoints)
    {
        gameOverText.text = "Bölüm baştan başlayacak. Önceki bölümlerde kazandığın puanlar korunuyor." +
            (lostPoints > 0 ? "\n<color=#ff8a8a>Bu denemede toplanan " + lostPoints + " geçici puan kaydedilmedi.</color>" : "");
        ShowPanel(gameOver, gameOverFirst);
    }

    public void ShowLevelComplete(LevelSummary s)
    {
        completeTitle.text = "BÖLÜM " + s.level + " TAMAMLANDI!";
        completeBody.text = SummaryText(s) + "\n\n<color=#f2c14e><b>Toplam Puan: " + s.total + "</b></color>";
        ShowPanel(levelComplete, completeFirst);
    }

    public void ShowVictory(LevelSummary s, float runTime, int deaths, int crystals, bool record)
    {
        victoryBody.text =
            "<color=#a0a4ba>Son bölüm:</color>\n" + SummaryText(s) +
            "\n\n<size=48><color=#f2c14e><b>TOPLAM PUAN: " + s.total + "</b></color></size>" +
            (record ? "\n<color=#5ccf6a><b>YENİ REKOR!</b></color>" : "") +
            "\nToplam süre: " + FormatTime(runTime) + "   •   Kristaller: " + crystals + " / " + LevelLoader.TotalCrystalsInGame() + "   •   Başarısız deneme: " + deaths;
        ShowPanel(victory, victoryFirst);
    }

    static string SummaryText(LevelSummary s)
    {
        string txt =
            "Bölüm tamamlama:  <b>+" + GameManager.ScoreLevel + "</b>\n" +
            "Kristaller (" + s.crystals + "/" + s.crystalMax + "):  <b>+" + s.crystalPoints + "</b>\n" +
            "Hasarsız bitirme:  " + (s.noDamagePoints > 0 ? "<b>+" + s.noDamagePoints + "</b>" : "<color=#ff8a8a>hasar alındı</color>") + "\n";
        if (s.gameBonus > 0) txt += "Oyunu bitirme:  <b>+" + s.gameBonus + "</b>\n";
        txt += "Bölüm puanı:  <b>" + s.levelTotal + "</b>   •   Süre: " + FormatTime(s.time);
        return txt;
    }
}
