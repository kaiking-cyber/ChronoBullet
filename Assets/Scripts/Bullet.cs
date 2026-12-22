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
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        if (GameManager.Instance != null && (GameManager.Instance.isGameOver || GameManager.Instance.isPaused)) return;

        if (GameManager.Instance != null && GameManager.Instance.isGameOver) return;

        float moveDist = speed * Time.deltaTime;

        // 【すり抜け防止】現在の位置から次の位置までの間に "Obstacle" があるか線分チェック
        RaycastHit2D[] hits = Physics2D.RaycastAll(transform.position, transform.up, moveDist);
        for (int i = 0; hits.Length > i; i++)
        {
            if (hits[i].collider != null && hits[i].collider.gameObject.name.Contains("Obstacle"))
            {
                Destroy(gameObject);
                return;
            }
        }

        // 弾が向いている正面方向（transform.up）へ直進する
        transform.Translate(Vector3.up * moveDist);
    }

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
            // 【プレイヤーの弾が的（Target）に当たった場合】
            if (other.CompareTag("Target"))
            {
                SoundManager.Instance?.PlayExplosion();
                GameManager.Instance?.SpawnExplosion(other.transform.position, Color.yellow);
                Destroy(other.gameObject);
                GameManager.Instance?.OnTargetDestroyed();
                Destroy(gameObject);
            }
            // 【プレイヤーの弾がゴーストに当たった場合】
            else
            {
                GhostPlayer ghost = other.GetComponentInParent<GhostPlayer>();
                if (ghost != null)
                {
                    ghost.TakeDamage(1);
                    Destroy(gameObject);
                }
            }
        }
        else if (isEnemyBullet && other.CompareTag("Player"))
        {
            PlayerRecorder p = other.GetComponent<PlayerRecorder>();
            if (p != null && p.IsInvincible()) return;

            GameManager.Instance?.DamagePlayer(1);
            Destroy(gameObject);
        }
    }
}
