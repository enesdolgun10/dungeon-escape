using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Görsel geri bildirim efektleri. Parçacıklar ve uçan yazılar çalışma anında
/// Instantiate edilir ve ömürleri dolunca Destroy ile yok edilir (obje yaratma / yok etme).
/// </summary>
public class Effects : MonoBehaviour
{
    static GameObject particleTemplate;

    /// Renkli parçacık patlaması (anahtar, kristal, hasar vb.)
    public static void Burst(Vector3 pos, Color color, int count)
    {
        if (particleTemplate == null)
        {
            particleTemplate = new GameObject("ParticleTemplate");
            particleTemplate.SetActive(false);
            var sr = particleTemplate.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteFactory.Pixel();
            sr.sortingOrder = 20;
            particleTemplate.AddComponent<Particle>();
            DontDestroyOnLoad(particleTemplate);
        }
        Transform parent = LevelLoader.Instance != null ? LevelLoader.Instance.Root : null;
        for (int i = 0; i < count; i++)
        {
            var go = Instantiate(particleTemplate, pos, Quaternion.identity, parent);
            go.SetActive(true);
            var p = go.GetComponent<Particle>();
            float ang = Random.value * Mathf.PI * 2f;
            float spd = 2f + Random.value * 3f;
            p.velocity = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * spd;
            p.life = 0.35f + Random.value * 0.35f;
            go.GetComponent<SpriteRenderer>().color = color;
            go.transform.localScale = Vector3.one * (0.1f + Random.value * 0.1f);
        }
    }

    /// Dünya konumunda yukarı süzülen yazı (UI üzerinde).
    public static void FloatText(Vector3 worldPos, string text, Color color, float scale = 1f)
    {
        if (UIManager.Instance == null) return;
        UIManager.Instance.SpawnFloatingText(worldPos, text, color, scale);
    }
}
