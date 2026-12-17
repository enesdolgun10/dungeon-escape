using UnityEngine;

/// <summary>
/// Toplanabilir nesneler: anahtar, kristal, sağlık iksiri (GDD 2.3 - 2.4).
/// Oyuncu temas edince (OnTriggerEnter2D -> PlayerController) otomatik alınır ve Destroy ile yok edilir.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class Collectible : MonoBehaviour
{
    public enum Kind { Key, Crystal, Potion }

    public Kind kind;
    public int keyColor;
    public Vector2Int Cell;

    SpriteRenderer sr;
    Vector3 basePos;
    float phase;

    void Awake() { sr = GetComponent<SpriteRenderer>(); }

    public void Init()
    {
        basePos = transform.position;
        phase = Random.value * 6f;
        if (kind == Kind.Key) sr.sprite = SpriteFactory.Key(keyColor);
        else if (kind == Kind.Potion) sr.sprite = SpriteFactory.Potion();
        else sr.sprite = SpriteFactory.Crystal(0);
    }

    void Update()
    {
        phase += Time.deltaTime;
        transform.position = basePos + new Vector3(0f, Mathf.Sin(phase * 3f) * 0.06f, 0f);
        if (kind == Kind.Crystal)
            sr.sprite = SpriteFactory.Crystal(Mathf.FloorToInt(phase * 2.5f) % 4 == 0 ? 1 : 0);
    }

    /// Toplanırsa true döner.
    public bool Collect(PlayerController player)
    {
        var gm = GameManager.Instance;
        var am = AudioManager.Instance;
        switch (kind)
        {
            case Kind.Key:
                gm.Keys[keyColor]++;
                am.Play(AudioManager.Sfx.Key);
                Effects.Burst(transform.position, SpriteFactory.KeyColor(keyColor), 12);
                Effects.FloatText(transform.position, DoorController.ColorNames[keyColor] + " anahtar!", SpriteFactory.KeyColor(keyColor));
                break;
            case Kind.Crystal:
                gm.AddCrystal();
                am.Play(AudioManager.Sfx.Crystal);
                Effects.Burst(transform.position, SpriteFactory.Cyan, 12);
                Effects.FloatText(transform.position, "+20", SpriteFactory.Cyan);
                break;
            case Kind.Potion:
                if (player.Health >= GameManager.MaxHealth)
                {
                    Effects.FloatText(transform.position, "Canın zaten dolu", Color.white, 0.4f);
                    return false;
                }
                player.Heal(1);
                am.Play(AudioManager.Sfx.Potion);
                Effects.Burst(transform.position, SpriteFactory.Red, 12);
                Effects.FloatText(transform.position, "+1 Can", SpriteFactory.RedLight);
                break;
        }
        LevelLoader.Instance.RemoveCollectible(this);
        Destroy(gameObject);
        return true;
    }
}
