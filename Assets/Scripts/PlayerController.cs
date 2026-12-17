using UnityEngine;

/// <summary>
/// Oyuncu kontrolcüsü (GDD 2.2 - 2.3, 5.2).
///  - WASD / ok tuşlarıyla dört yönlü, kare tabanlı yumuşak hareket; duvarlardan geçemez.
///  - Kutuya doğru yürüyünce kutuyu bir kare iter (kutu çekilemez).
///  - E: yakındaki kapı / kol / tabela ile etkileşim.
///  - 3 can; tuzak ya da muhafız teması 1 can eksiltir, ardından 1,5 sn hasar bağışıklığı.
///  - Rigidbody2D (Kinematic) + BoxCollider2D trigger ile toplanabilirler, çıkış, muhafız ve tuzak temasları algılanır.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5.0f;
    public float invulnerableTime = 1.5f;

    public Vector2Int Cell { get; private set; }
    public int Health { get; private set; }
    public Vector2Int Facing { get; private set; }

    SpriteRenderer sr;
    Vector3 from, to;
    float t = 1f;
    float invulnerable;
    float animTime;
    Vector2Int preferredDir;
    bool dead;
    float inputLock;

    public bool IsMoving { get { return t < 1f; } }

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        var rb = gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.useFullKinematicContacts = true;
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        rb.gravityScale = 0f;
        var col = gameObject.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.5f, 0.5f);
    }

    public void Init(Vector2Int cell)
    {
        Cell = cell;
        transform.position = LevelLoader.CellToWorld(cell);
        from = to = transform.position;
        t = 1f;
        Health = GameManager.MaxHealth;
        Facing = Vector2Int.down;
        inputLock = 0.4f;
        LoadAutoPlay();
        UpdateSprite();
    }

    // ---------------------------------------------------------------------
    // Yalnızca test (development) build'i: URL'deki ?auto=d5_w2_e... dizisini
    // her adım bittiğinde sırayla uygular. Bölümlerin baştan sona oynanabildiğini
    // otomatik doğrulamak için kullanılır; yayın sürümünde devre dışıdır.
    // ---------------------------------------------------------------------
    readonly System.Collections.Generic.Queue<char> autoMoves = new System.Collections.Generic.Queue<char>();
    float autoWait;

    void LoadAutoPlay()
    {
        autoMoves.Clear();
        if (!Debug.isDebugBuild) return;
        string url = Application.absoluteURL;
        int i = url.IndexOf("auto=", System.StringComparison.Ordinal);
        if (i < 0) return;
        string seq = url.Substring(i + 5);
        int amp = seq.IndexOf('&');
        if (amp >= 0) seq = seq.Substring(0, amp);
        foreach (var tok in seq.Split('_'))
        {
            if (tok.Length == 0) continue;
            int n = 1;
            if (tok.Length > 1) int.TryParse(tok.Substring(1), out n);
            for (int k = 0; k < n; k++) autoMoves.Enqueue(tok[0]);
        }
        Debug.Log("AUTOPLAY: " + autoMoves.Count + " hamle yüklendi");
    }

    /// Otomatik oynatma etkinse bir hamle uygular ve true döner.
    bool StepAutoPlay()
    {
        if (autoMoves.Count == 0) return false;
        if (autoWait > 0f) { autoWait -= Time.deltaTime; return true; }
        char c = autoMoves.Peek();
        if (c == 'e') { Interact(); autoMoves.Dequeue(); autoWait = 0.15f; return true; }
        Vector2Int dir = c == 'w' ? Vector2Int.up : c == 's' ? Vector2Int.down : c == 'a' ? Vector2Int.left : Vector2Int.right;
        Vector2Int before = Cell;
        TryMove(dir, 0f);
        if (Cell != before) autoMoves.Dequeue();
        else autoWait = 0.05f;   // geçici engel (muhafız, hareket eden kutu): kısa bekle, yeniden dene
        if (autoMoves.Count == 0) Debug.Log("AUTOPLAY: bitti");
        return true;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameManager.GameState.Playing || dead) return;

        if (inputLock > 0f) inputLock -= Time.deltaTime;

        // hasar bağışıklığı: yanıp sönme
        if (invulnerable > 0f)
        {
            invulnerable -= Time.deltaTime;
            sr.enabled = invulnerable <= 0f || Mathf.FloorToInt(invulnerable * 14f) % 2 == 0;
        }
        else sr.enabled = true;

        ReadPreferredDirection();

        if (t < 1f)
        {
            t += Time.deltaTime * moveSpeed;
            if (t >= 1f)
            {
                float over = (t - 1f) / moveSpeed;   // artan süreyle bir sonraki adıma akıcı geçiş
                t = 1f;
                transform.position = to;
                if (inputLock <= 0f && !StepAutoPlay()) TryMoveFromInput(over);
            }
            else transform.position = Vector3.Lerp(from, to, t);
        }
        else if (inputLock <= 0f)
        {
            if (!StepAutoPlay()) TryMoveFromInput(0f);
        }

        if (GameInput.InteractPressed && inputLock <= 0f) Interact();

        animTime += Time.deltaTime;
        UpdateSprite();
        LevelLoader.Instance.UpdatePlayerContext(this);
    }

    void ReadPreferredDirection()
    {
        if (GameInput.UpPressed) preferredDir = Vector2Int.up;
        else if (GameInput.DownPressed) preferredDir = Vector2Int.down;
        else if (GameInput.LeftPressed) preferredDir = Vector2Int.left;
        else if (GameInput.RightPressed) preferredDir = Vector2Int.right;
    }

    Vector2Int HeldDirection()
    {
        bool u = GameInput.Up, d = GameInput.Down, l = GameInput.Left, r = GameInput.Right;
        // en son basılan yön hâlâ basılıysa onu tercih et
        if (preferredDir == Vector2Int.up && u) return Vector2Int.up;
        if (preferredDir == Vector2Int.down && d) return Vector2Int.down;
        if (preferredDir == Vector2Int.left && l) return Vector2Int.left;
        if (preferredDir == Vector2Int.right && r) return Vector2Int.right;
        if (u) return Vector2Int.up;
        if (d) return Vector2Int.down;
        if (l) return Vector2Int.left;
        if (r) return Vector2Int.right;
        return Vector2Int.zero;
    }

    void TryMoveFromInput(float carry)
    {
        Vector2Int dir = HeldDirection();
        if (dir == Vector2Int.zero) return;
        TryMove(dir, carry);
    }

    void TryMove(Vector2Int dir, float carry)
    {
        Facing = dir;
        var level = LevelLoader.Instance;
        Vector2Int target = Cell + dir;

        PushableBox box = level.GetBox(target);
        if (box != null)
        {
            Vector2Int beyond = target + dir;
            if (box.IsMoving || !level.CanBoxEnter(beyond)) return;
            level.MoveBox(box, beyond, moveSpeed);
        }
        else if (level.IsBlockedForPlayer(target))
        {
            return;
        }

        from = transform.position;
        Cell = target;
        to = LevelLoader.CellToWorld(target);
        t = Mathf.Clamp01(carry * moveSpeed);
        transform.position = Vector3.Lerp(from, to, t);
    }

    void Interact()
    {
        var level = LevelLoader.Instance;
        // önce baktığı yöne, sonra çevresine bak
        Vector2Int[] dirs = { Facing, Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        foreach (var d in dirs)
        {
            Vector2Int c = Cell + d;
            var door = level.GetDoor(c);
            if (door != null && door.type == DoorController.DoorType.KeyDoor && !door.IsOpen)
            {
                Facing = d;
                door.TryUnlock(this);
                return;
            }
            var lever = level.GetLever(c);
            if (lever != null && !lever.Pulled)
            {
                Facing = d;
                lever.Pull();
                return;
            }
        }
        foreach (var d in dirs)
        {
            var door = level.GetDoor(Cell + d);
            if (door != null && door.type != DoorController.DoorType.KeyDoor && !door.IsOpen)
            {
                Effects.FloatText(door.transform.position,
                    door.type == DoorController.DoorType.LeverGate ? "Bu geçit bir kolla açılır" : "Plakaya ağırlık gerekli",
                    Color.white, 0.6f);
                AudioManager.Instance.Play(AudioManager.Sfx.Denied, 0.6f);
                return;
            }
        }
    }


    void OnTriggerEnter2D(Collider2D other) { HandleContact(other, true); }
    void OnTriggerStay2D(Collider2D other) { HandleContact(other, false); }

    void HandleContact(Collider2D other, bool enter)
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameManager.GameState.Playing || dead) return;

        var item = other.GetComponent<Collectible>();
        if (item != null && enter) { item.Collect(this); return; }

        var enemy = other.GetComponent<EnemyPatrol>();
        if (enemy != null) { TakeDamage(); return; }

        var trap = other.GetComponent<TrapController>();
        if (trap != null && trap.IsActive)
        {
            // dikenin tam üstünde mi? (köşe teması sayılmaz)
            if (Vector2.Distance(trap.transform.position, transform.position) < 0.6f) TakeDamage();
            return;
        }

        var exit = other.GetComponent<ExitZone>();
        if (exit != null && Vector2.Distance(exit.transform.position, transform.position) < 0.35f)
            exit.Reach();
    }

    public void TakeDamage()
    {
        if (invulnerable > 0f || dead) return;
        if (Debug.isDebugBuild && Application.absoluteURL.Contains("god")) return;   // yalnızca test build'i: ?god ile hasar kapalı
        Health--;
        invulnerable = invulnerableTime;
        AudioManager.Instance.Play(AudioManager.Sfx.Hurt);
        Effects.Burst(transform.position, SpriteFactory.Red, 16);
        var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (cam != null) cam.Shake(0.5f);
        if (Health <= 0)
        {
            dead = true;
            sr.color = new Color(1f, 0.4f, 0.4f);
        }
        GameManager.Instance.OnPlayerDamaged(Health);
    }

    public void Heal(int amount)
    {
        Health = Mathf.Min(GameManager.MaxHealth, Health + amount);
    }

    void UpdateSprite()
    {
        int d = Facing.x > 0 ? 2 : Facing.x < 0 ? 3 : Facing.y > 0 ? 1 : 0;
        int frame = 0;
        if (t < 1f || HeldDirection() != Vector2Int.zero)
            frame = Mathf.FloorToInt(animTime * 8f) % 2 == 0 ? 1 : 2;
        sr.sprite = SpriteFactory.Character(false, d, frame);
    }
}
