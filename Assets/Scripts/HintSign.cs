using UnityEngine;

/// <summary>
/// Yol gösteren tabela. Oyuncu yanına geldiğinde ekranın altında ipucu metni gösterilir
/// (GDD 2.4 - Görev metni / yönlendirme).
/// </summary>
public class HintSign : MonoBehaviour
{
    public Vector2Int Cell;
    [TextArea] public string text;
}
