using UnityEngine;

/// <summary>
/// Kapı ve geçitleri yönetir (GDD 2.3).
///  - KeyDoor  : Renkli kilitli kapı. Oyuncu yanında E'ye basınca uygun anahtar varsa açılır (anahtar harcanır).
///  - PlateGate: Bağlı basınç plakalarının hepsi basılıyken açık kalan demir geçit.
///  - LeverGate: Kol (buton) çekildiğinde kalıcı olarak açılan geçit.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class DoorController : MonoBehaviour
{
    public enum DoorType { KeyDoor, PlateGate, LeverGate }

    public DoorType type;
    public int keyColor;   // 0 altın, 1 mavi, 2 kırmızı (KeyDoor için)
    public int group;      // plaka grubu (PlateGate için)
    public Vector2Int Cell;
    public bool IsOpen { get; private set; }

    SpriteRenderer sr;
    BoxCollider2D col;

    public static readonly string[] ColorNames = { "Altın", "Mavi", "Kırmızı" };

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<BoxCollider2D>();
    }

    public void Init()
    {
        UpdateVisual();
    }

    void UpdateVisual()
    {
        if (type == DoorType.KeyDoor) sr.sprite = SpriteFactory.Door(keyColor, IsOpen);
        else sr.sprite = SpriteFactory.Gate(type == DoorType.LeverGate ? 3 : group, IsOpen);
        if (col != null) col.enabled = !IsOpen;
        sr.sortingOrder = IsOpen ? 2 : 6;
    }

    /// Oyuncu E tuşuna bastığında çağrılır.
    public bool TryUnlock(PlayerController player)
    {
        if (IsOpen || type != DoorType.KeyDoor) return false;
        var gm = GameManager.Instance;
        if (gm.Keys[keyColor] > 0)
        {
            gm.Keys[keyColor]--;
            SetOpen(true);
            AudioManager.Instance.Play(AudioManager.Sfx.Door);
            Effects.Burst(transform.position, SpriteFactory.KeyColor(keyColor), 14);
            Effects.FloatText(transform.position, ColorNames[keyColor] + " kapı açıldı!", SpriteFactory.KeyColor(keyColor));
            return true;
        }
        AudioManager.Instance.Play(AudioManager.Sfx.Denied);
        Effects.FloatText(transform.position, ColorNames[keyColor] + " anahtar gerekli!", new Color(1f, 0.5f, 0.5f));
        return false;
    }

    /// Plaka ve kol geçitleri için. occupied = geçidin üzerinde biri varken kapanmasın.
    public void SetOpen(bool open, bool occupied = false)
    {
        if (open == IsOpen) return;
        if (!open && occupied) return;
        IsOpen = open;
        UpdateVisual();
        if (type != DoorType.KeyDoor)
            AudioManager.Instance.Play(AudioManager.Sfx.Gate, 0.8f, 0.15f);
    }
}
