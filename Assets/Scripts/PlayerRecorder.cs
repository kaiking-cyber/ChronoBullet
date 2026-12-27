using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// プレイヤーの操作（Proコン完全対応の移動・照準・射撃・ポーズ切り替え）、無敵時間、パワーアップ、行動録画を行うクラス
/// </summary>
public class PlayerRecorder : MonoBehaviour
{
    [Header("プレイヤー設定")]
    public float moveSpeed = 6f;               // 自機の移動速度
    public GameObject playerBulletPrefab;      // 発射する自機弾のプレハブ
    public float fireRate = 0.2f;              // 連射間隔（秒）
    public float collisionRadius = 0.35f;      // 壁との衝突判定の半径

    [Header("コントローラー設定")]
    public float stickDeadzone = 0.2f;         // スティックの遊び（微細な傾き無視）

    [Header("パワーアップ状態")]
    public bool hasThreeWay = false;           // 3WAYショット解放フラグ

    [Header("移動範囲の制限（画面外への飛び出し防止）")]
    public Vector2 minBounds = new Vector2(-13.5f, -7.3f);
    public Vector2 maxBounds = new Vector2(13.5f, 7.3f);

    private float nextFireTime;
    private float invincibleTimer = 0f;
    private float currentAngle = 0f;
    private SpriteRenderer spriteRenderer;
    private List<ActionFrame> currentRecording = new List<ActionFrame>();
    private bool recordedShootThisFixedStep = false;
    private bool isManualPaused = false;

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

    public void UpgradeFireRate()
    {
        fireRate = Mathf.Max(0.08f, fireRate * 0.8f);
    }

    public void UpgradeMoveSpeed()
    {
        moveSpeed = Mathf.Min(11f, moveSpeed + 1.2f);
    }

    public void UnlockThreeWay()
    {
        hasThreeWay = true;
    }

    void Update()
    {
        Gamepad pad = Gamepad.current;

        // 0. ＋（Start）ボタンでのポーズ切り替え（パワーアップ選択中など、元からポーズ中の場合は無視）
        if (GameManager.Instance != null && !GameManager.Instance.isGameOver)
        {
            bool pausePressed = (pad != null && pad.startButton.wasPressedThisFrame)
                             || (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame);
            if (pausePressed)
            {
                if (!GameManager.Instance.isPaused)
                {
                    isManualPaused = true;
                    GameManager.Instance.isPaused = true;
                    Time.timeScale = 0f;
                }
                else if (isManualPaused)
                {
                    isManualPaused = false;
                    GameManager.Instance.isPaused = false;
                    Time.timeScale = 1f;
                }
            }
        }

        if (GameManager.Instance != null && (GameManager.Instance.isGameOver || GameManager.Instance.isPaused)) return;

        // 1. 無敵時間のカウントダウンと点滅演出
        if (invincibleTimer > 0f)
        {
            invincibleTimer -= Time.deltaTime;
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

        // 2. 移動入力の取得（Proコン左スティック優先、未入力時はキーボードWASD）
        Vector2 moveInput = Vector2.zero;
        if (pad != null && pad.leftStick.ReadValue().magnitude > stickDeadzone)
        {
            moveInput = pad.leftStick.ReadValue();
        }
        else if (Keyboard.current != null)
        {
            float h = (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed ? 1f : 0f)
                    - (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed ? 1f : 0f);
            float v = (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed ? 1f : 0f)
                    - (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed ? 1f : 0f);
            moveInput = new Vector2(h, v);
        }

        if (moveInput.magnitude > 1f) moveInput.Normalize();
        Vector2 delta = moveInput * moveSpeed * Time.deltaTime;

        Vector3 currentPos = transform.position;

        // X方向の移動チェック
        Vector3 tryX = new Vector3(
            Mathf.Clamp(currentPos.x + delta.x, minBounds.x, maxBounds.x),
            currentPos.y,
            currentPos.z
        );
        if (!IsBlockedByObstacle(tryX)) currentPos.x = tryX.x;

        // Y方向の移動チェック
        Vector3 tryY = new Vector3(
            currentPos.x,
            Mathf.Clamp(currentPos.y + delta.y, minBounds.y, maxBounds.y),
            currentPos.z
        );
        if (!IsBlockedByObstacle(tryY)) currentPos.y = tryY.y;

        transform.position = currentPos;

        // 3. 照準（弾を撃つ向き）の取得（Proコン右スティック優先）
        if (pad != null && pad.rightStick.ReadValue().magnitude > stickDeadzone)
        {
            Vector2 aimDir = pad.rightStick.ReadValue();
            currentAngle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0, 0, currentAngle);
        }
        else if (pad == null && Mouse.current != null && Camera.main != null)
        {
            Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
            Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(new Vector3(mouseScreenPos.x, mouseScreenPos.y, 0f));
            Vector2 lookDir = (Vector2)(mouseWorldPos - transform.position);
            currentAngle = Mathf.Atan2(lookDir.y, lookDir.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0, 0, currentAngle);
        }

        // 4. 射撃入力の取得（Proコン L / R / ZL / ZR ボタン）
        bool padShoot = false;
        if (pad != null)
        {
            padShoot = pad.leftShoulder.isPressed
                    || pad.rightShoulder.isPressed
                    || pad.leftTrigger.isPressed
                    || pad.rightTrigger.isPressed;
        }

        bool pcShoot = (Mouse.current != null && Mouse.current.leftButton.isPressed)
                    || (Keyboard.current != null && Keyboard.current.spaceKey.isPressed);

        if ((padShoot || pcShoot) && Time.time >= nextFireTime)
        {
            FireBullets();
            SoundManager.Instance?.PlayShoot();
            nextFireTime = Time.time + fireRate;
            recordedShootThisFixedStep = true;
        }
    }

    void FixedUpdate()
    {
        if (GameManager.Instance != null && (GameManager.Instance.isGameOver || GameManager.Instance.isPaused)) return;

        currentRecording.Add(new ActionFrame
        {
            position = transform.position,
            rotationZ = currentAngle,
            isShooting = recordedShootThisFixedStep
        });
        recordedShootThisFixedStep = false;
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
