using UnityEngine;

/// <summary>Duvar meşalesi: alev animasyonu ve titreyen ışık halkası (atmosfer).</summary>
public class Torch : MonoBehaviour
{
    public SpriteRenderer flame;
    public SpriteRenderer glow;
    float seed;

    void Start() { seed = Random.value * 10f; }

    void Update()
    {
        float t = Time.time + seed;
        if (flame != null) flame.sprite = SpriteFactory.TorchFlame(Mathf.FloorToInt(t * 6f) % 2);
        if (glow != null)
        {
            float f = 0.22f + 0.05f * Mathf.Sin(t * 7f) + 0.03f * Mathf.Sin(t * 17f);
            glow.color = new Color(1f, 0.6f, 0.25f, f);
        }
    }
}
