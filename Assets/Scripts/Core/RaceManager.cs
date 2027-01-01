using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using SkyRoadsRacer.Vehicle;
using SkyRoadsRacer.Track;

namespace SkyRoadsRacer.Core
{
    public enum RaceState
    {
        Countdown,
        Racing,
        Paused,
        Finished
    }

    /// <summary>
    /// مدير السباق: يتحكم في العد التنازلي، حساب المراكز، إنهاء كل لاعب بشكل مستقل، وشاشة الفوز
    /// </summary>
    public class RaceManager : MonoBehaviour
    {
        public static RaceManager Instance { get; private set; }

        [Header("Track Metadata")]
        public string trackDisplayName = "Track 1: World 1-2 — Red Heat";
        public string nextTrackSceneName = "Track2_World10_2";
        public int totalLaps = 2;

        [Header("Racers & Track References")]
        public CarController player1;
        public CarController player2;
        public List<Checkpoint> checkpoints = new List<Checkpoint>();
        public Transform finishLineTransform;

        public RaceState CurrentState { get; private set; } = RaceState.Countdown;
        public float RaceElapsedTime { get; private set; } = 0f;
        public string CountdownText { get; private set; } = "3";
        public CarController Winner { get; private set; } = null;
        public int Player1Position { get; private set; } = 1;
        public int Player2Position { get; private set; } = 2;
        public int TotalCheckpoints { get { return checkpoints != null ? checkpoints.Count : 0; } }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;
            GameSettings.ApplySavedSettings();
        }

        private void Start()
        {
            SortCheckpointsByIndex();

            if (player1 != null) player1.SetInitialRespawn(player1.transform.position, player1.transform.rotation);
            if (player2 != null) player2.SetInitialRespawn(player2.transform.position, player2.transform.rotation);

            StartCoroutine(CountdownRoutine());
        }

        private void SortCheckpointsByIndex()
        {
            if (checkpoints == null) return;
            for (int i = 0; i < checkpoints.Count - 1; i++)
            {
                for (int j = i + 1; j < checkpoints.Count; j++)
                {
                    if (checkpoints[j].checkpointIndex < checkpoints[i].checkpointIndex)
                    {
                        Checkpoint temp = checkpoints[i];
                        checkpoints[i] = checkpoints[j];
                        checkpoints[j] = temp;
                    }
                }
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (CurrentState == RaceState.Racing) PauseRace();
                else if (CurrentState == RaceState.Paused) ResumeRace();
            }

            if (CurrentState == RaceState.Racing)
            {
                RaceElapsedTime += Time.deltaTime;
                UpdatePositions();
            }
        }

        private IEnumerator CountdownRoutine()
        {
            CurrentState = RaceState.Countdown;
            SetPlayersControl(false);

            string[] steps = { "3", "2", "1" };
            for (int i = 0; i < steps.Length; i++)
            {
                CountdownText = steps[i];
                if (AudioManager.Instance != null) AudioManager.Instance.PlayCountdown();
                yield return new WaitForSeconds(0.95f);
            }

            CountdownText = "GO!";
            CurrentState = RaceState.Racing;
            SetPlayersControl(true);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayGo();

            yield return new WaitForSeconds(0.85f);
            CountdownText = "";
        }

        private void SetPlayersControl(bool enabled)
        {
            if (player1 != null && !player1.HasFinished) player1.CanControl = enabled;
            if (player2 != null && !player2.HasFinished) player2.CanControl = enabled;
        }

        private void UpdatePositions()
        {
            if (player1 == null || player2 == null) return;

            float score1 = ComputeProgressScore(player1);
            float score2 = ComputeProgressScore(player2);

            if (score1 >= score2)
            {
                Player1Position = 1;
                Player2Position = 2;
            }
            else
            {
                Player1Position = 2;
                Player2Position = 1;
            }
        }

        private float ComputeProgressScore(CarController car)
        {
            // اللاعب الذي أنهى السباق أولاً يحصل دائماً على أعلى نقاط ترتيب
            if (car.HasFinished) return 1000000f - car.FinishTime * 100f;

            float lapScore = car.CurrentLap * 100000f;
            float cpScore = (car.LastCheckpointIndex + 1) * 5000f;

            Vector3 nextTarget = finishLineTransform != null ? finishLineTransform.position : Vector3.zero;
            int nextIndex = car.LastCheckpointIndex + 1;
            if (checkpoints != null && nextIndex >= 0 && nextIndex < checkpoints.Count && checkpoints[nextIndex] != null)
            {
                nextTarget = checkpoints[nextIndex].transform.position;
            }

            float distance = Vector3.Distance(car.transform.position, nextTarget);
            return lapScore + cpScore - distance;
        }

        // تسجيل إنهاء كل لاعب بشكل مستقل؛ اللاعب الآخر يكمل سباقه حتى ينتهي كلا اللاعبين فتظهر شاشة الفوز
        public void OnPlayerFinished(CarController finishedCar)
        {
            if (finishedCar == null) return;

            // تسجيل أول لاعب يصل لخط النهاية كفائز بالسباق
            if (Winner == null)
            {
                Winner = finishedCar;
                if (AudioManager.Instance != null) AudioManager.Instance.PlayWin();
                CarController rival = GetRival(finishedCar);
                if (rival != null && !rival.HasFinished)
                {
                    finishedCar.ShowNotification("1ST PLACE! WAITING FOR RIVAL...", 6f);
                    rival.ShowNotification("FINAL SPRINT! RIVAL FINISHED!", 3f);
                }
            }

            UpdatePositions();

            bool p1Done = (player1 == null) || player1.HasFinished;
            bool p2Done = (player2 == null) || player2.HasFinished;

            if (p1Done && p2Done)
            {
                CurrentState = RaceState.Finished;
                if (player1 != null) player1.CanControl = false;
                if (player2 != null) player2.CanControl = false;
                if (AudioManager.Instance != null) AudioManager.Instance.PlayWin();
            }
        }

        public CarController GetRival(CarController car)
        {
            if (car == player1) return player2;
            if (car == player2) return player1;
            return null;
        }

        public void PauseRace()
        {
            if (CurrentState != RaceState.Racing) return;
            CurrentState = RaceState.Paused;
            Time.timeScale = 0f;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
        }

        public void ResumeRace()
        {
            if (CurrentState != RaceState.Paused) return;
            Time.timeScale = 1f;
            CurrentState = RaceState.Racing;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
        }

        public void RestartRace()
        {
            Time.timeScale = 1f;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void LoadNextTrack()
        {
            Time.timeScale = 1f;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
            if (!string.IsNullOrEmpty(nextTrackSceneName))
            {
                SceneManager.LoadScene(nextTrackSceneName);
            }
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
            SceneManager.LoadScene("MainMenu");
        }
    }
}
