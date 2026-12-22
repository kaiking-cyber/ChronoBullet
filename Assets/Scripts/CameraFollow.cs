using System.Collections;
using UnityEngine;

/// <summary>
/// プレイヤーを滑らかに追尾し、被弾時のカメラ揺れも合成するカメラスクリプト
/// </summary>
public class CameraFollow : MonoBehaviour
{
    public static CameraFollow Instance { get; private set; }

    [Header("追尾対象")]
    public Transform target;              // 追尾するプレイヤーのTransform

    [Header("追尾の滑らかさ")]
    public float smoothSpeed = 8f;        // 大きいほど機敏に追従する

    [Header("カメラの移動限界（ステージ端の映しすぎ防止）")]
    public bool useBounds = true;
    public Vector2 minCameraPos = new Vector2(-4.5f, -2.0f);
    public Vector2 maxCameraPos = new Vector2(4.5f, 2.0f);

    private Vector3 currentBasePos;       // 揺れを含まない基本座標
    private Vector3 shakeOffset;          // 被弾時の揺れズレ量

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        currentBasePos = transform.position;

        if (target == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) target = p.transform;
        }
    }

    /// <summary>
    /// 外部（GameManagerなど）からカメラを揺らすときに呼ぶメソッド
    /// </summary>
    public void Shake(float duration, float magnitude)
    {
        StopAllCoroutines();
        StartCoroutine(ShakeCoroutine(duration, magnitude));
    }

    private IEnumerator ShakeCoroutine(float duration, float magnitude)
    {
        float elapsed = 0f;
        while (duration > elapsed)
        {
            elapsed += Time.deltaTime;
            float offsetX = Random.Range(-1f, 1f) * magnitude;
            float offsetY = Random.Range(-1f, 1f) * magnitude;
            shakeOffset = new Vector3(offsetX, offsetY, 0f);
            yield return null;
        }
        shakeOffset = Vector3.zero;
    }

    void LateUpdate()
    {
        if (target != null)
        {
            Vector3 desiredPos = new Vector3(target.position.x, target.position.y, -10f);

            if (useBounds)
            {
                desiredPos.x = Mathf.Clamp(desiredPos.x, minCameraPos.x, maxCameraPos.x);
                desiredPos.y = Mathf.Clamp(desiredPos.y, minCameraPos.y, maxCameraPos.y);
            }

            currentBasePos = Vector3.Lerp(currentBasePos, desiredPos, smoothSpeed * Time.deltaTime);
        }

        // 追尾座標 ＋ 揺れオフセット を最終位置として反映
        transform.position = currentBasePos + shakeOffset;
    }
}
