using UnityEngine;

/// <summary>
/// Kol / buton (GDD 2.5 - Bölüm 2 "butonu kullan"). Oyuncu yanındayken E'ye basınca çekilir
/// ve bölümdeki tüm kol geçitlerini (mor işaretli) kalıcı olarak açar.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class Lever : MonoBehaviour
{
    public Vector2Int Cell;
    public bool Pulled { get; private set; }
    SpriteRenderer sr;

    void Awake() { sr = GetComponent<SpriteRenderer>(); }
    public void Init() { sr.sprite = SpriteFactory.Lever(false); }

    public bool Pull()
    {
        if (Pulled) return false;
        Pulled = true;
        sr.sprite = SpriteFactory.Lever(true);
        AudioManager.Instance.Play(AudioManager.Sfx.Lever);
        Effects.FloatText(transform.position, "Geçit açıldı!", SpriteFactory.Purple);
        LevelLoader.Instance.OpenLeverGates();
        return true;
    }
}
