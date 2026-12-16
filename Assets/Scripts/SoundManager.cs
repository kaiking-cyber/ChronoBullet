using UnityEngine;

/// <summary>
/// 外部音源ファイルなしで、プログラムから直接レトロゲーム風の効果音（SE）を生成・再生するクラス
/// </summary>
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance;

    private AudioSource audioSource;
    private AudioClip shootClip;      // 自機の射撃音
    private AudioClip explosionClip;  // 的・自機の爆発音
    private AudioClip stunClip;       // ゴーストのスタン命中音
    private AudioClip damageClip;     // プレイヤーの被弾警告音
    private AudioClip clickClip;      // UIボタンのクリック音

    void Awake()
    {
        // シーンをまたいで常に1つだけ存在するようにする（タイトル・ゲーム・リザルト共通で使える）
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // 音を鳴らすための AudioSource コンポーネントを自動追加
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        // 起動時に5種類の効果音波形を自動生成する
        shootClip = CreateSweepClip("Shoot", 880f, 220f, 0.08f, 0.25f);
        explosionClip = CreateNoiseClip("Explosion", 0.35f, 0.45f);
        stunClip = CreateSweepClip("Stun", 500f, 1200f, 0.12f, 0.25f);
        damageClip = CreateSweepClip("Damage", 200f, 60f, 0.28f, 0.5f);
        clickClip = CreateSweepClip("Click", 1000f, 1400f, 0.05f, 0.3f);
    }

    // --- 外部から呼び出す再生メソッド ---
    public void PlayShoot() { if (audioSource != null) audioSource.PlayOneShot(shootClip); }
    public void PlayExplosion() { if (audioSource != null) audioSource.PlayOneShot(explosionClip); }
    public void PlayStun() { if (audioSource != null) audioSource.PlayOneShot(stunClip); }
    public void PlayDamage() { if (audioSource != null) audioSource.PlayOneShot(damageClip); }
    public void PlayClick() { if (audioSource != null) audioSource.PlayOneShot(clickClip); }

    /// <summary>
    /// 周波数が変化する電子音（レーザー・ヒット音・警告音）を生成する
    /// </summary>
    AudioClip CreateSweepClip(string name, float startFreq, float endFreq, float duration, float volume)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.FloorToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float freq = Mathf.Lerp(startFreq, endFreq, t);
            phase += 2f * Mathf.PI * freq / sampleRate;
            // 矩形波とサイン波を混ぜてファミコン〜アーケード風の芯のある音にする
            float wave = Mathf.Sign(Mathf.Sin(phase)) * 0.5f + Mathf.Sin(phase) * 0.5f;
            float envelope = 1f - t; // 最後に音がフェードアウトしてプチノイズを防ぐ
            samples[i] = wave * envelope * volume;
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>
    /// ホワイトノイズを減衰させた爆発音を生成する
    /// </summary>
    AudioClip CreateNoiseClip(string name, float duration, float volume)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.FloorToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];
        System.Random rand = new System.Random();

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float noise = (float)(rand.NextDouble() * 2.0 - 1.0);
            float envelope = Mathf.Pow(1f - t, 2f); // 急激に減衰する爆発の余韻
            samples[i] = noise * envelope * volume;
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
