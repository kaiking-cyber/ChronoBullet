using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// プレイヤーの操作（移動・照準・射撃）、無敵時間管理、および毎フレームの行動録画を行うクラス
/// </summary>
public class PlayerRecorder : MonoBehaviour
{
    [Header("プレイヤー設定")]
    public float moveSpeed = 6f;               // 自機の移動速度
    public GameObject playerBulletPrefab;      // 発射する自機弾のプレハブ
    public float fireRate = 0.2f;              // 連射間隔（秒）

    [Header("移動範囲の制限（画面外への飛び出し防止）")]
    public Vector2 minBounds = new Vector2(-7.8f, -4.2f); // 左下の移動限界座標
    public Vector2 maxBounds = new Vector2(7.8f, 4.2f);   // 右上の移動限界座標

    private float nextFireTime;                // 次に弾を撃てるようになる時刻
    private float invincibleTimer = 0f;        // 残りの無敵時間（秒）
    private SpriteRenderer spriteRenderer;     // 点滅演出用のスプライト描画コンポーネント
    private List<ActionFrame> currentRecording = new List<ActionFrame>(); // 今Waveの行動録画データ

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    /// <summary>
    /// 指定した秒数だけプレイヤーを無敵状態にする（Wave開始時や被弾直後に使用）
    /// </summary>
    public void ActivateInvincibility(float duration)
    {
        invincibleTimer = duration;
    }

    /// <summary>
    /// 現在プレイヤーが無敵状態かどうかを返す
    /// </summary>
    public bool IsInvincible()
    {
        return invincibleTimer > 0f;
    }

    void FixedUpdate()
    {
        // ゲームオーバー中は操作も録画も停止する
        if (GameManager.Instance.isGameOver) return;

        // 無敵時間のカウントダウンと点滅演出（半透明と不透明を高速で切り替える）
        if (invincibleTimer > 0f)
        {
            invincibleTimer -= Time.fixedDeltaTime;
            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = Mathf.PingPong(Time.time * 12f, 0.7f) + 0.3f;
                spriteRenderer.color = c;
            }
        }
        else if (spriteRenderer != null && spriteRenderer.color.a < 1f)
        {
            // 無敵時間が終わったら元の不透明な表示に戻す
            Color c = spriteRenderer.color;
            c.a = 1f;
            spriteRenderer.color = c;
        }

        // 1. 移動処理（斜め移動で速くならないようnormalizedで正規化し、画面内に制限する）
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector2 moveDir = new Vector2(h, v).normalized;
        Vector3 nextPos = transform.position + (Vector3)(moveDir * moveSpeed * Time.fixedDeltaTime);

        nextPos.x = Mathf.Clamp(nextPos.x, minBounds.x, maxBounds.x);
        nextPos.y = Mathf.Clamp(nextPos.y, minBounds.y, maxBounds.y);
        transform.position = nextPos;

        // 2. 照準処理（自機からマウスカーソルへの方向を計算し、回転させる）
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 lookDir = (Vector2)(mousePos - transform.position);
        float angle = Mathf.Atan2(lookDir.y, lookDir.x) * Mathf.Rad2Deg - 90f;
        transform.rotation = Quaternion.Euler(0, 0, angle);

        // 3. 射撃処理（左クリックまたはスペースキーで弾を生成）
        bool shootInput = Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space);
        bool didShoot = false;

        if (shootInput && Time.time >= nextFireTime)
        {
            Instantiate(playerBulletPrefab, transform.position + transform.up * 0.6f, transform.rotation);
            SoundManager.Instance?.PlayShoot(); // ← この1行を追加
            nextFireTime = Time.time + fireRate;
            didShoot = true;
        }

        // 4. このフレームの「位置・向き・射撃したか」を録画リストに記録する
        currentRecording.Add(new ActionFrame
        {
            position = transform.position,
            rotationZ = angle,
            isShooting = didShoot
        });
    }

    /// <summary>
    /// Wave終了時に録画データをコピーして渡し、次のWave用に記録をリセットする
    /// </summary>
    public List<ActionFrame> GetAndClearRecording()
    {
        var copy = new List<ActionFrame>(currentRecording);
        currentRecording.Clear();
        return copy;
    }
}
