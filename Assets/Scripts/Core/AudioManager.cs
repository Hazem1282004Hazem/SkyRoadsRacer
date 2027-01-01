using UnityEngine;

namespace SkyRoadsRacer.Core
{
    /// <summary>
    /// حفظ واسترجاع إعدادات الصوت والجودة باستخدام PlayerPrefs مع تخزين مؤقت في الذاكرة لمنع القراءة المتكررة كل إطار
    /// </summary>
    public static class GameSettings
    {
        private const string MasterKey = "SR_MasterVol";
        private const string MusicKey = "SR_MusicVol";
        private const string SfxKey = "SR_SfxVol";

        private static bool loaded;
        private static float cachedMaster = 0.85f;
        private static float cachedMusic = 0.45f;
        private static float cachedSfx = 0.85f;

        private static void EnsureLoaded()
        {
            if (loaded) return;
            cachedMaster = PlayerPrefs.GetFloat(MasterKey, 0.85f);
            cachedMusic = PlayerPrefs.GetFloat(MusicKey, 0.45f);
            cachedSfx = PlayerPrefs.GetFloat(SfxKey, 0.85f);
            loaded = true;
        }

        public static float MasterVolume
        {
            get { EnsureLoaded(); return cachedMaster; }
            set
            {
                EnsureLoaded();
                cachedMaster = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MasterKey, cachedMaster);
                AudioListener.volume = cachedMaster;
                PlayerPrefs.Save();
            }
        }

        public static float MusicVolume
        {
            get { EnsureLoaded(); return cachedMusic; }
            set
            {
                EnsureLoaded();
                cachedMusic = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicKey, cachedMusic);
                PlayerPrefs.Save();
            }
        }

        public static float SfxVolume
        {
            get { EnsureLoaded(); return cachedSfx; }
            set
            {
                EnsureLoaded();
                cachedSfx = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(SfxKey, cachedSfx);
                PlayerPrefs.Save();
            }
        }

        // تطبيق مستوى الصوت المحفوظ عند بداية أي مشهد
        public static void ApplySavedSettings()
        {
            AudioListener.volume = MasterVolume;
        }
    }

    /// <summary>
    /// مدير الصوتيات المركزي: يتحكم في موسيقى الخلفية والمؤثرات الصوتية للعبة
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        public AudioSource musicSource;
        public AudioSource sfxSource;

        [Header("Music Clips")]
        public AudioClip menuMusic;
        public AudioClip raceMusic;

        [Header("Gameplay SFX Clips")]
        public AudioClip powerUpClip;
        public AudioClip nitroClip;
        public AudioClip shieldClip;
        public AudioClip jumpClip;
        public AudioClip collisionClip;
        public AudioClip checkpointClip;
        public AudioClip respawnClip;
        public AudioClip countdownClip;
        public AudioClip goClip;
        public AudioClip trapClip;
        public AudioClip winClip;
        public AudioClip uiClickClip;

        [Header("Mode")]
        public bool playMenuMusicOnStart = false;

        private void Awake()
        {
            // التأكد من وجود نسخة واحدة فقط من مدير الصوت في المشهد
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            GameSettings.ApplySavedSettings();

            // إنشاء مصادر الصوت تلقائياً إذا لم تكن مضافة
            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.playOnAwake = false;
            }
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
            }
        }

        private void Start()
        {
            ApplyVolumes();
            // تشغيل موسيقى القائمة أو موسيقى السباق حسب نوع المشهد
            AudioClip startClip = playMenuMusicOnStart ? menuMusic : raceMusic;
            if (startClip != null)
            {
                musicSource.clip = startClip;
                musicSource.loop = true;
                musicSource.Play();
            }
        }

        public void ApplyVolumes()
        {
            AudioListener.volume = GameSettings.MasterVolume;
            if (musicSource != null) musicSource.volume = GameSettings.MusicVolume;
            if (sfxSource != null) sfxSource.volume = GameSettings.SfxVolume;
        }

        // تشغيل أي مؤثر صوتي مرة واحدة مع مراعاة مستوى الصوت
        public void PlaySfx(AudioClip clip, float scale = 1f)
        {
            if (clip == null || sfxSource == null) return;
            sfxSource.PlayOneShot(clip, Mathf.Clamp01(scale) * GameSettings.SfxVolume);
        }

        // دوال مختصرة واضحة لكل حدث صوتي في اللعبة
        public void PlayPowerUp() { PlaySfx(powerUpClip, 0.95f); }
        public void PlayNitro() { PlaySfx(nitroClip, 0.9f); }
        public void PlayShield() { PlaySfx(shieldClip, 0.85f); }
        public void PlayJump() { PlaySfx(jumpClip, 0.85f); }
        public void PlayCollision(float intensity = 1f) { PlaySfx(collisionClip, Mathf.Clamp(intensity, 0.35f, 1f)); }
        public void PlayCheckpoint() { PlaySfx(checkpointClip, 0.8f); }
        public void PlayRespawn() { PlaySfx(respawnClip, 0.85f); }
        public void PlayCountdown() { PlaySfx(countdownClip, 0.9f); }
        public void PlayGo() { PlaySfx(goClip, 1f); }
        public void PlayTrap() { PlaySfx(trapClip, 0.9f); }
        public void PlayWin() { PlaySfx(winClip, 1f); }
        public void PlayClick() { PlaySfx(uiClickClip, 0.7f); }
    }
}
