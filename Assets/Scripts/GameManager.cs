using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// ゲーム全体の進行管理（Wave管理、HP・ダメージ処理、制限時間、スコア、リザルト遷移、演出）を行うクラス
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("オブジェクト参照（インスペクターから設定）")]
    public PlayerRecorder player;          // プレイヤー本体のスクリプト参照
    public GameObject ghostPrefab;         // 過去の自分（ゴースト）のプレハブ
    public GameObject targetPrefab;        // 破壊対象（的）のプレハブ
    public GameObject explosionPrefab;     // 破壊パーティクルのプレハブ（新規追加）
    
    [Header("UI参照（インスペクターから設定）")]
    public TextMeshProUGUI waveText;       // 現在のWave数を表示するテキスト
    public TextMeshProUGUI hpText;         // 残りHPを表示するテキスト（例：HP: ■■■）
    public Image damageFlashImage;         // 被弾時に画面全体を赤く光らせるUI画像
    public TextMeshProUGUI timerText;      // 制限時間のカウントダウンを表示するテキスト
    public TextMeshProUGUI scoreText;      // 現在のスコアとハイスコアを表示するテキスト

    [Header("ゲームバランス設定")]
    public int maxHP = 3;                  // プレイヤーの最大HP（初期ライフ数）
    public float waveTimeLimit = 10f;      // 1Waveあたりの制限時間（秒）
    public int currentWave = 1;            // 現在のWave数
    public bool isGameOver = false;        // ゲームオーバー状態かどうかのフラグ



    private int currentHP;                 // 現在の残りHP
    private float currentTimer;            // 現在の残り時間
    private int score = 0;                 // 現在の獲得スコア
    private int highScore = 0;             // 保存された自己ベストスコア
    private List<List<ActionFrame>> allRecordings = new List<List<ActionFrame>>(); // 過去全Wave分の行動履歴
    private List<GameObject> activeGhosts = new List<GameObject>();                // 現在出現中のゴースト一覧
    private Vector3 originalCamPos;        // カメラの初期位置

    void Awake()
    {
        Instance = this;
        highScore = PlayerPrefs.GetInt("HighScore", 0);
        if (Camera.main != null) originalCamPos = Camera.main.transform.position;
    }

    void Start()
    {
        // HPを最大値に初期化し、UIに反映する
        currentHP = maxHP;
        UpdateHPUI();

        // 被弾フラッシュ用画像を最初は完全透明にする
        if (damageFlashImage != null)
        {
            damageFlashImage.color = new Color(1f, 0f, 0f, 0f);
        }

        UpdateScoreUI();
        StartWave();
    }

    void Update()
    {
        if (isGameOver) return;

        // タイマーUIが設定されている場合、カウントダウンを実行
        if (timerText != null)
        {
            currentTimer -= Time.deltaTime;
            timerText.text = $"TIME: {Mathf.Max(0f, currentTimer):F1}";
            timerText.color = currentTimer <= 3f ? Color.red : Color.white;

            if (currentTimer <= 0f)
            {
                currentHP = 0;
                UpdateHPUI();
                GameOver("TIME UP!");
            }
        }
    }

    /// <summary>
    /// 新しいWaveを開始し、自機・的・過去ゴーストを配置する
    /// </summary>
    void StartWave()
    {
        currentTimer = waveTimeLimit;
        if (waveText != null) waveText.text = $"WAVE {currentWave}";

        // カメラの表示領域から「画面端より1.0m内側」の安全な出現範囲を計算する
        Camera cam = Camera.main;
        float margin = 1.0f;
        Vector2 minScreen = cam.ViewportToWorldPoint(new Vector3(0, 0, 0));
        Vector2 maxScreen = cam.ViewportToWorldPoint(new Vector3(1, 1, 0));

        float minX = minScreen.x + margin;
        float maxX = maxScreen.x - margin;
        float minY = minScreen.y + margin;
        float maxY = maxScreen.y - margin;

        // 1. プレイヤーを画面内のランダム位置に配置し、1秒間の無敵を付与
        Vector2 playerStartPos = new Vector2(Random.Range(minX, maxX), Random.Range(minY, maxY));
        player.transform.position = playerStartPos;
        player.ActivateInvincibility(1.0f);

        // 2. 的をランダム位置に配置（プレイヤーから4.5m以上離す）
        Vector2 targetPos = Vector2.zero;
        for (int i = 0; i < 30; i++)
        {
            targetPos = new Vector2(Random.Range(minX, maxX), Random.Range(minY, maxY));
            if (Vector2.Distance(playerStartPos, targetPos) >= 4.5f) break;
        }
        Instantiate(targetPrefab, targetPos, Quaternion.identity);

        // 3. 過去のゴーストを召喚
        foreach (var recording in allRecordings)
        {
            GameObject ghostObj = Instantiate(ghostPrefab);
            ghostObj.GetComponent<GhostPlayer>().Initialize(recording);
            activeGhosts.Add(ghostObj);
        }
    }

    /// <summary>
    /// プレイヤーが敵の弾に当たったときに呼ばれるダメージ処理
    /// </summary>
    public void DamagePlayer(int damage = 1)
    {
        // すでにゲームオーバー中、または無敵時間中ならダメージを無効化
        if (isGameOver || player.IsInvincible()) return;

        // HPを減らしてUIを更新
        currentHP = Mathf.Max(0, currentHP - damage);
        UpdateHPUI();
        SoundManager.Instance?.PlayDamage(); // ← 被弾音


        // 被弾演出（カメラ揺れ＋画面赤フラッシュ）
        StartCoroutine(ShakeCamera(0.25f, 0.35f));
        if (damageFlashImage != null) StartCoroutine(FlashDamageScreen());

        if (currentHP <= 0)
        {
            // HPが0になったらゲームオーバー処理へ移行
            GameOver("DESTROYED!");
        }
        else
        {
            // 連続被弾を防ぐため1.5秒間の無敵（点滅）を付与
            player.ActivateInvincibility(1.5f);
        }
    }

    /// <summary>
    /// 画面左上のHP表示テキスト（■と□）を現在のHPに合わせて書き換える
    /// </summary>
    void UpdateHPUI()
    {
        if (hpText != null)
        {
            string blocks = "";
            for (int i = 0; i < maxHP; i++)
            {
                blocks += (i < currentHP) ? "■" : "□";
            }
            hpText.text = $"HP: {blocks}";
            hpText.color = (currentHP == 1) ? Color.red : Color.white;
        }
    }

    /// <summary>
    /// 被弾時に画面全体を赤くフラッシュさせ、徐々に透明へ戻す演出コルーチン
    /// </summary>
    IEnumerator FlashDamageScreen()
    {
        damageFlashImage.color = new Color(1f, 0f, 0f, 0.45f);
        float elapsed = 0f;
        float duration = 0.3f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(0.45f, 0f, elapsed / duration);
            damageFlashImage.color = new Color(1f, 0f, 0f, alpha);
            yield return null;
        }
        damageFlashImage.color = new Color(1f, 0f, 0f, 0f);
    }

    /// <summary>
    /// 的が破壊されたときに呼ばれ、スコア加算・録画保存・次のWaveへの移行を行う
    /// </summary>
    public void OnTargetDestroyed()
    {
        int waveBonus = 100 * currentWave;
        int timeBonus = Mathf.RoundToInt(currentTimer * 50f);
        score += waveBonus + timeBonus;
        UpdateScoreUI();

        StartCoroutine(ShakeCamera(0.15f, 0.2f));

        allRecordings.Add(player.GetAndClearRecording());

        foreach (var ghost in activeGhosts)
        {
            if (ghost != null) Destroy(ghost);
        }
        activeGhosts.Clear();

        foreach (var bullet in GameObject.FindObjectsByType<Bullet>())
        {
            Destroy(bullet.gameObject);
        }

        currentWave++;
        StartWave();
    }

    void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text = $"SCORE: {score}\n<size=24>BEST: {Mathf.Max(score, highScore)}</size>";
        }
    }

    /// <summary>
    /// ゲームオーバー処理を実行し、データを保存してリザルトシーンへ移動する
    /// </summary>
    public void GameOver(string reason = "DESTROYED!")
    {
        if (isGameOver) return;
        isGameOver = true;
        SoundManager.Instance?.PlayExplosion(); // ← 撃破爆発音

        // 自機を非表示にし、大きなカメラ揺れ演出を入れる
        player.gameObject.SetActive(false);
        // 自機の位置に赤い爆発パーティクルを出す
        if (player.gameObject.activeSelf)
        {
            SpawnExplosion(player.transform.position, Color.red);
        }
        player.gameObject.SetActive(false);

        StartCoroutine(ShakeCamera(0.4f, 0.5f));

        bool newRecord = false;
        if (score > highScore)
        {
            highScore = score;
            newRecord = true;
            PlayerPrefs.SetInt("HighScore", highScore);
            PlayerPrefs.Save();
        }

        // リザルトシーンへ渡すデータを保存
        GameData.lastScore = score;
        GameData.lastWave = currentWave;
        GameData.gameOverReason = reason;
        GameData.isNewRecord = newRecord;

        // 1.5秒待ってからリザルトシーンへ移動する
        StartCoroutine(GoToResultScene());
    }

    IEnumerator GoToResultScene()
    {
        yield return new WaitForSeconds(1.5f);
        SceneManager.LoadScene("ResultScene");
    }

    IEnumerator ShakeCamera(float duration, float magnitude)
    {
        if (Camera.main == null) yield break;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;
            Camera.main.transform.position = originalCamPos + new Vector3(x, y, 0);
            elapsed += Time.deltaTime;
            yield return null;
        }
        Camera.main.transform.position = originalCamPos;
    }

    /// <summary>
    /// 指定した座標に指定した色の爆発パーティクルを生成する
    /// </summary>
    public void SpawnExplosion(Vector3 pos, Color color)
    {
        if (explosionPrefab == null) return;
        GameObject fx = Instantiate(explosionPrefab, pos, Quaternion.identity);
        var main = fx.GetComponent<ParticleSystem>().main;
        main.startColor = color;
    }

}
