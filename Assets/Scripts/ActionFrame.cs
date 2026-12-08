using UnityEngine;

/// <summary>
/// プレイヤーの1フレーム分の状態（座標・向き・射撃の有無）を保存するためのデータ構造
/// </summary>
[System.Serializable]
public struct ActionFrame
{
    public Vector2 position;   // その瞬間のワールド座標
    public float rotationZ;    // その瞬間のZ軸の回転角度（向いている方向）
    public bool isShooting;    // その瞬間に弾を発射したかどうか
}
