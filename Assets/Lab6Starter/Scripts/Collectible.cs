using UnityEngine;

/// <summary>Монета, яку персонаж може зібрати.</summary>
[RequireComponent(typeof(Collider2D))]
public class Collectible : MonoBehaviour
{
    [SerializeField] private int points = 1;
    [SerializeField] private float rotationSpeed = 100f;

    private void Reset()
    {
        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    private void Update()
    {
        transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        GameManager manager = FindObjectOfType<GameManager>();
        if (manager != null)
            manager.AddPoints(points);

        Destroy(gameObject);
    }
}
