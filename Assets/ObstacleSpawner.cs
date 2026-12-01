using System;
using System.Collections;
using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    [SerializeField] private GameObject obstaclePrefab;
    public float spawnInterval; //in secs
    public float minimumScale = 0.75f;
    public float maximumScale = 1.5f;
    private float spawnRadius = 4.8f;

    public IEnumerator SpawnObstacle(EnemySpawner enemySpawner)
    {   
        if (obstaclePrefab == null || obstaclePrefab.GetComponent<MushroomObstacle>() == null)
        {
            Debug.LogError("ObstacleSpawner needs an obstacle prefab with a MushroomObstacle component.", this);
            yield break;
        }

        while (true)
    {
        Vector2 randomOffset = UnityEngine.Random.insideUnitCircle * spawnRadius;

        GameObject obstacle = Instantiate(obstaclePrefab, randomOffset, Quaternion.identity);
        obstacle.GetComponent<MushroomObstacle>().Initialize(enemySpawner);

        float randomScale = UnityEngine.Random.Range(minimumScale, maximumScale);
        obstacle.transform.localScale *= randomScale;

        yield return new WaitForSeconds(spawnInterval);
    }
    }
}
