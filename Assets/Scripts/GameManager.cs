using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// ゲーム全体の進行（Wave・制限時間・HP・スコア・パワーアップ選択・ゴースト生成）を管理するクラス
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
    public GameObject powerUpPanel; // パワーアップ選択パネル

    [Header("ゲームルール設定")]
    public int maxHP = 3;
    public float waveTimeLimit = 10f;
    public int currentWave = 1;
    public bool isGameOver = false;
    public bool isPaused = false;
    public int ghostKillBonus = 150;

    [Header("スポーン範囲設定")]
    public Vector2 spawnMin = new Vector2(-12.0f, -6.0f);
    public Vector2 spawnMax = new Vector2(12.0f, 6.0f);
    public float minSafeDistance = 4.0f;

    private int currentHP;
    private float remainingTime;
    private int currentScore = 0;

    private List<List<ActionFrame>> pastRecordings = new List<List<ActionFrame>>();
    private List<GameObject> activeGhosts = new List<GameObject>();

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        currentHP = maxHP;
        currentWave = 1;
        currentScore = 0;
        isGameOver = false;
        isPaused = false;

        if (powerUpPanel != null) powerUpPanel.SetActive(false);

        UpdateHPUI();
        UpdateScoreUI();
        StartWave();
    }

    void Update()
    {
        if (isGameOver || isPaused) return;

        remainingTime -= Time.deltaTime;
        if (0f >= remainingTime)
        {
            remainingTime = 0f;
            UpdateTimerUI();
            TriggerGameOver("TIME UP!");
            return;
        }

        UpdateTimerUI();
    }

    private void StartWave()
    {
        remainingTime = waveTimeLimit;
        UpdateWaveUI();
        UpdateTimerUI();

        Vector3 currentPlayerPos = Vector3.zero;
        if (player != null)
        {
            currentPlayerPos = player.transform.position;
            player.GetAndClearRecording();
            player.ActivateInvincibility(1.0f);
        }

        Vector3 targetPos = GetRandomSpawnPosition(currentPlayerPos, minSafeDistance);
        if (targetPrefab != null)
        {
            Instantiate(targetPrefab, targetPos, Quaternion.identity);
        }

        RespawnGhosts();
    }

    private void RespawnGhosts()
    {
        for (int i = 0; activeGhosts.Count > i; i++)
        {
            if (activeGhosts[i] != null)
            {
                Destroy(activeGhosts[i]);
            }
        }
        activeGhosts.Clear();

        if (ghostPrefab == null) return;

        for (int i = 0; pastRecordings.Count > i; i++)
        {
            List<ActionFrame> record = pastRecordings[i];
            if (record == null || record.Count == 0) continue;

            GameObject ghostObj = Instantiate(ghostPrefab, record[0].position, Quaternion.Euler(0f, 0f, record[0].rotationZ));
            GhostPlayer ghost = ghostObj.GetComponent<GhostPlayer>();
            if (ghost != null)
            {
                ghost.Initialize(record);
            }
            activeGhosts.Add(ghostObj);
        }
    }

    public void OnGhostDestroyed()
    {
        if (isGameOver) return;

        currentScore += ghostKillBonus;
        UpdateScoreUI();
    }

    public void OnTargetDestroyed()
    {
        if (isGameOver) return;

        int timeBonus = Mathf.RoundToInt(remainingTime * 10f);
        currentScore += 100 + timeBonus;
        UpdateScoreUI();

        if (player != null)
        {
            List<ActionFrame> recorded = player.GetAndClearRecording();
            if (recorded != null && recorded.Count > 0)
            {
                pastRecordings.Add(recorded);
            }
        }

        // パワーアップパネルが設定されていれば選択画面を開いて一時停止
        if (powerUpPanel != null)
        {
            isPaused = true;
            powerUpPanel.SetActive(true);
        }
        else
        {
            ProceedToNextWave();
        }
    }

    // --- パワーアップボタンから呼ばれる3つのメソッド ---
    public void OnSelectFireRate()
    {
        SoundManager.Instance?.PlayClick();
        if (player != null) player.UpgradeFireRate();
        ClosePowerUpAndProceed();
    }

    public void OnSelectMoveSpeed()
    {
        SoundManager.Instance?.PlayClick();
        if (player != null) player.UpgradeMoveSpeed();
        ClosePowerUpAndProceed();
    }

    public void OnSelectThreeWay()
    {
        SoundManager.Instance?.PlayClick();
        if (player != null) player.UnlockThreeWay();
        ClosePowerUpAndProceed();
    }

    private void ClosePowerUpAndProceed()
    {
        if (powerUpPanel != null) powerUpPanel.SetActive(false);
        isPaused = false;
        ProceedToNextWave();
    }

    private void ProceedToNextWave()
    {
        currentWave++;
        StartWave();
    }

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

        if (currentHP == 0)
        {
            SoundManager.Instance?.PlayExplosion();
            if (player != null)
            {
                SpawnExplosion(player.transform.position, Color.red);
                player.gameObject.SetActive(false);
            }
            TriggerGameOver("DESTROYED!");
        }
    }

    public void SpawnExplosion(Vector3 position, Color color)
    {
        if (explosionPrefab == null) return;

        GameObject exp = Instantiate(explosionPrefab, position, Quaternion.identity);
        ParticleSystem ps = exp.GetComponent<ParticleSystem>();
        if (ps != null)
        {
            var main = ps.main;
            main.startColor = color;
        }
    }

    private void TriggerGameOver(string reason)
    {
        if (isGameOver) return;
        isGameOver = true;
        isPaused = false;

        int highScore = PlayerPrefs.GetInt("HighScore", 0);
        bool isNewRecord = currentScore > highScore;
        if (isNewRecord)
        {
            PlayerPrefs.SetInt("HighScore", currentScore);
            PlayerPrefs.Save();
        }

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

    private IEnumerator FlashDamageScreen()
    {
        if (damageFlashImage == null) yield break;

        Color c = damageFlashImage.color;
        c.a = 0.45f;
        damageFlashImage.color = c;

        float duration = 0.35f;
        float elapsed = 0f;
        while (duration > elapsed)
        {
            elapsed += Time.deltaTime;
            c.a = Mathf.Lerp(0.45f, 0f, elapsed / duration);
            damageFlashImage.color = c;
            yield return null;
        }

        c.a = 0f;
        damageFlashImage.color = c;
    }

    private IEnumerator ShakeCamera(float duration, float magnitude)
    {
        if (CameraFollow.Instance != null)
        {
            CameraFollow.Instance.Shake(duration, magnitude);
            yield break;
        }

        Camera cam = Camera.main;
        if (cam == null) yield break;

        Vector3 originalPos = cam.transform.localPosition;
        float elapsed = 0f;

        while (duration > elapsed)
        {
            elapsed += Time.deltaTime;
            float offsetX = Random.Range(-1f, 1f) * magnitude;
            float offsetY = Random.Range(-1f, 1f) * magnitude;
            cam.transform.localPosition = new Vector3(originalPos.x + offsetX, originalPos.y + offsetY, originalPos.z);
            yield return null;
        }

        cam.transform.localPosition = originalPos;
    }

    private Vector3 GetRandomSpawnPosition(Vector3? avoidPos = null, float safeDist = 0f)
    {
        for (int i = 0; 30 > i; i++)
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
        if (waveText != null) waveText.text = $"WAVE {currentWave}";
    }

    private void UpdateHPUI()
    {
        if (hpText != null) hpText.text = $"HP: {currentHP}";
    }

    private void UpdateTimerUI()
    {
        if (timerText != null) timerText.text = $"TIME: {remainingTime:F1}";
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null) scoreText.text = $"SCORE: {currentScore}";
    }
}
