using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// ゲーム全体の進行（Wave・制限時間・HP・スコア・ゴースト生成・ゲームオーバー遷移）を管理するクラス
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("オブジェクト参照")]
    public PlayerRecorder player;
    public GameObject ghostPrefab;
    public GameObject targetPrefab;
    public GameObject explosionPrefab;

    [Header("UI参照")]
    public TextMeshProUGUI waveText;
    public TextMeshProUGUI hpText;
    public Image damageFlashImage;
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI scoreText;

    [Header("ゲームルール設定")]
    public int maxHP = 3;
    public float waveTimeLimit = 10f;
    public int currentWave = 1;
    public bool isGameOver = false;

    [Header("スポーン範囲設定")]
    public Vector2 spawnMin = new Vector2(-12.0f, -6.0f);
    public Vector2 spawnMax = new Vector2(12.0f, 6.0f);
    public float minSafeDistance = 4.0f;

    private int currentHP;
    private float remainingTime;
    private int currentScore = 0;

    // 過去Waveのプレイヤー行動履歴を保持するリスト
    private readonly List<List<ActionFrame>> pastRecordings = new List<List<ActionFrame>>();
    private readonly List<GameObject> activeGhosts = new List<GameObject>();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        currentHP = maxHP;
        currentWave = 1;
        currentScore = 0;
        isGameOver = false;

        UpdateHPUI();
        UpdateScoreUI();
        StartWave();
    }

    void Update()
    {
        if (isGameOver) return;

        // 制限時間のカウントダウン
        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            UpdateTimerUI();
            TriggerGameOver("TIME UP!");
            return;
        }

        UpdateTimerUI();
    }

    /// <summary>
    /// 新しいWaveを開始し、プレイヤー・的・過去ゴーストを配置する
    /// </summary>
    private void StartWave()
    {
        remainingTime = waveTimeLimit;
        UpdateWaveUI();
        UpdateTimerUI();

        // プレイヤーをランダムな安全位置に配置し、前の残余録画をクリア
        Vector3 playerPos = GetRandomSpawnPosition();
        if (player != null)
        {
            player.transform.position = playerPos;
            player.GetAndClearRecording();
            player.ActivateInvincibility(1.0f);
        }

        // 的をプレイヤーから一定距離離れた位置に生成
        Vector3 targetPos = GetRandomSpawnPosition(playerPos, minSafeDistance);
        if (targetPrefab != null)
        {
            Instantiate(targetPrefab, targetPos, Quaternion.identity);
        }

        // 過去の全Wave分のゴーストを再生成してループ再生開始
        RespawnGhosts();
    }

    /// <summary>
    /// 記録済みの全Waveデータからゴーストを生成する
    /// </summary>
    private void RespawnGhosts()
    {
        for (int i = 0; i < activeGhosts.Count; i++)
        {
            if (activeGhosts[i] != null)
            {
                Destroy(activeGhosts[i]);
            }
        }
        activeGhosts.Clear();

        if (ghostPrefab == null) return;

        for (int i = 0; i < pastRecordings.Count; i++)
        {
            List<ActionFrame> record = pastRecordings[i];
            if (record == null || record.Count == 0) continue;

            GameObject ghostObj = Instantiate(ghostPrefab, record[0].position, Quaternion.Euler(0f, 0f, record[0].rotationZ));
            if (ghostObj.TryGetComponent<GhostPlayer>(out GhostPlayer ghost))
            {
                ghost.Initialize(record);
            }
            activeGhosts.Add(ghostObj);
        }
    }

    /// <summary>
    /// 的を破壊したときにBulletから呼ばれる処理
    /// </summary>
    public void OnTargetDestroyed()
    {
        if (isGameOver) return;

        // スコア加算（基本点 + 残り時間ボーナス）
        int timeBonus = Mathf.RoundToInt(remainingTime * 10f);
        currentScore += 100 + timeBonus;
        UpdateScoreUI();

        // 今Waveの行動履歴を保存
        if (player != null)
        {
            List<ActionFrame> recorded = player.GetAndClearRecording();
            if (recorded != null && recorded.Count > 0)
            {
                pastRecordings.Add(recorded);
            }
        }

        currentWave++;
        StartWave();
    }

    /// <summary>
    /// 敵弾に当たったときにBulletから呼ばれるダメージ処理
    /// </summary>
    public void DamagePlayer(int damage)
    {
        if (isGameOver) return;

        currentHP = Mathf.Max(0, currentHP - damage);
        UpdateHPUI();

        SoundManager.Instance?.PlayDamage();
        StartCoroutine(FlashDamageScreen());
        StartCoroutine(ShakeCamera(0.2f, 0.25f));

        if (player != null)
        {
            player.ActivateInvincibility(1.5f);
        }

        if (currentHP <= 0)
        {
            // 自機破壊時の爆発エフェクト＆サウンド
            SoundManager.Instance?.PlayExplosion();
            if (player != null)
            {
                SpawnExplosion(player.transform.position, Color.red);
                player.gameObject.SetActive(false);
            }
            TriggerGameOver("DESTROYED!");
        }
    }

    /// <summary>
    /// 爆発パーティクルを生成する
    /// </summary>
    public void SpawnExplosion(Vector3 position, Color color)
    {
        if (explosionPrefab == null) return;

        GameObject exp = Instantiate(explosionPrefab, position, Quaternion.identity);
        if (exp.TryGetComponent<ParticleSystem>(out ParticleSystem ps))
        {
            var main = ps.main;
            main.startColor = color;
        }
    }

    /// <summary>
    /// ゲームオーバー処理とリザルト画面への遷移
    /// </summary>
    private void TriggerGameOver(string reason)
    {
        if (isGameOver) return;
        isGameOver = true;

        // ハイスコア判定・保存（ResultManagerと同じ "HighScore" キーを使用）
        int highScore = PlayerPrefs.GetInt("HighScore", 0);
        bool isNewRecord = currentScore > highScore;
        if (isNewRecord)
        {
            PlayerPrefs.SetInt("HighScore", currentScore);
            PlayerPrefs.Save();
        }

        // ResultSceneへ渡すデータを保存
        GameData.lastScore = currentScore;
        GameData.lastWave = currentWave;
        GameData.gameOverReason = reason;
        GameData.isNewRecord = isNewRecord;

        StartCoroutine(TransitionToResultAfterDelay(1.5f));
    }

    private IEnumerator TransitionToResultAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        SceneManager.LoadScene("ResultScene");
    }

    /// <summary>
    /// 被弾時に画面を赤くフラッシュさせる演出
    /// </summary>
    private IEnumerator FlashDamageScreen()
    {
        if (damageFlashImage == null) yield break;

        Color c = damageFlashImage.color;
        c.a = 0.45f;
        damageFlashImage.color = c;

        float duration = 0.35f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            c.a = Mathf.Lerp(0.45f, 0f, elapsed / duration);
            damageFlashImage.color = c;
            yield return null;
        }

        c.a = 0f;
        damageFlashImage.color = c;
    }

    /// <summary>
    /// 被弾時にメインカメラを揺らす演出
    /// </summary>
    private IEnumerator ShakeCamera(float duration, float magnitude)
    {
        Camera cam = Camera.main;
        if (cam == null) yield break;

        Vector3 originalPos = cam.transform.localPosition;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float offsetX = Random.Range(-1f, 1f) * magnitude;
            float offsetY = Random.Range(-1f, 1f) * magnitude;
            cam.transform.localPosition = new Vector3(originalPos.x + offsetX, originalPos.y + offsetY, originalPos.z);
            yield return null;
        }

        cam.transform.localPosition = originalPos;
    }

    /// <summary>
    /// 指定座標から一定距離離れたランダムなスポーン位置を返す
    /// </summary>
    private Vector3 GetRandomSpawnPosition(Vector3? avoidPos = null, float safeDist = 0f)
    {
        for (int i = 0; i < 30; i++)
        {
            Vector3 candidate = new Vector3(
                Random.Range(spawnMin.x, spawnMax.x),
                Random.Range(spawnMin.y, spawnMax.y),
                0f
            );

            if (!avoidPos.HasValue || Vector2.Distance(candidate, avoidPos.Value) >= safeDist)
            {
                return candidate;
            }
        }
        return Vector3.zero;
    }

    private void UpdateWaveUI()
    {
        if (waveText != null)
        {
            waveText.text = $"WAVE {currentWave}";
        }
    }

    private void UpdateHPUI()
    {
        if (hpText != null)
        {
            hpText.text = $"HP: {currentHP}";
        }
    }

    private void UpdateTimerUI()
    {
        if (timerText != null)
        {
            timerText.text = $"TIME: {remainingTime:F1}";
        }
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text = $"SCORE: {currentScore}";
        }
    }
}
