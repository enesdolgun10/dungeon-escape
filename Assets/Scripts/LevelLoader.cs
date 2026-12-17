using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Bölümleri Resources/Levels/levelN.txt dosyalarından okuyup kurar.
///  - Zemin ve duvarlar Tilemap'e (duvarlarda TilemapCollider2D) yerleştirilir.
///  - Muhafız, anahtar, kristal, kutu, kapı, tuzak vb. nesneler şablonlardan Instantiate edilir.
///  - Izgara sorguları (duvar mı, kutu girebilir mi, muhafız geçebilir mi) burada yapılır.
///  - Her karede tuzak döngülerini, basınç plakalarını ve geçitleri günceller.
///
/// Harita lejantı:
///  # duvar   t meşaleli duvar   . zemin   P oyuncu   E çıkış   ? tabela
///  k/b/r altın/mavi/kırmızı anahtar     K/B/R aynı renk kilitli kapı
///  C kutu    1,2 basınç plakası grubu    !,@ plaka grubu 1/2 geçidi
///  L kol     % kol geçidi    ^ v zamanlı diken (zıt fazlı)    g/h yatay/dikey devriye muhafızı
///  * kristal + sağlık iksiri
/// </summary>
public class LevelLoader : MonoBehaviour
{
    public static LevelLoader Instance { get; private set; }

    public int Width { get; private set; }
    public int Height { get; private set; }
    public string LevelName { get; private set; }
    public string Goal { get; private set; }
    public int CrystalCount { get; private set; }
    public float LevelTime { get; private set; }
    public Transform Root { get { return root; } }
    public PlayerController Player { get; private set; }

    char[,] map;
    Transform root;

    readonly Dictionary<Vector2Int, DoorController> doors = new Dictionary<Vector2Int, DoorController>();
    readonly Dictionary<Vector2Int, PushableBox> boxes = new Dictionary<Vector2Int, PushableBox>();
    readonly Dictionary<Vector2Int, Lever> levers = new Dictionary<Vector2Int, Lever>();
    readonly Dictionary<Vector2Int, HintSign> signs = new Dictionary<Vector2Int, HintSign>();
    readonly Dictionary<Vector2Int, Collectible> collectibles = new Dictionary<Vector2Int, Collectible>();
    readonly List<PressurePlate> plates = new List<PressurePlate>();
    readonly List<TrapController> traps = new List<TrapController>();
    readonly List<EnemyPatrol> guards = new List<EnemyPatrol>();
    ExitZone exitZone;

    // Şablonlar ("prefab" görevi görür, Instantiate ile çoğaltılır)
    GameObject guardTemplate, itemTemplate, trapTemplate, doorTemplate, boxTemplate, plateTemplate,
               leverTemplate, signTemplate, exitTemplate, playerTemplate, torchTemplate;
    static readonly Dictionary<string, Tile> tileCache = new Dictionary<string, Tile>();

    public static Vector3 CellToWorld(Vector2Int c) { return new Vector3(c.x + 0.5f, c.y + 0.5f, 0f); }

    void Awake()
    {
        Instance = this;
        CreateTemplates();
    }

    // =====================================================================
    // ŞABLONLAR
    // =====================================================================
    GameObject Template(string name, int order, bool collider, bool trigger, float size)
    {
        var go = new GameObject(name + "Template");
        go.SetActive(false);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = order;
        if (collider)
        {
            var bc = go.AddComponent<BoxCollider2D>();
            bc.isTrigger = trigger;
            bc.size = new Vector2(size, size);
        }
        return go;
    }

