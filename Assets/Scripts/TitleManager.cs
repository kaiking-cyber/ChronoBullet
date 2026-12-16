using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// タイトル画面のハイスコア表示とゲーム開始ボタンを制御するクラス
/// </summary>
public class TitleManager : MonoBehaviour
{
    public TextMeshProUGUI bestScoreText; // ハイスコア表示用テキスト（任意）

    void Start()
    {
        // 保存されているハイスコアを読み込んで表示する
        int highScore = PlayerPrefs.GetInt("HighScore", 0);
        if (bestScoreText != null)
        {
            bestScoreText.text = $"BEST SCORE: {highScore}";
        }
    }

    /// <summary>
    /// スタートボタンが押されたときに呼ばれ、ゲーム本編シーンを読み込む
    /// </summary>
    public void OnStartButtonClicked()
    {
        SoundManager.Instance?.PlayClick(); // ← ボタンクリック音
        SceneManager.LoadScene("GameScene");
    }

}
