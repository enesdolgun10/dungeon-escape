using UnityEngine;

/// <summary>
/// Bölüm çıkışı (merdiven). Oyuncu güvenle girdiğinde GameManager bölümü tamamlar.
/// Parlayan ışık efekti çıkışı uzaktan fark edilir kılar.
/// </summary>
public class ExitZone : MonoBehaviour
{
    public Vector2Int Cell;
    SpriteRenderer glow;
    bool used;

    public void Init(SpriteRenderer glowRenderer)
    {
        glow = glowRenderer;
    }

    void Update()
    {
        if (glow != null)
        {
            float a = 0.25f + 0.15f * Mathf.Sin(Time.time * 3f);
            glow.color = new Color(1f, 0.85f, 0.4f, a);
        }
    }

    public void Reach()
    {
        if (used) return;
        used = true;
        GameManager.Instance.OnExitReached();
    }
}