    void CreateTemplates()
    {
        guardTemplate = Template("Guard", 9, true, true, 0.6f);
        var grb = guardTemplate.AddComponent<Rigidbody2D>();
        grb.bodyType = RigidbodyType2D.Kinematic;
        grb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        guardTemplate.AddComponent<EnemyPatrol>();

        itemTemplate = Template("Item", 5, true, true, 0.5f);
        itemTemplate.AddComponent<Collectible>();

        trapTemplate = Template("Spikes", 2, true, true, 0.6f);
        trapTemplate.AddComponent<TrapController>();

        doorTemplate = Template("Door", 6, true, false, 1f);
        doorTemplate.AddComponent<DoorController>();

        boxTemplate = Template("Box", 7, true, false, 0.9f);
        boxTemplate.AddComponent<PushableBox>();

        plateTemplate = Template("Plate", 2, false, false, 1f);
        plateTemplate.AddComponent<PressurePlate>();

        leverTemplate = Template("Lever", 6, false, false, 1f);
        leverTemplate.AddComponent<Lever>();

        signTemplate = Template("Sign", 6, false, false, 1f);
        signTemplate.GetComponent<SpriteRenderer>().sprite = SpriteFactory.Sign();
        signTemplate.AddComponent<HintSign>();

        exitTemplate = Template("Exit", 2, true, true, 0.8f);
        exitTemplate.GetComponent<SpriteRenderer>().sprite = SpriteFactory.Exit();
        exitTemplate.AddComponent<ExitZone>();

        playerTemplate = Template("Player", 10, false, false, 1f);
        playerTemplate.AddComponent<PlayerController>();

        torchTemplate = new GameObject("TorchTemplate");
        torchTemplate.SetActive(false);
        torchTemplate.transform.SetParent(transform, false);
        var flame = new GameObject("Flame").AddComponent<SpriteRenderer>();
        flame.transform.SetParent(torchTemplate.transform, false);
        flame.sortingOrder = 3;
        var glow = new GameObject("Glow").AddComponent<SpriteRenderer>();
        glow.transform.SetParent(torchTemplate.transform, false);
        glow.transform.localPosition = new Vector3(0f, -0.6f, 0f);
        glow.transform.localScale = Vector3.one * 1.6f;
        glow.sprite = SpriteFactory.Glow();
        glow.sortingOrder = 12;
        var torch = torchTemplate.AddComponent<Torch>();
        torch.flame = flame;
        torch.glow = glow;
    }

    GameObject Spawn(GameObject template, Vector2Int cell, string name)
    {
        var go = Instantiate(template, CellToWorld(cell), Quaternion.identity, root);
        go.name = name + " (" + cell.x + "," + cell.y + ")";
        go.SetActive(true);
        return go;
    }

    static Tile GetTile(Sprite s)
    {
        Tile t;
        if (!tileCache.TryGetValue(s.name, out t) || t == null)
        {
            t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = s;
            t.colliderType = Tile.ColliderType.Grid;
            tileCache[s.name] = t;
        }
        return t;
    }

    // =====================================================================
    // KURULUM
    // =====================================================================
    public void Clear()
    {
        if (root != null) Destroy(root.gameObject);
        root = null;
        doors.Clear(); boxes.Clear(); levers.Clear(); signs.Clear(); collectibles.Clear();
        plates.Clear(); traps.Clear(); guards.Clear();
        exitZone = null;
        Player = null;
    }

    public static string[] ReadLevelFile(int index)
    {
        var asset = Resources.Load<TextAsset>("Levels/level" + index);
        if (asset == null) return null;
        return asset.text.Replace("\r", "").Split('\n');
    }

    static int totalCrystalsCache = -1;

    /// Tüm bölüm dosyalarındaki kristal sayısının toplamı (final ekranı için).
    public static int TotalCrystalsInGame()
    {
        if (totalCrystalsCache >= 0) return totalCrystalsCache;
        int total = 0;
        for (int i = 1; i <= GameManager.LevelCount; i++)
        {
            var lines = ReadLevelFile(i);
            if (lines == null) continue;
            bool inMap = false;
            foreach (var line in lines)
            {
                if (inMap) { foreach (char ch in line) if (ch == '*') total++; }
                else if (line.StartsWith("map:", System.StringComparison.Ordinal)) inMap = true;
            }
        }
        totalCrystalsCache = total;
        return total;
    }

