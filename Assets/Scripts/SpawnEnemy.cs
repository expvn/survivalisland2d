using System.Collections.Generic;
using UnityEngine;

public class SpawnEnemy : MonoBehaviour
{
    InfoManager infoManager;
    [SerializeField] List<GameObject> listEnemy;
    [SerializeField] Transform player;
    [SerializeField] float radius = 10f;
    [SerializeField] float minOffset = 1f;
    [SerializeField] float maxOffset = 3f;
    [SerializeField] float minTime = 2.8f;
    [SerializeField] float maxTime = 4.6f;
    [SerializeField] int maxActiveEnemies = 55;
    [SerializeField] float despawnDistance = 35f;

    int enemyIndex = 0;
    float timer = 3f;
    readonly List<Enemy> activeEnemies = new List<Enemy>();

    public int CurrentEnemyIndex => enemyIndex;

    public string CurrentEnemyName
    {
        get
        {
            if (listEnemy == null || listEnemy.Count == 0 || listEnemy[enemyIndex] == null)
            {
                return "Unknown";
            }
            return listEnemy[enemyIndex].name;
        }
    }

    private void Start()
    {
        infoManager = GetComponent<InfoManager>();
        if (player == null && GameManager.gm != null && GameManager.gm.player != null)
        {
            player = GameManager.gm.player.transform;
        }

        int currentLevel = (GameManager.gm != null) ? GameManager.gm.GetLevel() : 1;
        SyncWithLevel(currentLevel);
    }

    private void Update()
    {
        if (player == null || Time.timeScale <= 0f) return;

        CleanupActiveEnemies();

        if (timer > 0f)
        {
            timer -= Time.deltaTime;
            return;
        }

        int currentLevel = (GameManager.gm != null) ? GameManager.gm.GetLevel() : 1;

        // Số lượng quái mỗi đợt tăng nhẹ theo tiến độ ván chơi 45 phút
        int minCount = currentLevel >= 25 ? 4 : (currentLevel >= 10 ? 3 : 2);
        int maxCountExclusive = currentLevel >= 35 ? 8 : (currentLevel >= 18 ? 7 : 5);
        int count = Random.Range(minCount, maxCountExclusive);

        for (int i = 0; i < count; i++)
        {
            if (activeEnemies.Count >= maxActiveEnemies) break;
            SpawnObjectsOutsideRadius(currentLevel);
        }

        // Nhịp độ spawn nhanh dần theo level (giữ thử thách vừa phải trong 45 phút)
        float tempoScale = Mathf.Clamp(1f - (currentLevel - 1) * 0.015f, 0.48f, 1f);
        timer = Random.Range(minTime * tempoScale, maxTime * tempoScale);
    }

    private void CleanupActiveEnemies()
    {
        for (int i = activeEnemies.Count - 1; i >= 0; i--)
        {
            Enemy e = activeEnemies[i];
            if (e == null)
            {
                activeEnemies.RemoveAt(i);
                continue;
            }

            if (player != null && Vector2.Distance(e.transform.position, player.position) > despawnDistance)
            {
                Destroy(e.gameObject);
                activeEnemies.RemoveAt(i);
            }
        }
    }

    private void SpawnObjectsOutsideRadius(int currentLevel)
    {
        if (player == null || listEnemy == null || listEnemy.Count == 0) return;

        float angle = Random.Range(0f, 360f);
        float angleInRadians = angle * Mathf.Deg2Rad;
        float offset = Random.Range(minOffset, maxOffset);
        float spawnRadius = radius + offset;

        float x = Mathf.Cos(angleInRadians) * spawnRadius + player.position.x;
        float y = Mathf.Sin(angleInRadians) * spawnRadius + player.position.y;
        Vector3 spawnPosition = new Vector3(x, y, player.position.z);

        SpawnSingle(listEnemy[enemyIndex], spawnPosition, currentLevel);
    }

    private void SpawnSingle(GameObject prefab, Vector3 pos, int currentLevel)
    {
        if (prefab == null) return;

        GameObject obj = Instantiate(prefab, pos, Quaternion.identity);
        Enemy enemy = obj.GetComponent<Enemy>();
        if (enemy == null) return;

        activeEnemies.Add(enemy);

        EnemyInfomation info = (infoManager != null)
            ? infoManager.GetEnemyInfo(currentLevel, enemy.Kind)
            : null;

        if (info != null && player != null)
        {
            PlayerController pc = player.GetComponent<PlayerController>();
            enemy.SetInfo(pc, info.level, info.Health, info.AtkDmg, info.SpeedMove, info.ExpReward, info.ScoreReward);
        }
    }

    /// <summary>
    /// Xoay vòng tuần tự theo cấp độ:
    /// Slime (0) -> Skeleton (1) -> Blood Monster (2) -> Demon_A (3) -> Slime (0)...
    /// </summary>
    public void SyncWithLevel(int level)
    {
        if (listEnemy == null || listEnemy.Count == 0) return;
        enemyIndex = (Mathf.Max(1, level) - 1) % listEnemy.Count;
    }

    public void ChangeEnemyIndex()
    {
        if (listEnemy == null || listEnemy.Count == 0) return;
        enemyIndex = (enemyIndex + 1) % listEnemy.Count;
    }
}
