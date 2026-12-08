using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// ゲーム全体の進行管理（Wave管理、HP・ダメージ処理、制限時間、スコア、UI更新、カメラ演出）を行うクラス
/// </summary>
public class GameManager : MonoBehaviour
{
    // 他のスクリプトから「GameManager.Instance」でアクセスできるようにするシングルトン参照
    public static GameManager Instance;

    [Header("オブジェクト参照（インスペクターから設定）")]
    public PlayerRecorder player;          // プレイヤー本体のスクリプト参照
    public GameObject ghostPrefab;         // 過去の自分（ゴースト）のプレハブ
    public GameObject targetPrefab;        // 破壊対象（的）のプレハブ

    [Header("UI参照（インスペクターから設定）")]
    public TextMeshProUGUI waveText;       // 現在のWave数を表示するテキスト（例：WAVE 1）
    public TextMeshProUGUI hpText;         // 残りHPを表示するテキスト（例：HP: ■■■）
    public Image damageFlashImage;         // 被弾時に画面全体を赤く光らせるUI画像
    public TextMeshProUGUI timerText;      // 制限時間のカウントダウンを表示するテキスト
    public TextMeshProUGUI scoreText;      // 現在のスコアとハイスコアを表示するテキスト
    public GameObject gameOverPanel;       // ゲームオーバー時に表示するパネル全体
    public TextMeshProUGUI finalScoreText; // ゲームオーバー画面に表示するリザルト文章

    [Header("ゲームバランス設定")]
    public int maxHP = 3;                  // プレイヤーの最大HP（初期ライフ数）
    public float waveTimeLimit = 10f;      // 1Waveあたりの制限時間（秒）
    public int currentWave = 1;            // 現在のWave数
    public bool isGameOver = false;        // ゲームオーバー状態かどうかのフラグ

    // 内部で管理するプライベート変数
    private int currentHP;                 // 現在の残りHP
    private float currentTimer;            // 現在の残り時間
    private int score = 0;                 // 現在の獲得スコア
    private int highScore = 0;             // 保存された自己ベストスコア
    private List<List<ActionFrame>> allRecordings = new List<List<ActionFrame>>(); // 過去全Wave分のプレイヤー行動履歴
    private List<GameObject> activeGhosts = new List<GameObject>();                // 現在シーンに出現中のゴースト一覧
    private Vector3 originalCamPos;        // カメラの初期位置（画面揺れ後に戻すための基準座標）

    void Awake()
    {
        Instance = this;
        // 端末に保存されているハイスコアを読み込む（未保存なら0）
        highScore = PlayerPrefs.GetInt("HighScore", 0);
        // カメラの初期位置を記憶する
        if (Camera.main != null) originalCamPos = Camera.main.transform.position;
    }

    void Start()
    {
        // HPを最大値に初期化し、UIに反映する
        currentHP = maxHP;
        UpdateHPUI();

        // ゲームオーバーパネルと被弾フラッシュを初期状態（非表示・透明）にする
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (damageFlashImage != null) damageFlashImage.color = new Color(1f, 0f, 0f, 0f);

        UpdateScoreUI();
        StartWave();
    }

    void Update()
    {
        // ゲームオーバー中は「Rキーによるリトライ入力」のみを受け付ける
        if (isGameOver)
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            return;
        }

