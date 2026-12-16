using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// リザルト画面の結果表示と、リトライ・タイトル戻りボタンを制御するクラス
/// </summary>
public class ResultManager : MonoBehaviour
{
    public TextMeshProUGUI resultText; // 結果を表示するテキスト

    void Start()
    {
        int highScore = PlayerPrefs.GetInt("HighScore", 0);
        string recordBadge = GameData.isNewRecord ? "\n<color=yellow>★ NEW RECORD! ★</color>" : "";

        if (resultText != null)
        {
            resultText.text =
                $"{GameData.gameOverReason}\n\n" +
                $"REACHED WAVE: {GameData.lastWave}\n" +
                $"FINAL SCORE: {GameData.lastScore}\n" +
                $"BEST SCORE: {highScore}" +
                recordBadge;
        }
    }

    /// <summary>
    /// リトライボタンが押されたときにゲーム本編を再開する
    /// </summary>
    public void OnRetryButtonClicked()
    {
        SoundManager.Instance?.PlayClick(); // ← ボタンクリック音
        SceneManager.LoadScene("GameScene");
    }

    /// <summary>
    /// タイトルボタンが押されたときにタイトル画面へ戻る
    /// </summary>
    public void OnTitleButtonClicked()
    {
        SoundManager.Instance?.PlayClick(); // ← ボタンクリック音
        SceneManager.LoadScene("TitleScene");
    }
}
