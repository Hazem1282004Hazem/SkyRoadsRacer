using UnityEngine;
using UnityEngine.UI;
using TMPro;
using SkyRoadsRacer.Core;
using SkyRoadsRacer.Vehicle;

namespace SkyRoadsRacer.UI
{
    /// <summary>
    /// واجهة السباق للشاشة المقسومة: عداد السرعة، النيترو، اللفات، المراكز، الخريطة المصغرة، الإيقاف والفوز
    /// </summary>
    public class RaceHUD : MonoBehaviour
    {
        [Header("Player 1 HUD")]
        public TMP_Text p1SpeedText;
        public TMP_Text p1LapText;
        public TMP_Text p1PositionText;
        public TMP_Text p1PowerUpText;
        public TMP_Text p1ToastText;
        public Image p1NitroFill;

        [Header("Player 2 HUD")]
        public TMP_Text p2SpeedText;
        public TMP_Text p2LapText;
        public TMP_Text p2PositionText;
        public TMP_Text p2PowerUpText;
        public TMP_Text p2ToastText;
        public Image p2NitroFill;

        [Header("Shared Race HUD")]
        public TMP_Text trackTitleText;
        public TMP_Text raceTimerText;
        public TMP_Text countdownText;

        [Header("Live Mini-Map")]
        public RectTransform minimapArea;
        public RectTransform p1MapDot;
        public RectTransform p2MapDot;
        public Vector2 trackBoundsMin = new Vector2(-110f, -30f);
        public Vector2 trackBoundsMax = new Vector2(110f, 320f);

        [Header("Overlays")]
        public GameObject pausePanel;
        public GameObject winnerPanel;
        public TMP_Text winnerTitleText;
        public TMP_Text winnerDetailsText;

        // تخزين آخر القيم المعروضة لتحديث نصوص الواجهة فقط عند حدوث تغيير فعلي (يمنع GC وإعادة بناء Canvas كل إطار)
        private struct PlayerHudCache
        {
            public int speed;
            public int lap;
            public bool finished;
            public int position;
            public int powerState;
            public int powerTenths;
            public bool toastVisible;
            public string toastText;
        }

        private PlayerHudCache p1Cache = new PlayerHudCache { speed = -1, lap = -1, position = -1, powerState = -1, powerTenths = -1 };
        private PlayerHudCache p2Cache = new PlayerHudCache { speed = -1, lap = -1, position = -1, powerState = -1, powerTenths = -1 };
        private int lastTimerStep = -1;
        private bool lastCountdownVisible;
        private string lastCountdownText = "";
        private bool lastPauseVisible;
        private bool lastWinnerVisible;

        private void Start()
        {
            if (pausePanel != null) pausePanel.SetActive(false);
            if (winnerPanel != null) winnerPanel.SetActive(false);
            if (countdownText != null) countdownText.gameObject.SetActive(false);
            if (p1ToastText != null) p1ToastText.gameObject.SetActive(false);
            if (p2ToastText != null) p2ToastText.gameObject.SetActive(false);
            if (trackTitleText != null && RaceManager.Instance != null)
            {
                trackTitleText.text = RaceManager.Instance.trackDisplayName;
            }
        }

        private void Update()
        {
            RaceManager rm = RaceManager.Instance;
            if (rm == null) return;

            UpdatePlayerHUD(rm.player1, rm.Player1Position, rm.totalLaps, p1SpeedText, p1LapText, p1PositionText, p1PowerUpText, p1ToastText, p1NitroFill, ref p1Cache);
            UpdatePlayerHUD(rm.player2, rm.Player2Position, rm.totalLaps, p2SpeedText, p2LapText, p2PositionText, p2PowerUpText, p2ToastText, p2NitroFill, ref p2Cache);

            // تحديث مؤقت السباق 20 مرة بالثانية بدلاً من إعادة بناء النص في كل إطار بلا داعٍ
            if (raceTimerText != null)
            {
                int timerStep = Mathf.FloorToInt(rm.RaceElapsedTime * 20f);
                if (timerStep != lastTimerStep)
                {
                    lastTimerStep = timerStep;
                    raceTimerText.text = FormatTime(rm.RaceElapsedTime);
                }
            }

            if (countdownText != null)
            {
                bool showCountdown = !string.IsNullOrEmpty(rm.CountdownText);
                if (showCountdown != lastCountdownVisible)
                {
                    lastCountdownVisible = showCountdown;
                    countdownText.gameObject.SetActive(showCountdown);
                }
                if (showCountdown && rm.CountdownText != lastCountdownText)
                {
                    lastCountdownText = rm.CountdownText;
                    countdownText.text = lastCountdownText;
                }
            }

            UpdateMiniMapDot(rm.player1, p1MapDot);
            UpdateMiniMapDot(rm.player2, p2MapDot);

            if (pausePanel != null)
            {
                bool paused = rm.CurrentState == RaceState.Paused;
                if (paused != lastPauseVisible)
                {
                    lastPauseVisible = paused;
                    pausePanel.SetActive(paused);
                }
            }

            if (winnerPanel != null)
            {
                bool finished = rm.CurrentState == RaceState.Finished;
                if (finished != lastWinnerVisible)
                {
                    lastWinnerVisible = finished;
                    if (finished) ShowWinnerDetails(rm);
                    winnerPanel.SetActive(finished);
                }
            }
        }