        // タイマーUIが設定されている場合、毎フレーム残り時間を減らす
        if (timerText != null)
        {
            currentTimer -= Time.deltaTime;
            timerText.text = $"TIME: {Mathf.Max(0f, currentTimer):F1}";
            // 残り3秒以下になったら文字を赤色にして警告する
            timerText.color = currentTimer <= 3f ? Color.red : Color.white;

            // 制限時間が0になったら強制的にHPを0にしてゲームオーバーにする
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
        // 制限時間とWave表示をリセット
        currentTimer = waveTimeLimit;
        if (waveText != null) waveText.text = $"WAVE {currentWave}";

        // カメラの表示領域から「画面端より1.0m内側」の安全な出現範囲を計算する（画面外出現の防止）
        Camera cam = Camera.main;
        float margin = 1.0f;
        Vector2 minScreen = cam.ViewportToWorldPoint(new Vector3(0, 0, 0));
        Vector2 maxScreen = cam.ViewportToWorldPoint(new Vector3(1, 1, 0));

        float minX = minScreen.x + margin;
        float maxX = maxScreen.x - margin;
        float minY = minScreen.y + margin;
        float maxY = maxScreen.y - margin;

        // 1. プレイヤーを画面内のランダム位置に配置し、1秒間の出落ち防止無敵を付与する
        Vector2 playerStartPos = new Vector2(Random.Range(minX, maxX), Random.Range(minY, maxY));
        player.transform.position = playerStartPos;
        player.ActivateInvincibility(1.0f);

        // 2. 的をランダム位置に配置する（ただしプレイヤーから4.5m以上離れた位置を選ぶ）
        Vector2 targetPos = Vector2.zero;
        for (int i = 0; i < 30; i++) // 無限ループ防止のため最大30回まで再抽選
        {
            targetPos = new Vector2(Random.Range(minX, maxX), Random.Range(minY, maxY));
            if (Vector2.Distance(playerStartPos, targetPos) >= 4.5f) break;
        }
        Instantiate(targetPrefab, targetPos, Quaternion.identity);

        // 3. これまでに記録された全Wave分のゴーストを生成し、行動を再生させる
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
    /// <param name="damage">受けるダメージ量（デフォルトは1）</param>
    public void DamagePlayer(int damage = 1)
    {
        // すでにゲームオーバー中、または無敵時間中ならダメージを無効化する
        if (isGameOver || player.IsInvincible()) return;

        // HPを減らしてUIを更新（0未満にはならないよう制限）
        currentHP = Mathf.Max(0, currentHP - damage);
        UpdateHPUI();

        // 被弾手応え演出：カメラを揺らし、画面を一瞬赤く光らせる
        StartCoroutine(ShakeCamera(0.25f, 0.35f));
        if (damageFlashImage != null) StartCoroutine(FlashDamageScreen());

        if (currentHP <= 0)
        {
            // HPが0になったら自機を非表示（撃破）にし、ゲームオーバー処理へ移行する
            player.gameObject.SetActive(false);
            GameOver("DESTROYED!");
        }
        else
        {
            // まだHPが残っている場合、連続被弾を防ぐため1.5秒間の無敵時間を付与する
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
                // 残りHP分は「■」、失ったHP分は「□」で表示する（文字化け防止）
                blocks += (i < currentHP) ? "■" : "□";
            }
            hpText.text = $"HP: {blocks}";
            // 残りHPが1（ピンチ状態）になったら文字を赤くする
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
        // 基本Waveボーナス ＋ 残り時間に応じたタイムボーナスを加算する
        int waveBonus = 100 * currentWave;
        int timeBonus = Mathf.RoundToInt(currentTimer * 50f);
        score += waveBonus + timeBonus;
        UpdateScoreUI();

        // 的破壊時の小さなカメラ揺れ演出
        StartCoroutine(ShakeCamera(0.15f, 0.2f));

        // 今Waveのプレイヤーの行動履歴を保存リストに追加する
        allRecordings.Add(player.GetAndClearRecording());

        // 現在のWaveにいたゴーストをすべて消去する
        foreach (var ghost in activeGhosts)
        {
            if (ghost != null) Destroy(ghost);
        }
        activeGhosts.Clear();

        // 画面上に残っている弾（自機弾・敵弾すべて）を消去する
        foreach (var bullet in GameObject.FindObjectsByType<Bullet>())
        {
            Destroy(bullet.gameObject);
        }

        // Wave数を1つ進めて次のWaveを開始する
        currentWave++;
        StartWave();
    }

    /// <summary>
    /// 画面右上のスコアとハイスコア表示を更新する
    /// </summary>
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
    public void GameOver(string reason = "GAME OVER")
    {
        if (isGameOver) return;
        isGameOver = true;

        // 撃破時の大きなカメラ揺れ演出
        StartCoroutine(ShakeCamera(0.4f, 0.5f));

        // ハイスコア更新判定と保存
        bool newRecord = false;
        if (score > highScore)
        {
            highScore = score;
            newRecord = true;
            PlayerPrefs.SetInt("HighScore", highScore);
            PlayerPrefs.Save();
        }

        // リザルトシーンへ渡すデータを保存する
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

    /// <summary>
    /// メインカメラを指定時間・指定の強さでランダムに揺らす演出コルーチン
    /// </summary>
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
        // 揺れ終わったら必ず元のカメラ位置に正確に戻す
        Camera.main.transform.position = originalCamPos;
    }
}
