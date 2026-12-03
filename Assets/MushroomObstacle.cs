using UnityEngine;

public class MushroomObstacle : MonoBehaviour
{
    [SerializeField] private int hitsToBurst = 3;

    private EnemySpawner enemySpawner;
    private int hits;
    private bool burst;

    public void Initialize(EnemySpawner spawner)
    {
        enemySpawner = spawner;
    }

    public void TakeHit()
    {
        if (burst)
        {
            return;
        }

        hits++;
        if (hits >= hitsToBurst)
        {
            burst = true;
            enemySpawner.SpawnMushroomEnemies(transform.position);
            Destroy(gameObject);
        }
    }
}