    public void Build(int index)
    {
        Clear();
        string[] lines = ReadLevelFile(index);
        if (lines == null) { Debug.LogError("Bölüm bulunamadı: " + index); return; }

        var rows = new List<string>();
        var signTexts = new List<string>();
        bool inMap = false;
        LevelName = "Bölüm " + index;
        Goal = "";
        foreach (var line in lines)
        {
            if (inMap) { if (line.Length > 0) rows.Add(line); continue; }
            if (line.StartsWith("name:", System.StringComparison.Ordinal)) LevelName = line.Substring(5).Trim();
            else if (line.StartsWith("goal:", System.StringComparison.Ordinal)) Goal = line.Substring(5).Trim();
            else if (line.StartsWith("sign:", System.StringComparison.Ordinal)) signTexts.Add(line.Substring(5).Trim());
            else if (line.StartsWith("map:", System.StringComparison.Ordinal)) inMap = true;
        }

        Height = rows.Count;
        Width = 0;
        foreach (var r in rows) Width = Mathf.Max(Width, r.Length);
        map = new char[Width, Height];
        for (int row = 0; row < Height; row++)
            for (int x = 0; x < Width; x++)
                map[x, Height - 1 - row] = x < rows[row].Length ? rows[row][x] : ' ';

        LevelTime = 0f;
        CrystalCount = 0;
        root = new GameObject("Level " + index + " - " + LevelName).transform;

        BuildTilemaps();

        float guardSpeed = 2.3f + index * 0.15f;
        int signIndex = 0;
        // Tabelalar satır satır (yukarıdan aşağı) sırayla numaralanır
        for (int y = Height - 1; y >= 0; y--)
        {
            for (int x = 0; x < Width; x++)
            {
                var cell = new Vector2Int(x, y);
                char ch = map[x, y];
                switch (ch)
                {
                    case 'P':
                        Player = Spawn(playerTemplate, cell, "Player").GetComponent<PlayerController>();
                        Player.Init(cell);
                        break;
                    case 'k': case 'b': case 'r':
                        SpawnItem(cell, Collectible.Kind.Key, ch == 'k' ? 0 : ch == 'b' ? 1 : 2);
                        break;
                    case '*':
                        SpawnItem(cell, Collectible.Kind.Crystal, 0);
                        CrystalCount++;
                        break;
                    case '+':
                        SpawnItem(cell, Collectible.Kind.Potion, 0);
                        break;
                    case 'K': case 'B': case 'R':
                        SpawnDoor(cell, DoorController.DoorType.KeyDoor, ch == 'K' ? 0 : ch == 'B' ? 1 : 2, 0);
                        break;
                    case '!': case '@':
                        SpawnDoor(cell, DoorController.DoorType.PlateGate, 0, ch == '!' ? 1 : 2);
                        break;
                    case '%':
                        SpawnDoor(cell, DoorController.DoorType.LeverGate, 0, 0);
                        break;
                    case '1': case '2':
                    {
                        var p = Spawn(plateTemplate, cell, "Plate").GetComponent<PressurePlate>();
                        p.group = ch == '1' ? 1 : 2;
                        p.Cell = cell;
                        p.Init();
                        plates.Add(p);
                        break;
                    }
                    case 'C':
                    {
                        var b = Spawn(boxTemplate, cell, "Box").GetComponent<PushableBox>();
                        b.GetComponent<SpriteRenderer>().sprite = SpriteFactory.Box();
                        b.Place(cell);
                        boxes[cell] = b;
                        break;
                    }
                    case '^': case 'v':
                    {
                        var tr = Spawn(trapTemplate, cell, "Spikes").GetComponent<TrapController>();
                        tr.Cell = cell;
                        tr.phaseOffset = ch == '^' ? 0f : 0.5f;
                        tr.Tick(0f);
                        traps.Add(tr);
                        break;
                    }
                    case 'g': case 'h':
                    {
                        var gd = Spawn(guardTemplate, cell, "Guard").GetComponent<EnemyPatrol>();
                        gd.speed = guardSpeed;
                        gd.Init(cell, ch == 'g');
                        guards.Add(gd);
                        break;
                    }
                    case 'L':
                    {
                        var lv = Spawn(leverTemplate, cell, "Lever").GetComponent<Lever>();
                        lv.Cell = cell;
                        lv.Init();
                        levers[cell] = lv;
                        break;
                    }
                    case '?':
                    {
                        var s = Spawn(signTemplate, cell, "Sign").GetComponent<HintSign>();
                        s.Cell = cell;
                        s.text = signIndex < signTexts.Count ? signTexts[signIndex] : "";
                        signIndex++;
                        signs[cell] = s;
                        break;
                    }
                    case 'E':
                    {
                        var go = Spawn(exitTemplate, cell, "Exit");
                        exitZone = go.GetComponent<ExitZone>();
                        exitZone.Cell = cell;
                        var glow = new GameObject("ExitGlow").AddComponent<SpriteRenderer>();
                        glow.transform.SetParent(go.transform, false);
                        glow.transform.localScale = Vector3.one * 2.2f;
                        glow.sprite = SpriteFactory.Glow();
                        glow.sortingOrder = 11;
                        exitZone.Init(glow);
                        break;
                    }
                }
            }
        }
    }

