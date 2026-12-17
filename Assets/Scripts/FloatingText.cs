using UnityEngine;
using UnityEngine.UI;

/// Uçan yazı: UI Text'i dünya konumuna göre konumlandırır, yukarı süzülüp kaybolur.
public class FloatingText : MonoBehaviour
{
    public Vector3 worldPos;
    public float life = 1.2f;
    float age;
    Text text;
    RectTransform rt;
    Color baseColor;

    public void Init(Text t, Vector3 pos)
    {
        text = t; worldPos = pos; rt = (RectTransform)transform; baseColor = t.color;
        Place();
    }

    void Place()
    {
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 sp = cam.WorldToScreenPoint(worldPos + new Vector3(0f, 0.6f + age * 0.9f, 0f));
        var canvasRt = (RectTransform)rt.parent;
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, sp, null, out local);
        rt.anchoredPosition = local;
    }

    void Update()
    {
        age += Time.deltaTime;
        Place();
        var c = baseColor;
        c.a = Mathf.Clamp01(1.5f - age / life * 1.5f + 0.5f);
        text.color = c;
        if (age >= life) Destroy(gameObject);
    }
}
