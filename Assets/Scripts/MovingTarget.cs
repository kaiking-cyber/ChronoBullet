using UnityEngine;

/// <summary>
/// Wave 3以降で的を移動させ、画面端で跳ね返らせるコンポーネント
/// </summary>
public class MovingTarget : MonoBehaviour
{
    [Header("移動設定")]
    [Tooltip("移動が開始されるWave数")]
    public int startMoveWave = 3;

    [Tooltip("基本の移動速度")]
    public float baseSpeed = 2.5f;

    [Tooltip("1Waveごとの速度上昇量")]
    public float speedIncreasePerWave = 0.4f;

    [Header("反射する画面境界（Playerの移動範囲より少し内側）")]
    public Vector2 minBounds = new Vector2(-12.5f, -6.3f);
    public Vector2 maxBounds = new Vector2(12.5f, 6.3f);

    private Vector2 moveDirection;
    private float currentSpeed;
    private bool canMove = false;

    void Start()
    {
        // 現在のWave数を取得（GameManagerが見つからない場合は1とする）
        int wave = 1;
        GameManager gm = FindFirstObjectByType<GameManager>();
        if (gm != null)
        {
            wave = gm.currentWave;
        }

        // 指定Wave以上なら移動を有効化
        if (wave >= startMoveWave)
        {
            canMove = true;
            currentSpeed = baseSpeed + (wave - startMoveWave) * speedIncreasePerWave;

            // 斜め方向のランダムな角度を決定（真横・真縦を避けて単調さを防ぐ）
            float angle = Random.Range(25f, 65f) + 90f * Random.Range(0, 4);
            float rad = angle * Mathf.Deg2Rad;
            moveDirection = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)).normalized;
        }
    }

    void Update()
    {
        if (!canMove) return;

        // 移動処理
        Vector3 pos = transform.position + (Vector3)(moveDirection * currentSpeed * Time.deltaTime);

        // 左右の壁で跳ね返り
        if (pos.x < minBounds.x)
        {
            pos.x = minBounds.x;
            moveDirection.x = Mathf.Abs(moveDirection.x);
        }
        else if (pos.x > maxBounds.x)
        {
            pos.x = maxBounds.x;
            moveDirection.x = -Mathf.Abs(moveDirection.x);
        }

        // 上下の壁で跳ね返り
        if (pos.y < minBounds.y)
        {
            pos.y = minBounds.y;
            moveDirection.y = Mathf.Abs(moveDirection.y);
        }
        else if (pos.y > maxBounds.y)
        {
            pos.y = maxBounds.y;
            moveDirection.y = -Mathf.Abs(moveDirection.y);
        }

        transform.position = pos;
    }
}
