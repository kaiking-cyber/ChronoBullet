using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 過去のプレイヤーの録画データを再生し、敵（ゴースト）として動かすクラス
/// </summary>
public class GhostPlayer : MonoBehaviour
{
    public GameObject enemyBulletPrefab;       // ゴーストが発射する敵弾のプレハブ

    private List<ActionFrame> recordedFrames;  // 再生する1Wave分の行動履歴
    private int frameIndex = 0;                // 現在再生中のフレーム番号
    private float stunTimer = 0f;              // スタン（行動停止）の残り時間
    private SpriteRenderer spriteRenderer;     // 色変更用のスプライト描画コンポーネント

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    /// <summary>
    /// 生成直後にGameManagerから呼ばれ、再生する行動履歴と初期位置をセットする
    /// </summary>
    public void Initialize(List<ActionFrame> recording)
    {
        recordedFrames = recording;
        frameIndex = 0;
        if (recordedFrames != null && recordedFrames.Count > 0)
        {
            transform.position = recordedFrames[0].position;
            transform.rotation = Quaternion.Euler(0, 0, recordedFrames[0].rotationZ);
        }
    }

    /// <summary>
    /// プレイヤーの弾が当たったときに呼ばれ、指定秒数だけ動きと射撃を止める
    /// </summary>
    public void Stun(float duration)
    {
        stunTimer = duration;
        if (spriteRenderer != null)
        {
            // スタン中であることが視覚的にわかるよう半透明の薄ピンク色にする
            spriteRenderer.color = new Color(1f, 0.5f, 0.5f, 0.4f);
        }
    }

    void FixedUpdate()
    {
        // ゲームオーバー中はすべてのゴーストを停止させる
        if (GameManager.Instance.isGameOver) return;

        // スタン中のカウントダウン処理（スタン中は移動も射撃もせずその場に留まる）
        if (stunTimer > 0f)
        {
            stunTimer -= Time.fixedDeltaTime;
            if (stunTimer <= 0f && spriteRenderer != null)
            {
                // スタン解除時に元の赤色に戻す
                spriteRenderer.color = Color.red;
            }
            return;
        }

        // 録画データが空、または最後のフレームまで再生し終えたら消滅する
        if (recordedFrames == null || frameIndex >= recordedFrames.Count)
        {
            Destroy(gameObject);
            return;
        }

        // 記録された座標・向き・射撃タイミングをそのまま再現する
        ActionFrame frame = recordedFrames[frameIndex];
        transform.position = frame.position;
        transform.rotation = Quaternion.Euler(0, 0, frame.rotationZ);

        if (frame.isShooting)
        {
            Instantiate(enemyBulletPrefab, transform.position + transform.up * 0.6f, transform.rotation);
        }

        frameIndex++;
    }
}
