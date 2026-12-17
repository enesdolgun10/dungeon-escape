using UnityEngine;

/// <summary>
/// Zamanlı diken tuzağı (GDD 2.4). Belirli bir döngüyle Kapalı -> Uyarı -> Açık durumlarına geçer.
/// Sadece "Açık" durumdayken oyuncuya hasar verir. İki faz grubu (^ ve v) birbirinin tersine çalışır,
/// böylece oyuncu ritmi gözlemleyip güvenli anı seçmek zorundadır.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class TrapController : MonoBehaviour
{
    public enum TrapState { Down, Warning, Up }

    [Tooltip("Döngü içindeki faz kayması (0..1)")]
    public float phaseOffset;
    public float cycle = 2.6f;      // toplam döngü süresi (sn)
    public float upTime = 1.0f;     // açık kalma süresi
    public float warnTime = 0.5f;   // açılmadan önceki uyarı süresi

    public Vector2Int Cell;
    public TrapState State { get; private set; }
    public bool IsActive { get { return State == TrapState.Up; } }

    SpriteRenderer sr;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    /// LevelLoader her karede çağırır. Durum değiştiyse true döner (ses için).
    public bool Tick(float levelTime)
    {
        float t = Mathf.Repeat(levelTime / cycle + phaseOffset, 1f) * cycle;
        TrapState next;
        if (t < upTime) next = TrapState.Up;
        else if (t > cycle - warnTime) next = TrapState.Warning;
        else next = TrapState.Down;

        bool becameActive = next == TrapState.Up && State != TrapState.Up;
        if (next != State || sr.sprite == null)
        {
            State = next;
            sr.sprite = SpriteFactory.Spikes(State == TrapState.Up ? 2 : State == TrapState.Warning ? 1 : 0);
        }
        // uyarı sırasında yanıp sönme
        if (State == TrapState.Warning)
            sr.color = (Mathf.FloorToInt(levelTime * 12f) % 2 == 0) ? Color.white : new Color(1f, 0.6f, 0.6f);
        else
            sr.color = Color.white;
        return becameActive;
    }
}
