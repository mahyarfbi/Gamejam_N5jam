using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("Audio")]
    public AudioSource bgmAudioSource;   // همون AudioSource ای که آهنگ را پخش می‌کند
    public AudioClip endGameClip;        // کلیپ صدای پایان بازی

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    // 🆕 قطع آهنگ فعلی و پخش صدای پایان بازی روی همون AudioSource
    public void PlayEndGameSound()
    {
        if (bgmAudioSource == null)
        {
            Debug.LogWarning("[SoundManager] bgmAudioSource ست نشده!");
            return;
        }

        bgmAudioSource.Stop();          // قطع کردن آهنگ
        bgmAudioSource.loop = false;    // مهم: خاموش کردن لوپ تا صدای پایان تکرار نشود
        bgmAudioSource.clip = endGameClip;

        if (endGameClip != null)
            bgmAudioSource.Play();
    }
}