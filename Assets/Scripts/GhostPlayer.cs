using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 過去のプレイヤーの録画データを再生し、消えずにエンドレスで往復ループ行動させるクラス
/// </summary>
public class GhostPlayer : MonoBehaviour
{
    public GameObject enemyBulletPrefab;       // ゴーストが発射する敵弾のプレハブ

    private List<ActionFrame> recordedFrames;  // 再生する1Wave分の行動履歴
    private int frameIndex = 0;                // 現在再生中のフレーム番号
    private int playDirection = 1;             // 再生方向（1 = 順再生, -1 = 逆再生）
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
        playDirection = 1;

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
            spriteRenderer.color = new Color(1f, 0.5f, 0.5f, 0.4f);
        }
    }

    void FixedUpdate()
    {
        // ゲームオーバー中はすべてのゴーストを停止させる
        if (GameManager.Instance.isGameOver) return;

        // スタン中のカウントダウン処理
        if (stunTimer > 0f)
        {
            stunTimer -= Time.fixedDeltaTime;
            if (stunTimer <= 0f && spriteRenderer != null)
            {
                spriteRenderer.color = Color.red;
            }
            return;
        }

        // 録画データが空の場合のみ安全のため消去する
        if (recordedFrames == null || recordedFrames.Count == 0)
        {
            Destroy(gameObject);
            return;
        }

        // 現在のフレームの座標・向き・射撃を再生する
        ActionFrame frame = recordedFrames[frameIndex];
        transform.position = frame.position;
        transform.rotation = Quaternion.Euler(0, 0, frame.rotationZ);

        if (frame.isShooting)
        {
            Instantiate(enemyBulletPrefab, transform.position + transform.up * 0.6f, transform.rotation);
        }

        // フレームを1つ進める（順再生なら+1、逆再生なら-1）
        frameIndex += playDirection;

        // 最後まで再生したら「逆再生」に切り替える（消滅させない）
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
        // 最初まで戻ったら再び「順再生」に切り替える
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
