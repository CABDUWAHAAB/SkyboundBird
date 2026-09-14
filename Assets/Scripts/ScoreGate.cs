using UnityEngine;

public sealed class ScoreGate : MonoBehaviour
{
    bool counted;

    void OnTriggerEnter(Collider other)
    {
        if (counted || !other.TryGetComponent<BirdController>(out _)) return;
        counted = true;
        FindAnyObjectByType<GameManager>()?.AddScore();
    }
}
