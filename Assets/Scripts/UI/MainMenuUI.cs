using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using SkyRoadsRacer.Core;

namespace SkyRoadsRacer.UI
{
    /// <summary>
    /// التحكم في القائمة الرئيسية: الشاشة الرئيسية، اختيار المسار، شرح التحكم، الإعدادات، ودوران منصة العرض
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Panels")]
        public GameObject homePanel;
        public GameObject trackSelectPanel;
        public GameObject howToPlayPanel;
        public GameObject settingsPanel;

        [Header("Settings Controls")]
        public Slider masterVolumeSlider;
        public Slider musicVolumeSlider;
        public Slider sfxVolumeSlider;
        public TMP_Text masterValText;
        public TMP_Text musicValText;
        public TMP_Text sfxValText;

        [Header("3D Showroom Turntable")]
        public Transform showcaseTurntable;
        public float turntableSpeed = 16f;

        private void Start()
        {
            Time.timeScale = 1f;
            GameSettings.ApplySavedSettings();
            SetPanel(homePanel);
            SetupSliders();
        }

        private void Update()
        {
            // تدوير منصة عرض السيارتين في الخلفية ثلاثية الأبعاد
            if (showcaseTurntable != null)
            {
                showcaseTurntable.Rotate(Vector3.up, turntableSpeed * Time.deltaTime, Space.World);
            }
        }

        private void SetupSliders()
        {
            if (masterVolumeSlider != null)
            {
                masterVolumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
                masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);
            }
            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
                musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
            }
            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
                sfxVolumeSlider.onValueChanged.AddListener(OnSfxVolumeChanged);
            }
            RefreshVolumeLabels();
        }

        // دوال الأزرار المرتبطة بـ UI OnClick
        public void ShowHomePanel() { PlayClick(); SetPanel(homePanel); }
        public void ShowTrackSelectPanel() { PlayClick(); SetPanel(trackSelectPanel); }
        public void ShowHowToPlayPanel() { PlayClick(); SetPanel(howToPlayPanel); }
        public void ShowSettingsPanel() { PlayClick(); SetPanel(settingsPanel); }

        public void LoadTrack1() { PlayClick(); SceneManager.LoadScene("Track1_World1_2"); }
        public void LoadTrack2() { PlayClick(); SceneManager.LoadScene("Track2_World10_2"); }
        public void QuitGame() { PlayClick(); Application.Quit(); }

        private void SetPanel(GameObject activePanel)
        {
            if (homePanel != null) homePanel.SetActive(homePanel == activePanel);
            if (trackSelectPanel != null) trackSelectPanel.SetActive(trackSelectPanel == activePanel);
            if (howToPlayPanel != null) howToPlayPanel.SetActive(howToPlayPanel == activePanel);
            if (settingsPanel != null) settingsPanel.SetActive(settingsPanel == activePanel);
        }

        public void OnMasterVolumeChanged(float value)
        {
            GameSettings.MasterVolume = value;
            ApplyAndRefreshAudio();
        }

        public void OnMusicVolumeChanged(float value)
        {
            GameSettings.MusicVolume = value;
            ApplyAndRefreshAudio();
        }

        public void OnSfxVolumeChanged(float value)
        {
            GameSettings.SfxVolume = value;
            ApplyAndRefreshAudio();
        }

        private void ApplyAndRefreshAudio()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.ApplyVolumes();
            RefreshVolumeLabels();
        }

        private void RefreshVolumeLabels()
        {
            if (masterValText != null) masterValText.text = Mathf.RoundToInt(GameSettings.MasterVolume * 100f) + "%";
            if (musicValText != null) musicValText.text = Mathf.RoundToInt(GameSettings.MusicVolume * 100f) + "%";
            if (sfxValText != null) sfxValText.text = Mathf.RoundToInt(GameSettings.SfxVolume * 100f) + "%";
        }

        private void PlayClick()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
        }
    }
}
