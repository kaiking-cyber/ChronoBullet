using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 過去のプレイヤーの録画データを再生し、プレイヤーの弾を2発当てると撃破できるクラス
/// </summary>
public class GhostPlayer : MonoBehaviour
{
    [Header("ゴースト設定")]
    public GameObject enemyBulletPrefab;       // ゴーストが発射する敵弾のプレハブ
    public int maxGhostHP = 2;                 // 撃破に必要な命中弾数

    private int currentGhostHP;                // 現在の残り耐久力
    private List<ActionFrame> recordedFrames;  // 再生する1Wave分の行動履歴
    private int frameIndex = 0;                // 現在再生中のフレーム番号
    private int playDirection = 1;             // 再生方向（1 = 順再生, -1 = 逆再生）
    private float hitFlashTimer = 0f;          // 被弾時に白く光る演出タイマー
    private SpriteRenderer spriteRenderer;     // 色変更用のスプライト描画コンポーネント

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    /// <summary>
    /// 生成直後にGameManagerから呼ばれ、再生する行動履歴と初期HPをセットする
    /// </summary>
    public void Initialize(List<ActionFrame> recording)
    {
        recordedFrames = recording;
        frameIndex = 0;
        playDirection = 1;
        currentGhostHP = maxGhostHP;

        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.red;
        }

        if (recordedFrames != null && recordedFrames.Count > 0)
        {
            transform.position = recordedFrames[0].position;
            transform.rotation = Quaternion.Euler(0, 0, recordedFrames[0].rotationZ);
        }
    }

    /// <summary>
    /// プレイヤーの弾が当たったときに呼ばれ、ダメージを与えてHPが0になったら撃破する
    /// </summary>
    public void TakeDamage(int damage)
    {
        currentGhostHP -= damage;

        if (currentGhostHP <= 0)
        {
            SoundManager.Instance?.PlayExplosion();
            GameManager.Instance?.SpawnExplosion(transform.position, new Color(1f, 0.3f, 0.3f));
            GameManager.Instance?.OnGhostDestroyed();
            Destroy(gameObject);
        }
        else
        {
            SoundManager.Instance?.PlayStun();
            hitFlashTimer = 0.12f;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.white;
            }
        }
    }

    void FixedUpdate()
    {
        if (GameManager.Instance != null && (GameManager.Instance.isGameOver || GameManager.Instance.isPaused)) return;

        if (GameManager.Instance.isGameOver) return;

        if (hitFlashTimer > 0f)
        {
            hitFlashTimer -= Time.fixedDeltaTime;
            if (hitFlashTimer <= 0f && spriteRenderer != null)
            {
                spriteRenderer.color = Color.red;
            }
        }

        if (recordedFrames == null || recordedFrames.Count == 0)
        {
            Destroy(gameObject);
            return;
        }

        ActionFrame frame = recordedFrames[frameIndex];
        transform.position = frame.position;
        transform.rotation = Quaternion.Euler(0, 0, frame.rotationZ);

        if (frame.isShooting)
        {
            Instantiate(enemyBulletPrefab, transform.position + transform.up * 0.6f, transform.rotation);
        }

        frameIndex += playDirection;

        if (frameIndex >= recordedFrames.Count)
        {
            if (recordedFrames.Count > 1)
            {
                frameIndex = recordedFrames.Count - 2;
                playDirection = -1;
            }
            else
            {
                frameIndex = 0;
            }
        }
        else if (frameIndex < 0)
        {
            if (recordedFrames.Count > 1)
            {
                frameIndex = 1;
                playDirection = 1;
            }
            else
            {
                frameIndex = 0;
            }
        }
    }
}
