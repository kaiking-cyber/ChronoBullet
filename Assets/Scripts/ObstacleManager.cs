using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Wave進行に応じて弾を防ぐ障害物ブロックを自動生成・再配置するクラス
/// </summary>
public class ObstacleManager : MonoBehaviour
{
    [Header("障害物設定")]
    [Tooltip("障害物ブロックのプレハブ")]
    public GameObject obstaclePrefab;

    [Tooltip("障害物が出現し始めるWave数")]
    public int startWave = 4;

    [Tooltip("同時に出現する最大ブロック数")]
    public int maxObstacles = 3;

    [Header("配置エリア（画面中央寄りに配置）")]
    public Vector2 spawnMin = new Vector2(-8.0f, -4.0f);
    public Vector2 spawnMax = new Vector2(8.0f, 4.0f);

    [Tooltip("プレイヤーや的から最低限離す距離")]
    public float safeDistance = 2.5f;

    private GameManager gameManager;
    private int lastCheckedWave = -1;
    private readonly List<GameObject> activeObstacles = new List<GameObject>();

    void Start()
    {
        gameManager = FindFirstObjectByType<GameManager>();
    }

    void Update()
    {
        if (gameManager == null) return;

        // Waveが切り替わった瞬間だけ再配置を実行
        if (gameManager.currentWave != lastCheckedWave)
        {
            lastCheckedWave = gameManager.currentWave;
            SpawnObstaclesForWave(lastCheckedWave);
        }
    }

    /// <summary>
    /// 指定されたWave数に応じた数の障害物を配置する
    /// </summary>
    private void SpawnObstaclesForWave(int wave)
    {
        ClearObstacles();

        if (obstaclePrefab == null || wave < startWave) return;

        // Wave 4で1個、Wave 5で2個、Wave 6以降で最大3個
        int count = Mathf.Clamp(wave - startWave + 1, 1, maxObstacles);

        for (int i = 0; i < count; i++)
        {
            Vector3 spawnPos = FindSafeSpawnPosition();
            // 縦長または横長の壁としてランダムに回転（0度 or 90度）
            Quaternion rot = Quaternion.Euler(0f, 0f, Random.value > 0.5f ? 0f : 90f);
            GameObject obj = Instantiate(obstaclePrefab, spawnPos, rot);
            activeObstacles.Add(obj);
        }
    }

    /// <summary>
    /// プレイヤーや的と重ならない安全な配置座標を探す
    /// </summary>
    private Vector3 FindSafeSpawnPosition()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        GameObject targetObj = GameObject.FindGameObjectWithTag("Target");

        for (int attempt = 0; attempt < 20; attempt++)
        {
            Vector3 candidate = new Vector3(
                Random.Range(spawnMin.x, spawnMax.x),
                Random.Range(spawnMin.y, spawnMax.y),
                0f
            );

            bool tooClose = false;
            if (playerObj != null && Vector2.Distance(candidate, playerObj.transform.position) < safeDistance)
                tooClose = true;
            if (targetObj != null && Vector2.Distance(candidate, targetObj.transform.position) < safeDistance)
                tooClose = true;

            if (!tooClose) return candidate;
        }

        return Vector3.zero;
    }

    /// <summary>
    /// 前のWaveの障害物をすべて削除する
    /// </summary>
    private void ClearObstacles()
    {
        for (int i = 0; i < activeObstacles.Count; i++)
        {
            if (activeObstacles[i] != null)
            {
                Destroy(activeObstacles[i]);
            }
        }
        activeObstacles.Clear();
    }
}
