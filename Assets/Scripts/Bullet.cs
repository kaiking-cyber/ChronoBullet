using UnityEngine;

/// <summary>
/// 自機の弾およびゴーストの弾の移動と命中判定を行うクラス
/// </summary>
public class Bullet : MonoBehaviour
{
    public float speed = 12f;          // 弾の飛行速度
    public float lifeTime = 3f;        // 画面外に飛んだ弾が自動消滅するまでの秒数
    public bool isEnemyBullet = false; // trueならゴーストの敵弾、falseならプレイヤーの弾

    void Start()
    {
        // メモリ負荷を防ぐため、一定時間経過したら自動的に弾を消去する
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        // ゲームオーバーになったら弾の動きを止める
        if (GameManager.Instance.isGameOver) return;

        // 弾が向いている正面方向（transform.up）へ直進する
        transform.Translate(Vector3.up * speed * Time.deltaTime);
    }

    /// <summary>
    /// 他のコライダー（Is Trigger）と重なった瞬間に呼ばれる当たり判定処理
    /// </summary>
    void OnTriggerEnter2D(Collider2D other)
    {
        // 【障害物ブロックに当たった場合】名前に "Obstacle" を含むオブジェクトなら弾を消して防ぐ
        if (other.gameObject.name.Contains("Obstacle"))
        {
            Destroy(gameObject);
            return;
        }

        if (!isEnemyBullet)
        {
            if (other.CompareTag("Target"))
            {
                SoundManager.Instance?.PlayExplosion();
                GameManager.Instance.SpawnExplosion(other.transform.position, Color.yellow);
                Destroy(other.gameObject);
                GameManager.Instance.OnTargetDestroyed();
                Destroy(gameObject);
            }
            else if (other.TryGetComponent<GhostPlayer>(out GhostPlayer ghost))
            {
                SoundManager.Instance?.PlayStun();
                ghost.Stun(1.5f);
                Destroy(gameObject);
            }
        }
        else if (isEnemyBullet && other.CompareTag("Player"))
        {
            // 【ゴースト（敵）の弾がプレイヤーに当たった場合】
            PlayerRecorder p = other.GetComponent<PlayerRecorder>();
            // プレイヤーが無敵時間中であれば弾を素通りさせる
            if (p != null && p.IsInvincible()) return;

            // 即ゲームオーバーではなく1ダメージを与える
            GameManager.Instance.DamagePlayer(1);
            Destroy(gameObject);
        }
    }
}
