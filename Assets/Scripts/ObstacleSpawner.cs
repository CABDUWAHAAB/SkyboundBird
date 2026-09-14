using System.Collections;
using UnityEngine;

public sealed class ObstacleSpawner : MonoBehaviour
{
    [SerializeField] GameObject[] obstacleVariants;
    [SerializeField] float speed = 8f;
    [SerializeField] float spawnInterval = 2.3f;
    [SerializeField] float spawnDistance = 42f;
    [SerializeField] Color firstColor = new(0.1f, 0.75f, 0.95f);
    [SerializeField] Color secondColor = new(1f, 0.38f, 0.25f);

    GameManager game;
    Coroutine spawnRoutine;
    int nextVariant;

    void Awake()
    {
        game = FindAnyObjectByType<GameManager>();
        SpawnAt(18f);
        SpawnAt(29f);
        SpawnAt(40f);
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
        int index = nextVariant++ % obstacleVariants.Length;
        GameObject obstacle = Instantiate(obstacleVariants[index], new Vector3(0f, 0f, z), Quaternion.identity, transform);
        obstacle.GetComponent<ObstacleMover>().Configure(speed, game, index % 2 == 0 ? firstColor : secondColor);
    }
}
