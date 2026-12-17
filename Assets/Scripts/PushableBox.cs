using UnityEngine;

/// <summary>
/// İtilebilir kutu (GDD 2.3). Oyuncu kutuya doğru yürüdüğünde, ilerideki kare boşsa kutu bir kare kayar.
/// Kutu çekilemez; köşeye sıkışırsa bölüm R tuşu / duraklatma menüsü ile yeniden başlatılabilir.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class PushableBox : MonoBehaviour
{
    public Vector2Int Cell;
    public float moveSpeed = 6.5f;

    Vector3 from, to;
    float t = 1f;

    public bool IsMoving { get { return t < 1f; } }

    public void Place(Vector2Int cell)
    {
        Cell = cell;
        transform.position = LevelLoader.CellToWorld(cell);
        t = 1f;
    }

    public void PushTo(Vector2Int cell, float speed)
    {
        Cell = cell;
        from = transform.position;
        to = LevelLoader.CellToWorld(cell);
        moveSpeed = speed;
        t = 0f;
        AudioManager.Instance.Play(AudioManager.Sfx.Push, 0.8f);
    }

    void Update()
    {
        if (t >= 1f) return;
        t = Mathf.Min(1f, t + Time.deltaTime * moveSpeed);
        transform.position = Vector3.Lerp(from, to, t);
    }
}
