using UnityEngine;

/// <summary>
/// Devriye muhafızı (GDD 2.4). Bölüm başında LevelLoader tarafından Instantiate edilir.
/// Yatay ya da dikey eksende iki nokta (duvar/engel) arasında sürekli gidip gelir.
/// Oyuncuya dokunursa 1 can eksiltir (temas PlayerController'daki trigger ile algılanır).
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class EnemyPatrol : MonoBehaviour
{
    public bool horizontal = true;
    public float speed = 2.6f;
    public Vector2Int Cell;        // şu an bulunduğu / ilerlediği kare
    public Vector2Int dir;

    Vector3 from, to;
    float t = 1f;
    float wait;
    float animTime;
    SpriteRenderer sr;

    void Awake() { sr = GetComponent<SpriteRenderer>(); }

    public void Init(Vector2Int cell, bool isHorizontal)
    {
        horizontal = isHorizontal;
        Cell = cell;
        dir = horizontal ? Vector2Int.right : Vector2Int.down;
        transform.position = LevelLoader.CellToWorld(cell);
        from = to = transform.position;
        t = 1f;
        UpdateSprite();
    }

    void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.State != GameManager.GameState.Playing) return;
        animTime += Time.deltaTime;

        if (t < 1f)
        {
            t = Mathf.Min(1f, t + Time.deltaTime * speed);
            transform.position = Vector3.Lerp(from, to, t);
            UpdateSprite();
            return;
        }

        if (wait > 0f) { wait -= Time.deltaTime; UpdateSprite(); return; }

        var level = LevelLoader.Instance;
        Vector2Int next = Cell + dir;
        if (level.IsBlockedForGuard(next, this))
        {
            dir = -dir;
            next = Cell + dir;
            wait = 0.25f;                       // dönüşte kısa bekleme: oyuncuya gözlem fırsatı
            if (level.IsBlockedForGuard(next, this)) { dir = -dir; wait = 0.5f; }
            UpdateSprite();
            return;
        }
        from = transform.position;
        Cell = next;
        to = LevelLoader.CellToWorld(next);
        t = 0f;
    }

    void UpdateSprite()
    {
        int d = dir.x > 0 ? 2 : dir.x < 0 ? 3 : dir.y > 0 ? 1 : 0;
        int frame = t < 1f ? (Mathf.FloorToInt(animTime * 6f) % 2 == 0 ? 1 : 2) : 0;
        sr.sprite = SpriteFactory.Character(true, d, frame);
    }
}
