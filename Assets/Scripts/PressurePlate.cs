using UnityEngine;

/// <summary>
/// Basınç plakası (GDD 2.3). Oyuncu veya itilebilir kutu üzerindeyken basılı sayılır.
/// Aynı gruptaki tüm plakalar basılıysa o grubun geçitleri açılır (LevelLoader kontrol eder).
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class PressurePlate : MonoBehaviour
{
    public int group = 1;
    public Vector2Int Cell;
    public bool Pressed { get; private set; }

    SpriteRenderer sr;

    void Awake() { sr = GetComponent<SpriteRenderer>(); }

    public void Init() { sr.sprite = SpriteFactory.Plate(group, false); }

    public void SetPressed(bool pressed)
    {
        if (pressed == Pressed) return;
        Pressed = pressed;
        sr.sprite = SpriteFactory.Plate(group, pressed);
        AudioManager.Instance.Play(AudioManager.Sfx.Plate, 0.9f, 0.05f);
    }
}
