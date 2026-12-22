using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// プレイヤーの操作（移動・照準・射撃）、無敵時間、パワーアップ状態、行動録画を行うクラス
/// </summary>
public class PlayerRecorder : MonoBehaviour
{
    [Header("プレイヤー設定")]
    public float moveSpeed = 6f;               // 自機の移動速度
    public GameObject playerBulletPrefab;      // 発射する自機弾のプレハブ
    public float fireRate = 0.2f;              // 連射間隔（秒）
    public float collisionRadius = 0.42f;      // 壁との衝突判定の半径

    [Header("パワーアップ状態")]
    public bool hasThreeWay = false;           // 3WAYショット解放フラグ

    [Header("移動範囲の制限（画面外への飛び出し防止）")]
    public Vector2 minBounds = new Vector2(-13.5f, -7.3f);
    public Vector2 maxBounds = new Vector2(13.5f, 7.3f);

    private float nextFireTime;
    private float invincibleTimer = 0f;
    private SpriteRenderer spriteRenderer;
    private List<ActionFrame> currentRecording = new List<ActionFrame>();

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void ActivateInvincibility(float duration)
    {
        invincibleTimer = duration;
    }

    public bool IsInvincible()
    {
        return invincibleTimer > 0f;
    }

    // --- パワーアップ適用メソッド ---
    public void UpgradeFireRate()
    {
        fireRate = Mathf.Max(0.08f, fireRate * 0.8f); // 連射速度20%アップ（上限あり）
    }

    public void UpgradeMoveSpeed()
    {
        moveSpeed = Mathf.Min(11f, moveSpeed + 1.2f);   // 移動速度アップ（上限あり）
    }

    public void UnlockThreeWay()
    {
        hasThreeWay = true;
    }

    void FixedUpdate()
    {
        if (GameManager.Instance != null && (GameManager.Instance.isGameOver || GameManager.Instance.isPaused)) return;

        // 無敵時間のカウントダウンと点滅演出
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
        else if (spriteRenderer != null && 1f > spriteRenderer.color.a)
        {
            Color c = spriteRenderer.color;
            c.a = 1f;
            spriteRenderer.color = c;
        }

        // 1. 移動処理（壁ブロック判定付き）
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector2 moveDir = new Vector2(h, v).normalized;
        Vector2 delta = moveDir * moveSpeed * Time.fixedDeltaTime;

        Vector3 currentPos = transform.position;

        Vector3 tryX = new Vector3(
            Mathf.Clamp(currentPos.x + delta.x, minBounds.x, maxBounds.x),
            currentPos.y,
            currentPos.z
        );
        if (!IsBlockedByObstacle(tryX)) currentPos.x = tryX.x;

        Vector3 tryY = new Vector3(
            currentPos.x,
            Mathf.Clamp(currentPos.y + delta.y, minBounds.y, maxBounds.y),
            currentPos.z
        );
        if (!IsBlockedByObstacle(tryY)) currentPos.y = tryY.y;

        transform.position = currentPos;

        // 2. 照準処理
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 lookDir = (Vector2)(mousePos - transform.position);
        float angle = Mathf.Atan2(lookDir.y, lookDir.x) * Mathf.Rad2Deg - 90f;
        transform.rotation = Quaternion.Euler(0, 0, angle);

        // 3. 射撃処理（通常または3WAY）
        bool shootInput = Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space);
        bool didShoot = false;

        if (shootInput && Time.time >= nextFireTime)
        {
            FireBullets();
            SoundManager.Instance?.PlayShoot();
            nextFireTime = Time.time + fireRate;
            didShoot = true;
        }

        // 4. 行動録画
        currentRecording.Add(new ActionFrame
        {
            position = transform.position,
            rotationZ = angle,
            isShooting = didShoot
        });
    }

    private void FireBullets()
    {
        Vector3 spawnPos = transform.position + transform.up * 0.6f;
        Instantiate(playerBulletPrefab, spawnPos, transform.rotation);

        if (hasThreeWay)
        {
            Quaternion leftRot = transform.rotation * Quaternion.Euler(0f, 0f, 15f);
            Quaternion rightRot = transform.rotation * Quaternion.Euler(0f, 0f, -15f);
            Instantiate(playerBulletPrefab, spawnPos, leftRot);
            Instantiate(playerBulletPrefab, spawnPos, rightRot);
        }
    }

    private bool IsBlockedByObstacle(Vector2 targetPos)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(targetPos, collisionRadius);
        for (int i = 0; hits.Length > i; i++)
        {
            if (hits[i] != null && hits[i].gameObject.name.Contains("Obstacle"))
            {
                return true;
            }
        }
        return false;
    }

    public List<ActionFrame> GetAndClearRecording()
    {
        var copy = new List<ActionFrame>(currentRecording);
        currentRecording.Clear();
        return copy;
    }
}