    void SpawnItem(Vector2Int cell, Collectible.Kind kind, int color)
    {
        var c = Spawn(itemTemplate, cell, kind.ToString()).GetComponent<Collectible>();
        c.kind = kind;
        c.keyColor = color;
        c.Cell = cell;
        c.Init();
        collectibles[cell] = c;
    }

    void SpawnDoor(Vector2Int cell, DoorController.DoorType type, int color, int group)
    {
        var d = Spawn(doorTemplate, cell, type.ToString()).GetComponent<DoorController>();
        d.type = type;
        d.keyColor = color;
        d.group = group;
        d.Cell = cell;
        d.Init();
        doors[cell] = d;
    }

    void BuildTilemaps()
    {
        var gridGo = new GameObject("Grid");
        gridGo.transform.SetParent(root, false);
        gridGo.AddComponent<Grid>();

        var floorGo = new GameObject("Floor");
        floorGo.transform.SetParent(gridGo.transform, false);
        var floor = floorGo.AddComponent<Tilemap>();
        floorGo.AddComponent<TilemapRenderer>().sortingOrder = 0;

        var wallGo = new GameObject("Walls");
        wallGo.transform.SetParent(gridGo.transform, false);
        var walls = wallGo.AddComponent<Tilemap>();
        wallGo.AddComponent<TilemapRenderer>().sortingOrder = 1;
        wallGo.AddComponent<TilemapCollider2D>();

        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                char ch = map[x, y];
                var pos = new Vector3Int(x, y, 0);
                if (ch == ' ') continue;
                int variant = (int)((uint)(x * 73856093 ^ y * 19349663) % 4);
                if (IsWallChar(ch))
                {
                    bool face = IsFloorCell(x, y - 1);
                    int mask = 0;
                    if (IsFloorCell(x, y + 1)) mask |= 1;
                    if (IsFloorCell(x - 1, y)) mask |= 4;
                    if (IsFloorCell(x + 1, y)) mask |= 8;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            if ((dx != 0 || dy != 0) && IsFloorCell(x + dx, y + dy)) mask |= 16;
                    walls.SetTile(pos, GetTile(SpriteFactory.Wall(face, variant, mask)));
                    if (ch == 't' && face)
                    {
                        var torch = Instantiate(torchTemplate, CellToWorld(new Vector2Int(x, y)), Quaternion.identity, root);
                        torch.SetActive(true);
                    }
                }
                else
                {
                    bool shadow = y < Height - 1 && IsWallChar(map[x, y + 1]);
                    floor.SetTile(pos, GetTile(SpriteFactory.Floor(variant, shadow)));
                }
            }
    }

    static bool IsWallChar(char c) { return c == '#' || c == 't'; }

    bool IsFloorCell(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height) return false;
        char c = map[x, y];
        return c != ' ' && !IsWallChar(c);
    }

    // =====================================================================
    // IZGARA SORGULARI
    // =====================================================================
    bool InBounds(Vector2Int c) { return c.x >= 0 && c.y >= 0 && c.x < Width && c.y < Height; }

    bool StaticSolid(Vector2Int c)
    {
        if (!InBounds(c)) return true;
        char ch = map[c.x, c.y];
        return ch == '#' || ch == 't' || ch == ' ';
    }

    public DoorController GetDoor(Vector2Int c) { DoorController d; doors.TryGetValue(c, out d); return d; }
    public Lever GetLever(Vector2Int c) { Lever l; levers.TryGetValue(c, out l); return l; }
    public PushableBox GetBox(Vector2Int c) { PushableBox b; boxes.TryGetValue(c, out b); return b; }

    public bool IsBlockedForPlayer(Vector2Int c)
    {
        if (StaticSolid(c)) return true;
        var d = GetDoor(c);
        if (d != null && !d.IsOpen) return true;
        if (levers.ContainsKey(c) || signs.ContainsKey(c)) return true;
        return false;
    }

    public bool CanBoxEnter(Vector2Int c)
    {
        if (!InBounds(c)) return false;
        char ch = map[c.x, c.y];
        if (".PCgh12".IndexOf(ch) < 0) return false;
        if (boxes.ContainsKey(c) || collectibles.ContainsKey(c)) return false;
        if (Player != null && Player.Cell == c) return false;
        Vector3 w = CellToWorld(c);
        foreach (var g in guards)
            if (g != null && (g.Cell == c || Vector2.Distance(g.transform.position, w) < 0.9f)) return false;
        return true;
    }

    public void MoveBox(PushableBox box, Vector2Int to, float speed)
    {
        boxes.Remove(box.Cell);
        box.PushTo(to, speed);
        boxes[to] = box;
    }

    public bool IsBlockedForGuard(Vector2Int c, EnemyPatrol self)
    {
        if (StaticSolid(c)) return true;
        var d = GetDoor(c);
        if (d != null && !d.IsOpen) return true;
        if (boxes.ContainsKey(c) || levers.ContainsKey(c) || signs.ContainsKey(c)) return true;
        if (exitZone != null && exitZone.Cell == c) return true;
        foreach (var g in guards)
            if (g != null && g != self && g.Cell == c) return true;
        return false;
    }

    public void RemoveCollectible(Collectible c) { collectibles.Remove(c.Cell); }

    public void OpenLeverGates()
    {
        foreach (var d in doors.Values)
            if (d.type == DoorController.DoorType.LeverGate) d.SetOpen(true);
    }

    // =====================================================================
    // KARE GÜNCELLEMESİ: tuzaklar, plakalar, geçitler
    // =====================================================================
    void Update()
    {
        if (root == null || GameManager.Instance == null || GameManager.Instance.State != GameManager.GameState.Playing) return;
        LevelTime += Time.deltaTime;

        bool trapSound = false;
        foreach (var tr in traps)
        {
            bool activated = tr.Tick(LevelTime);
            if (activated && Player != null && Vector2.Distance(tr.transform.position, Player.transform.position) < 6f)
                trapSound = true;
        }
        if (trapSound) AudioManager.Instance.Play(AudioManager.Sfx.Trap, 0.35f, 0.25f);

        // Plakalar: kutu ya da oyuncu üzerindeyse basılı
        foreach (var p in plates)
        {
            bool pressed = boxes.ContainsKey(p.Cell) || (Player != null && Player.Cell == p.Cell);
            p.SetPressed(pressed);
        }

        // Plaka geçitleri: gruptaki bütün plakalar basılıysa açık
        foreach (var d in doors.Values)
        {
            if (d.type != DoorController.DoorType.PlateGate) continue;
            bool any = false, all = true;
            foreach (var p in plates)
            {
                if (p.group != d.group) continue;
                any = true;
                if (!p.Pressed) all = false;
            }
            bool open = any && all;
            bool occupied = Player != null && (Player.Cell == d.Cell || Vector2.Distance(Player.transform.position, d.transform.position) < 0.95f);
            foreach (var g in guards)
                if (g != null && (g.Cell == d.Cell || Vector2.Distance(g.transform.position, d.transform.position) < 0.95f)) occupied = true;
            d.SetOpen(open, occupied);
        }
    }

    /// Oyuncunun yakınındaki tabela / etkileşim ipuçlarını arayüze iletir.
    public void UpdatePlayerContext(PlayerController p)
    {
        if (UIManager.Instance == null) return;
        string hint = null;
        foreach (var s in signs.Values)
        {
            if (Mathf.Abs(s.Cell.x - p.Cell.x) <= 1 && Mathf.Abs(s.Cell.y - p.Cell.y) <= 1) { hint = s.text; break; }
        }
        string prompt = null;
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        foreach (var d in dirs)
        {
            var door = GetDoor(p.Cell + d);
            if (door != null && !door.IsOpen && door.type == DoorController.DoorType.KeyDoor)
            {
                bool has = GameManager.Instance.Keys[door.keyColor] > 0;
                prompt = has ? "[E] " + DoorController.ColorNames[door.keyColor] + " kapıyı aç"
                             : DoorController.ColorNames[door.keyColor] + " anahtar gerekli";
                break;
            }
            var lever = GetLever(p.Cell + d);
            if (lever != null && !lever.Pulled) { prompt = "[E] Kolu çek"; break; }
        }
        UIManager.Instance.SetContext(hint, prompt);
    }

    /// Menü arka planı için oyuncuyu gizler.
    public void HidePlayer()
    {
        if (Player != null) Player.gameObject.SetActive(false);
    }
}
