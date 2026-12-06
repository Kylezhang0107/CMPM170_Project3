using System;
using System.Collections;
using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    [SerializeField] private GameObject obstaclePrefab;
    public float spawnInterval; //in secs
    public float minimumScale = 0.5f;
    public float maximumScale = 2f;
    [SerializeField, Range(0, 100)] private int maxCoveragePercent = 60;
    private const float SpawnRadiusRatio = 4.8f / 6.8f;

    public float maximumObstacles = 20;
    public int totalObstaclesSpawned = 0;

    public void Update()
    {
    }

    public IEnumerator SpawnObstacle(EnemySpawner enemySpawner)
    {
        CircleCollider2D prefabCollider = obstaclePrefab != null
            ? obstaclePrefab.GetComponent<CircleCollider2D>()
            : null;
        if (prefabCollider == null || obstaclePrefab.GetComponent<MushroomObstacle>() == null)
        {
            Debug.LogError("ObstacleSpawner needs an obstacle prefab with MushroomObstacle and CircleCollider2D components.", this);
            yield break;
        }

        if (spawnInterval <= 0f || minimumScale <= 0f || maximumScale < minimumScale ||
            maxCoveragePercent < 0 || maxCoveragePercent > 100)
        {
            Debug.LogError("ObstacleSpawner has invalid spawn interval, scale, or coverage settings.", this);
            yield break;
        }

        while (true)
        {
            Vector2 randomOffset = PolygonPath.Center +
                UnityEngine.Random.insideUnitCircle * (PolygonPath.Radius * SpawnRadiusRatio);
            if (!PolygonPath.ContainsPoint(randomOffset))
            {
                yield return null;
                continue;
            }

            double occupiedArea = 0d;
            foreach (GameObject existing in GameObject.FindGameObjectsWithTag("Obstacle"))
            {
                CircleCollider2D collider = existing.GetComponent<CircleCollider2D>();
                if (collider == null)
                {
                    Debug.LogError("An Obstacle is missing its CircleCollider2D.", existing);
                    yield break;
                }
                occupiedArea += CircleArea(collider, 1f);
            }

            float randomScale = UnityEngine.Random.Range(minimumScale, maximumScale);
            double candidateArea = CircleArea(prefabCollider, randomScale);

            if (totalObstaclesSpawned < maximumObstacles && FitsCoverage(occupiedArea, candidateArea, PolygonPath.Area, maxCoveragePercent))
            {
                GameObject obstacle = Instantiate(obstaclePrefab, randomOffset, Quaternion.identity);
                obstacle.GetComponent<MushroomObstacle>().Initialize(enemySpawner);
                obstacle.transform.localScale *= randomScale;
                totalObstaclesSpawned++;
            }

            yield return new WaitForSeconds(spawnInterval);
        }
    }

    private static double CircleArea(CircleCollider2D collider, float additionalScale)
    {
        Vector3 scale = collider.transform.lossyScale;
        double radius = collider.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y)) * additionalScale;
        return Math.PI * radius * radius;
    }

    private static bool FitsCoverage(double occupiedArea, double candidateArea, double arenaArea, int percent)
    {
        return occupiedArea + candidateArea <= arenaArea * percent / 100d;
    }
}