        private void UpdatePlayerHUD(
            CarController car, int position, int totalLaps,
            TMP_Text speedTxt, TMP_Text lapTxt, TMP_Text posTxt, TMP_Text pwrTxt, TMP_Text toastTxt, Image nitroBar,
            ref PlayerHudCache cache)
        {
            if (car == null) return;

            if (speedTxt != null)
            {
                int spd = Mathf.RoundToInt(car.SpeedKmh);
                if (spd != cache.speed)
                {
                    cache.speed = spd;
                    speedTxt.SetText("{0:000} <size=55%>KM/H</size>", spd);
                }
            }

            if (lapTxt != null && (car.CurrentLap != cache.lap || car.HasFinished != cache.finished))
            {
                cache.lap = car.CurrentLap;
                cache.finished = car.HasFinished;
                if (car.HasFinished) lapTxt.text = "FINISHED!";
                else lapTxt.text = "LAP " + car.CurrentLap + " / " + totalLaps;
            }

            if (posTxt != null && position != cache.position)
            {
                cache.position = position;
                posTxt.SetText(position == 1 ? "1ST" : "2ND");
                posTxt.color = position == 1 ? new Color(1f, 0.85f, 0.2f) : new Color(0.75f, 0.85f, 0.95f);
            }

            if (nitroBar != null) nitroBar.fillAmount = Mathf.Clamp01(car.CurrentNitro / Mathf.Max(1f, car.maxNitro));

            if (pwrTxt != null)
            {
                int state = 0;
                int tenths = 0;
                if (car.HasFinished) state = 1;
                else if (car.IsShieldActive) { state = 2; tenths = Mathf.CeilToInt(car.ShieldTimeRemaining * 10f); }
                else if (car.IsSlowed) { state = 3; tenths = Mathf.CeilToInt(car.SlowTimeRemaining * 10f); }
                else if (car.HasEmpPowerUp) state = 4;
                else if (car.IsNitroActive) state = 5;

                if (state != cache.powerState || tenths != cache.powerTenths)
                {
                    cache.powerState = state;
                    cache.powerTenths = tenths;
                    if (state == 1) pwrTxt.text = "TIME: " + FormatTime(car.FinishTime);
                    else if (state == 2) pwrTxt.SetText("SHIELD: {0:1}s", tenths * 0.1f);
                    else if (state == 3) pwrTxt.SetText("SLOWED: {0:1}s", tenths * 0.1f);
                    else if (state == 4) pwrTxt.SetText("READY: EMP TRAP");
                    else if (state == 5) pwrTxt.SetText("NITRO ENGAGED!");
                    else pwrTxt.SetText("NITRO / BOOST READY");
                }
            }

            if (toastTxt != null)
            {
                bool showToast = car.StatusNotificationTimer > 0f && !string.IsNullOrEmpty(car.StatusNotification);
                if (showToast != cache.toastVisible)
                {
                    cache.toastVisible = showToast;
                    toastTxt.gameObject.SetActive(showToast);
                }
                if (showToast && car.StatusNotification != cache.toastText)
                {
                    cache.toastText = car.StatusNotification;
                    toastTxt.text = cache.toastText;
                }
            }
        }

        private void UpdateMiniMapDot(CarController car, RectTransform dot)
        {
            if (car == null || dot == null || minimapArea == null) return;
            float normX = Mathf.InverseLerp(trackBoundsMin.x, trackBoundsMax.x, car.transform.position.x);
            float normZ = Mathf.InverseLerp(trackBoundsMin.y, trackBoundsMax.y, car.transform.position.z);
            Rect area = minimapArea.rect;
            dot.anchoredPosition = new Vector2((normX - 0.5f) * area.width * 0.88f, (normZ - 0.5f) * area.height * 0.88f);
        }

        // عرض اسم الفائز وأزمنة إنهاء كلا اللاعبين بدقة في شاشة النتائج
        private void ShowWinnerDetails(RaceManager rm)
        {
            if (winnerTitleText != null)
            {
                string winName = rm.Winner != null ? rm.Winner.playerName.ToUpperInvariant() : "RACE COMPLETE";
                winnerTitleText.text = winName + " WINS!";
                if (rm.Winner != null) winnerTitleText.color = rm.Winner.accentColor;
            }

            if (winnerDetailsText != null)
            {
                string p1Time = (rm.player1 != null && rm.player1.HasFinished) ? FormatTime(rm.player1.FinishTime) : "--:--.--";
                string p2Time = (rm.player2 != null && rm.player2.HasFinished) ? FormatTime(rm.player2.FinishTime) : "--:--.--";
                string p1Rank = (rm.player1 == rm.Winner) ? "1ST PLACE (WINNER)" : "2ND PLACE";
                string p2Rank = (rm.player2 == rm.Winner) ? "1ST PLACE (WINNER)" : "2ND PLACE";
                winnerDetailsText.text =
                    "Track: " + rm.trackDisplayName + "\n\n" +
                    "Player 1 (Crimson): " + p1Rank + "  —  " + p1Time + "\n" +
                    "Player 2 (Cyan):    " + p2Rank + "  —  " + p2Time;
            }
        }

        private string FormatTime(float seconds)
        {
            int mins = Mathf.FloorToInt(seconds / 60f);
            int secs = Mathf.FloorToInt(seconds % 60f);
            int ms = Mathf.FloorToInt((seconds * 100f) % 100f);
            return mins.ToString("00") + ":" + secs.ToString("00") + "." + ms.ToString("00");
        }

        public void OnResumeClicked() { if (RaceManager.Instance != null) RaceManager.Instance.ResumeRace(); }
        public void OnRestartClicked() { if (RaceManager.Instance != null) RaceManager.Instance.RestartRace(); }
        public void OnNextTrackClicked() { if (RaceManager.Instance != null) RaceManager.Instance.LoadNextTrack(); }
        public void OnMainMenuClicked() { if (RaceManager.Instance != null) RaceManager.Instance.ReturnToMainMenu(); }
    }
}
