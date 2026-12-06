using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private EnemyMovement enemyPrefab;
    [SerializeField] private float arenaRadius = 8.5f;
    [SerializeField] private float enemySpeed = 1.4f;
    [SerializeField] private float spawnDelay = 2f;
    [SerializeField] private float emergenceDuration = 2.4f;
    private ObstacleSpawner obstacleSpawner;
    private Coroutine obstacleRoutine;

    private static readonly int[] EnemiesPerLevel = { 5, 7, 9, 11, 13 };
    private static readonly int[] SidesPerLevel = { 6, 5, 4, 3, 10 };

    private readonly List<GameObject> enemies = new List<GameObject>();
    private ScoreManager scoreManager;
    private PlayerController player;
    private LineRenderer arenaLine;
    private int aliveEnemies;

    private void Awake()
    {
        PolygonPath.Configure(6, Vector2.zero, arenaRadius);
    }

    private void Start()
    {
        scoreManager = FindAnyObjectByType<ScoreManager>();
        if (scoreManager == null)
        {
            Debug.LogError("EnemySpawner needs a ScoreManager in the scene.", this);
            enabled = false;
            return;
        }

        player = FindAnyObjectByType<PlayerController>();
        if (player == null)
        {
            Debug.LogError("EnemySpawner needs a PlayerController in the scene.", this);
            enabled = false;
            return;
        }

        if (enemyPrefab == null)
        {
            Debug.LogError("EnemySpawner needs an enemy prefab assigned.", this);
            enabled = false;
            return;
        }

        obstacleSpawner = FindAnyObjectByType<ObstacleSpawner>();
        if (obstacleSpawner == null)
        {
            Debug.LogError("obstacleSpawner needs a ObstacleSpawner in the scene.", this);
            enabled = false;
            return;
        }


        CreateArenaLine();
        StartCoroutine(PlayLevels());
    }

    public void EnemyRemoved(EnemyMovement enemy, bool defeated)
    {
        if (enemies.Remove(enemy.gameObject))
        {
            aliveEnemies--;
            if (defeated)
            {
                scoreManager.AddScore(50);
            }
        }
    }

    private IEnumerator PlayLevels()
    {
        for (int level = 1; level <= EnemiesPerLevel.Length && !scoreManager.IsGameOver; level++)
        {
            PolygonPath.Configure(SidesPerLevel[level - 1], Vector2.zero, arenaRadius, level == 5);
            UpdateArenaLine();
            scoreManager.SetLevel(level);

            int enemyCount = EnemiesPerLevel[level - 1];
            aliveEnemies = 0;
            enemies.Clear();
            obstacleRoutine = StartCoroutine(obstacleSpawner.SpawnObstacle(this));

            for (int i = 0; i < enemyCount && !scoreManager.IsGameOver; i++)
            {
                SpawnEnemy(i % 3 == 0, Vector2.zero);
                yield return new WaitForSeconds(spawnDelay);
            }

            while (aliveEnemies > 0 && !scoreManager.IsGameOver)
            {
                yield return null;
            }

            if (obstacleRoutine != null){
                obstacleSpawner.totalObstaclesSpawned = 0;
                StopCoroutine(obstacleRoutine);
                obstacleRoutine = null;
            }

            if (scoreManager.IsGameOver)
            {
                yield break;
            }

            if (level < EnemiesPerLevel.Length)
            {
                scoreManager.ShowStatus("Garden cleared!\nNext polygon...");
                ClearObstacles();
                yield return new WaitForSeconds(1.5f);
            }
        }

        if (!scoreManager.IsGameOver)
        {
            scoreManager.FinishGame();
        }
    }

    public void SpawnMushroomEnemies(Vector2 position)
    {
        if (scoreManager.IsGameOver)
        {
            return;
        }

        for (int i = 0; i < 3; i++)
        {
            float angle = i * 120f * Mathf.Deg2Rad;
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.45f;
            Vector2 spawnPosition = position + offset;
            while (!PolygonPath.ContainsPoint(spawnPosition) && offset.sqrMagnitude > 0.000001f)
            {
                offset *= 0.5f;
                spawnPosition = position + offset;
            }
            if (!PolygonPath.ContainsPoint(spawnPosition))
            {
                spawnPosition = position;
            }
            SpawnEnemy(false, spawnPosition);
        }
    }

    private void SpawnEnemy(bool isLarge, Vector2 position)
    {
        float size = isLarge ? 1.05f : 0.68f;

        EnemyMovement movement = Instantiate(enemyPrefab, position, Quaternion.identity);
        GameObject enemy = movement.gameObject;
        enemy.name = isLarge ? "Large Centipede" : "Small Centipede";
        enemy.transform.localScale = Vector3.one * size;

        movement.Initialize(
            isLarge ? enemySpeed * 0.72f : enemySpeed * 1.12f,
            isLarge ? 2 : 1,
            isLarge ? 2 : 1,
            this,
            player,
            scoreManager,
            emergenceDuration);

        enemies.Add(enemy);
        aliveEnemies++;
    }

    private void CreateArenaLine()
    {
        GameObject lineObject = new GameObject("Polygon Arena");
        arenaLine = lineObject.AddComponent<LineRenderer>();
        arenaLine.useWorldSpace = true;
        arenaLine.loop = true;
        arenaLine.widthMultiplier = 0.08f;
        arenaLine.positionCount = PolygonPath.Sides;
        arenaLine.startColor = new Color(0f, 1f, 0f, 1f);
        arenaLine.endColor = arenaLine.startColor;
        arenaLine.sortingOrder = 1;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            Debug.LogError("Could not find the Sprites/Default shader for the polygon outline.", this);
            return;
        }

        arenaLine.material = new Material(shader);
        UpdateArenaLine();
    }

    private void UpdateArenaLine()
    {
        if (arenaLine == null)
        {
            return;
        }

        arenaLine.positionCount = PolygonPath.Sides;
        for (int i = 0; i < PolygonPath.Sides; i++)
        {
            arenaLine.SetPosition(i, PolygonPath.VertexAt(i));
        }
    }

    void ClearObstacles()
    {
        GameObject[] obstacles = GameObject.FindGameObjectsWithTag("Obstacle");
        foreach (GameObject obs in obstacles)
        {
            Destroy(obs);
        }
        
    }
}

