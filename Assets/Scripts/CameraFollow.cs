using UnityEngine;

/// <summary>
/// Üstten görünüm ortografik kamera (GDD 1.4). Oyuncuyu yumuşakça takip eder,
/// bölüm sınırları dışına taşmaz, hasar alınca kısa süre sarsılır.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float smooth = 8f;
    public float orthoSize = 9f;

    Camera cam;
    Rect bounds;
    float shake;

    void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = orthoSize;
        cam.backgroundColor = new Color(0.05f, 0.045f, 0.07f);
        cam.clearFlags = CameraClearFlags.SolidColor;
    }

    public void SetBounds(int width, int height)
    {
        // HUD için üstte ve altta pay bırakılır
        bounds = new Rect(0f, -1.5f, width, height + 3f);
    }

    public void SnapToTarget()
    {
        if (target == null) return;
        transform.position = Clamp(target.position);
    }

    public void Shake(float amount) { shake = Mathf.Max(shake, amount); }

    Vector3 Clamp(Vector3 p)
    {
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        float x = bounds.width <= halfW * 2f ? bounds.center.x : Mathf.Clamp(p.x, bounds.xMin + halfW, bounds.xMax - halfW);
        float y = bounds.height <= halfH * 2f ? bounds.center.y : Mathf.Clamp(p.y, bounds.yMin + halfH, bounds.yMax - halfH);
        return new Vector3(x, y, -10f);
    }

    void LateUpdate()
    {
        if (target == null) return;
        Vector3 goal = Clamp(target.position);
        Vector3 p = Vector3.Lerp(transform.position, goal, 1f - Mathf.Exp(-smooth * Time.unscaledDeltaTime));
        if (shake > 0f)
        {
            shake = Mathf.Max(0f, shake - Time.unscaledDeltaTime * 1.5f);
            p += (Vector3)(Random.insideUnitCircle * shake * 0.5f);
        }
        p.z = -10f;
        transform.position = p;
    }
}
