using UnityEngine;

/// Tek bir parçacık: hareket eder, solar, ömrü bitince kendini yok eder.
public class Particle : MonoBehaviour
{
    public Vector2 velocity;
    public float life = 0.5f;
    float age;
    SpriteRenderer sr;

    void Awake() { sr = GetComponent<SpriteRenderer>(); }

    void Update()
    {
        age += Time.deltaTime;
        velocity *= 1f - Time.deltaTime * 4f;
        transform.position += (Vector3)(velocity * Time.deltaTime);
        var c = sr.color;
        c.a = 1f - age / life;
        sr.color = c;
        if (age >= life) Destroy(gameObject);
    }
}