public static class PolygonPath
{
    private static Vector2 center;
    private static Vector2[] vertices = new Vector2[0];
    private static float[] segmentLengths = new float[0];
    private static float[] cumulativeLengths = new float[0];

    public static int Sides { get; private set; }
    public static float Radius { get; private set; }
    public static float Perimeter { get; private set; }
    public static double Area { get; private set; }
    public static Vector2 Center { get { return center; } }

    public static void Configure(int sides, Vector2 polygonCenter, float radius, bool star = false)
    {
        Sides = Mathf.Max(3, sides);
        Radius = Mathf.Max(0.1f, radius);
        center = polygonCenter;
        vertices = new Vector2[Sides];
        segmentLengths = new float[Sides];
        cumulativeLengths = new float[Sides + 1];
        Perimeter = 0f;
        Area = 0d;

        for (int i = 0; i < Sides; i++)
        {
            float angle = (-90f + i * 360f / Sides) * Mathf.Deg2Rad;
            float vertexRadius = star && i % 2 == 1 ? Radius * 0.5f : Radius;
            vertices[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * vertexRadius;
        }

        for (int i = 0; i < Sides; i++)
        {
            Vector2 a = vertices[i] - center;
            Vector2 b = vertices[(i + 1) % Sides] - center;
            Area += (double)a.x * b.y - (double)b.x * a.y;
            segmentLengths[i] = Vector2.Distance(vertices[i], vertices[(i + 1) % Sides]);
            Perimeter += segmentLengths[i];
            cumulativeLengths[i + 1] = Perimeter;
        }
        Area = System.Math.Abs(Area) * 0.5d;
    }

    public static Vector2 PositionAt(float distance)
    {
        GetSegment(distance, out int segment, out float fraction);
        return Vector2.Lerp(vertices[segment], vertices[(segment + 1) % Sides], fraction);
    }

    public static Vector2 TangentAt(float distance)
    {
        GetSegment(distance, out int segment, out _);
        return (vertices[(segment + 1) % Sides] - vertices[segment]).normalized;
    }

    public static Vector2 InwardAt(float distance)
    {
        Vector2 tangent = TangentAt(distance);
        return new Vector2(-tangent.y, tangent.x);
    }

    public static Vector2 VertexAt(int index)
    {
        return vertices[index % Sides];
    }

    public static bool TryGetProjectileSpawnPosition(
        float distance, Vector2 origin, Vector2 direction, out Vector2 position)
    {
        float offset = 0.55f;
        position = origin + direction * offset;
        while (!ContainsPoint(position) && offset > 0.001f)
        {
            offset *= 0.5f;
            position = origin + direction * offset;
        }

        if (ContainsPoint(position) && ContainsPoint(position + direction * 0.2f))
        {
            return true;
        }

        GetSegment(distance, out int segment, out float fraction);
        Vector2 start = vertices[segment];
        Vector2 end = vertices[(segment + 1) % Sides];
        Vector2 midpoint = Vector2.Lerp(start, end, 0.5f) + direction * 0.02f;
        if (!ContainsPoint(midpoint) || !ContainsPoint(midpoint + direction * 0.2f))
        {
            return false;
        }

        // Move the muzzle along its edge only as far as needed to clear a sharp corner.
        float low = 0f;
        float high = 1f;
        for (int i = 0; i < 16; i++)
        {
            float t = (low + high) * 0.5f;
            Vector2 candidate = Vector2.Lerp(start, end, Mathf.Lerp(fraction, 0.5f, t)) + direction * 0.02f;
            if (ContainsPoint(candidate) && ContainsPoint(candidate + direction * 0.2f))
            {
                high = t;
            }
            else
            {
                low = t;
            }
        }

        position = Vector2.Lerp(start, end, Mathf.Lerp(fraction, 0.5f, high)) + direction * 0.02f;
        return true;
    }

    public static bool ContainsPoint(Vector2 point)
    {
        bool inside = false;
        for (int i = 0, j = Sides - 1; i < Sides; j = i++)
        {
            Vector2 a = vertices[i];
            Vector2 b = vertices[j];
            bool crosses = (a.y > point.y) != (b.y > point.y);
            if (crosses &&
                point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
            {
                inside = !inside;
            }
        }

        return inside;
    }

    private static void GetSegment(float distance, out int segment, out float fraction)
    {
        float wrappedDistance = Mathf.Repeat(distance, Perimeter);
        segment = 0;
        while (segment < Sides - 1 && wrappedDistance >= cumulativeLengths[segment + 1])
        {
            segment++;
        }

        float segmentDistance = wrappedDistance - cumulativeLengths[segment];
        fraction = segmentDistance / segmentLengths[segment];
    }
}
