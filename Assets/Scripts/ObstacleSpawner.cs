using System.Collections;
using UnityEngine;

public sealed class ObstacleSpawner : MonoBehaviour
{
    const float FirstObstacleDistance = 20f;

    [SerializeField] GameObject[] obstacleVariants;
    [SerializeField] float speed = 8f;
    [SerializeField] float spawnInterval = 2.5f;
    [SerializeField] float spawnDistance = 65f;
    [SerializeField] Color firstColor = new(0.18f, 0.78f, 0.85f);
    [SerializeField] Color secondColor = new(1f, 0.5f, 0.32f);

    GameManager game;
    Coroutine spawnRoutine;
    int spawned;
    int lastVariant = -1;

    public float Speed => speed;

    void Awake()
    {
        game = FindAnyObjectByType<GameManager>();
        // Continue the rhythm of SpawnLoop: one obstacle every speed * spawnInterval metres.
        float spacing = speed * spawnInterval;
        for (float z = spawnDistance - spacing * Mathf.Floor((spawnDistance - FirstObstacleDistance) / spacing); z <= spawnDistance + 0.01f; z += spacing)
            SpawnAt(z);
    }

    public void StartSpawning()
    {
        if (spawnRoutine == null) spawnRoutine = StartCoroutine(SpawnLoop());
    }

    public void StopSpawning()
    {
        if (spawnRoutine != null) StopCoroutine(spawnRoutine);
        spawnRoutine = null;
    }

    IEnumerator SpawnLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);
            SpawnAt(spawnDistance);
        }
    }

    void SpawnAt(float z)
    {
        if (obstacleVariants == null || obstacleVariants.Length == 0) return;
        // Random, but never the same gap twice in a row.
        int variant = Random.Range(0, obstacleVariants.Length);
        if (variant == lastVariant) variant = (variant + 1) % obstacleVariants.Length;
        lastVariant = variant;
        GameObject obstacle = Instantiate(obstacleVariants[variant], new Vector3(0f, 0f, z), Quaternion.identity, transform);
        obstacle.GetComponent<ObstacleMover>().Configure(speed, game, spawned++ % 2 == 0 ? firstColor : secondColor);
    }
}
