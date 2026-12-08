using UnityEngine;

/// <summary>
/// シーンをまたいでスコアや到達Waveなどのリザルト情報を共有する静的データクラス
/// </summary>
public static class GameData
{
    public static int lastScore = 0;          // 直前のプレイで獲得したスコア
    public static int lastWave = 1;           // 直前のプレイで到達したWave数
    public static string gameOverReason = ""; // ゲームオーバーの理由（DESTROYED! / TIME UP!）
    public static bool isNewRecord = false;   // ハイスコアを更新したかどうか
}
