using UnityEngine;
using SkyRoadsRacer.Core;
using SkyRoadsRacer.Track;

namespace SkyRoadsRacer.Vehicle
{
    /// <summary>
    /// سكريبت قيادة السيارة لكل لاعب:
    /// حركة سلسة ومستقرة، توجيه تدريجي متناسب مع السرعة، قفز وهبوط متوازن،
    /// انجراف (Drift)، قدرات، مؤثرات بصرية وصوتية، نظام لفات دقيق، وإعادة ظهور آمنة.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CarController : MonoBehaviour
    {
        [Header("Player Identity")]
        public int playerIndex = 0; // 0 = Player 1 (WASD), 1 = Player 2 (Arrows)
        public string playerName = "Player 1";
        public Color accentColor = new Color(1f, 0.25f, 0.25f);

        [Header("Driving Physics")]
        public float maxSpeed = 36f;
        public float nitroMaxSpeed = 54f;
        public float reverseSpeed = 14f;
        public float acceleration = 30f;
        public float brakeDeceleration = 54f;
        public float coastDeceleration = 9f;
        public float turnSpeed = 74f;
        public float highSpeedTurnSpeed = 48f;
        public float steerSmoothRate = 7.5f;
        public float steerReturnRate = 11f;
        public float driftTurnMultiplier = 1.25f;
        public float lateralGrip = 7.5f;
        public float driftLateralGrip = 3.2f;
        public float downforce = 14f;

        [Header("SkyRoads Jump & Grounding")]
        public float jumpVelocity = 12.2f;
        public float gravityMultiplier = 2.0f;
        public float groundRayLength = 0.78f;
        public float coyoteDuration = 0.20f;
        public float fallRespawnY = -14f;
        public LayerMask groundMask = ~0;

        [Header("Nitro & Power-Ups")]
        public float maxNitro = 100f;
        public float nitroDrainPerSec = 30f;
        public float nitroPassiveRegen = 5f;
        public float shieldDuration = 6f;
        public float empSlowDuration = 3.2f;
        public float empSlowFactor = 0.55f;

        [Header("Visuals & Wheel Animation")]
        public Transform visualBody;
        public Transform[] wheelMeshes;
        public GameObject shieldDomeVisual;

        [Header("VFX (Unity Particle Systems)")]
        public ParticleSystem nitroFlameLeft;
        public ParticleSystem nitroFlameRight;
        public ParticleSystem driftSmokeLeft;
        public ParticleSystem driftSmokeRight;
        public ParticleSystem powerUpAuraVfx;
        public ParticleSystem collisionSparksVfx;
        public TrailRenderer skidTrailLeft;
        public TrailRenderer skidTrailRight;

        [Header("Engine Audio")]
        public AudioSource engineAudioSource;
        public float minEnginePitch = 0.72f;
        public float maxEnginePitch = 2.15f;
        public float engineBaseVolume = 0.28f;

        // متغيرات الحالة التي تقرأها واجهة HUD ومدير السباق
        public Rigidbody Rb { get; private set; }
        public bool CanControl { get; set; } = false;
        public bool HasFinished { get; private set; } = false;
        public float FinishTime { get; private set; } = 0f;
        public int CurrentLap { get; private set; } = 1;
        public int LastCheckpointIndex { get; private set; } = -1;
        public int CheckpointsClearedThisLap { get; private set; } = 0;
        public float CurrentNitro { get; private set; } = 65f;
        public bool IsNitroActive { get; private set; } = false;
        public bool IsShieldActive { get { return shieldTimer > 0f; } }
        public bool IsSlowed { get { return slowTimer > 0f; } }
        public bool IsDrifting { get; private set; } = false;
        public bool IsGrounded { get; private set; } = true;
        public bool HasEmpPowerUp { get; private set; } = false;
        public float ShieldTimeRemaining { get { return Mathf.Max(0f, shieldTimer); } }
        public float SlowTimeRemaining { get { return Mathf.Max(0f, slowTimer); } }
        public float SpeedKmh { get { return Rb != null ? new Vector3(Rb.linearVelocity.x, 0f, Rb.linearVelocity.z).magnitude * 3.6f : 0f; } }
        public string StatusNotification { get; private set; } = "";
        public float StatusNotificationTimer { get; private set; } = 0f;

        // متغيرات داخلية لحسابات الفيزياء والتنعيم
        private Vector3 respawnPosition;
        private Quaternion respawnRotation;
        private float coyoteTimer, speedPadTimer, speedPadBonus, shieldTimer, slowTimer;
        private float activeSlowFactor = 1f;
        private float collisionSfxCooldown, respawnCooldown, currentSteerTilt;
        private float smoothedSteer;
        private bool nitroSoundPlayed;
        private bool wasGroundedLastFrame = true;
        private Vector3 activeWallNormal;
        private bool touchingWall;
        private BoxCollider carCollider;
        private readonly RaycastHit[] groundHits = new RaycastHit[8];
        private readonly RaycastHit[] forwardWallHits = new RaycastHit[8];
        private readonly ContactPoint[] contactBuffer = new ContactPoint[8];

        private float inputThrottle, rawSteerInput;
        private bool inputJumpPressed, inputBoostHeld, inputBoostPressed, inputDriftHeld, inputRespawnPressed;

        private void Awake()
        {
            Rb = GetComponent<Rigidbody>();
            carCollider = GetComponent<BoxCollider>();
            Rb.mass = 1200f;
            Rb.linearDamping = 0.05f;
            Rb.angularDamping = 6f;
            Rb.centerOfMass = new Vector3(0f, -0.35f, 0f); // خفض مركز الثقل لثبات أفضل على المنعطفات
            Rb.interpolation = RigidbodyInterpolation.Interpolate;
            Rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            respawnPosition = transform.position;
            respawnRotation = transform.rotation;
            CurrentNitro = maxNitro * 0.65f;
            if (shieldDomeVisual != null) shieldDomeVisual.SetActive(false);
        }

        private void Start()
        {
            if (engineAudioSource != null)
            {
                engineAudioSource.loop = true;
                engineAudioSource.spatialBlend = 0.35f;
                engineAudioSource.volume = engineBaseVolume * GameSettings.SfxVolume;
                if (!engineAudioSource.isPlaying && engineAudioSource.clip != null) engineAudioSource.Play();
            }
        }

        private void Update()
        {
            ReadInputs();
            UpdateTimersAndNitro();
            UpdateVisualsAndVfx();
            UpdateEngineAudio();

            // إعادة ظهور يدوية بالزر أو تلقائية عند السقوط أسفل المسار
            if (inputRespawnPressed && CanControl && !HasFinished && respawnCooldown <= 0f)
                RespawnAtLastCheckpoint("Respawned at Checkpoint");

            if (transform.position.y < fallRespawnY && !HasFinished && respawnCooldown <= 0f)
                RespawnAtLastCheckpoint("Fell off track! Respawning...");
        }

        private void FixedUpdate()
        {
            CheckGrounded();
            ApplyExtraGravity();

            if (!CanControl || HasFinished)
            {
                // إبطاء السيارة بهدوء وتثبيت دورانها قبل البداية أو بعد إنهاء السباق
                Vector3 v = Rb.linearVelocity;
                Vector3 flat = Vector3.MoveTowards(new Vector3(v.x, 0f, v.z), Vector3.zero, 30f * Time.fixedDeltaTime);
                Rb.linearVelocity = new Vector3(flat.x, v.y, flat.z);
                Rb.angularVelocity = Vector3.zero;
                return;
            }

            HandleDriving();
            HandleJump();
            touchingWall = false;
            activeWallNormal = Vector3.zero;
        }

        // قراءة أزرار اللاعب الأول (WASD) واللاعب الثاني (الأسهم) بشكل مستقل تماماً
        private void ReadInputs()
        {
            inputBoostPressed = false;
            inputRespawnPressed = false;

            if (!CanControl || HasFinished || Time.timeScale == 0f)
            {
                inputThrottle = 0f;
                rawSteerInput = 0f;
                smoothedSteer = Mathf.MoveTowards(smoothedSteer, 0f, steerReturnRate * Time.deltaTime);
                inputJumpPressed = false;
                inputBoostHeld = false;
                inputDriftHeld = false;
                return;
            }

            if (playerIndex == 0)
            {
                inputThrottle = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
                rawSteerInput = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
                if (Input.GetKeyDown(KeyCode.Space)) inputJumpPressed = true;
                inputBoostHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.E);
                inputBoostPressed = Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.E);
                inputDriftHeld = Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftControl);
                inputRespawnPressed = Input.GetKeyDown(KeyCode.R);
            }
            else
            {
                inputThrottle = (Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                rawSteerInput = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                if (Input.GetKeyDown(KeyCode.RightControl) || Input.GetKeyDown(KeyCode.Slash) || Input.GetKeyDown(KeyCode.Keypad0))
                    inputJumpPressed = true;
                inputBoostHeld = Input.GetKey(KeyCode.RightShift) || Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter);
                inputBoostPressed = Input.GetKeyDown(KeyCode.RightShift) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
                inputDriftHeld = Input.GetKey(KeyCode.Period) || Input.GetKey(KeyCode.M);
                inputRespawnPressed = Input.GetKeyDown(KeyCode.Backspace);
            }

            // تنعيم إدخال التوجيه حتى لا تنحرف السيارة بعنف عند النقرات السريعة على لوحة المفاتيح
            float rate = Mathf.Abs(rawSteerInput) > 0.01f ? steerSmoothRate : steerReturnRate;
            smoothedSteer = Mathf.MoveTowards(smoothedSteer, rawSteerInput, rate * Time.deltaTime);

            if (inputBoostPressed && HasEmpPowerUp) UseEmpPowerUp();
        }

        private void UpdateTimersAndNitro()
        {
            float dt = Time.deltaTime;
            if (speedPadTimer > 0f) speedPadTimer -= dt;
            if (shieldTimer > 0f) shieldTimer -= dt;
            if (slowTimer > 0f) slowTimer -= dt;
            if (collisionSfxCooldown > 0f) collisionSfxCooldown -= dt;
            if (respawnCooldown > 0f) respawnCooldown -= dt;
            if (StatusNotificationTimer > 0f) StatusNotificationTimer -= dt;

            if (shieldDomeVisual != null) shieldDomeVisual.SetActive(IsShieldActive);

            bool wantsNitro = inputBoostHeld && CurrentNitro > 1.5f && CanControl && !HasFinished && inputThrottle >= 0f;
            if (wantsNitro)
            {
                IsNitroActive = true;
                CurrentNitro = Mathf.Max(0f, CurrentNitro - nitroDrainPerSec * dt);
                if (!nitroSoundPlayed)
                {
                    nitroSoundPlayed = true;
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayNitro();
                }
            }
            else
            {
                IsNitroActive = false;
                nitroSoundPlayed = false;
                if (CanControl && !HasFinished)
                {
                    float regenRate = IsDrifting ? nitroPassiveRegen * 2.8f : nitroPassiveRegen;
                    CurrentNitro = Mathf.Min(maxNitro, CurrentNitro + regenRate * dt);
                }
            }
        }

        // فحص ملامسة الأرض بـ 5 نقاط (المركز + الزوايا الأربع) لضمان الثبات على المنحدرات والقفزات
        private void CheckGrounded()
        {
            Vector3 center = transform.position + Vector3.up * 0.5f;
            Vector3 right = transform.right * 0.7f;
            Vector3 fwd = transform.forward * 1.4f;

            IsGrounded = RaycastGround(center)
                      || RaycastGround(center - right + fwd)
                      || RaycastGround(center + right + fwd)
                      || RaycastGround(center - right - fwd)
                      || RaycastGround(center + right - fwd);

            // امتصاص أي ارتداد رأسي بسيط لحظة الهبوط على الطريق
            if (IsGrounded && !wasGroundedLastFrame && Rb.linearVelocity.y < -2f)
            {
                Rb.linearVelocity = new Vector3(Rb.linearVelocity.x, 0f, Rb.linearVelocity.z);
            }
            wasGroundedLastFrame = IsGrounded;

            if (IsGrounded) coyoteTimer = coyoteDuration;
            else coyoteTimer -= Time.fixedDeltaTime;
        }

        private bool RaycastGround(Vector3 origin)
        {
            // استخدام RaycastNonAlloc بدون أي حجز ذاكرة (0 Bytes GC) في كل FixedUpdate
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, groundHits, groundRayLength, groundMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!groundHits[i].collider.transform.IsChildOf(transform)) return true;
            }
            return false;
        }

        private void ApplyExtraGravity()
        {
            if (!IsGrounded) Rb.AddForce(Vector3.down * (9.81f * (gravityMultiplier - 1f)), ForceMode.Acceleration);
            else Rb.AddForce(Vector3.down * downforce, ForceMode.Acceleration);
        }

        // حسابات القيادة السلسة: تسارع متدرج، فرملة قوية، وتوجيه حساس للسرعة بدون انزلاق عشوائي
        private void HandleDriving()
        {
            float dt = Time.fixedDeltaTime;
            Vector3 vel = Rb.linearVelocity;
            Vector3 flatVel = new Vector3(vel.x, 0f, vel.z);
            float forwardSpeed = Vector3.Dot(flatVel, transform.forward);
            float sideSpeed = Vector3.Dot(flatVel, transform.right);

            float targetMax = IsNitroActive ? nitroMaxSpeed : maxSpeed;
            if (speedPadTimer > 0f) targetMax += speedPadBonus;
            if (IsSlowed && !IsShieldActive) targetMax *= activeSlowFactor;

            IsDrifting = IsGrounded && inputDriftHeld && Mathf.Abs(smoothedSteer) > 0.25f && forwardSpeed > 12f;

            // تصفير أي دوران غير مرغوب ناتج عن الاحتكاك بالحواجز
            Rb.angularVelocity = Vector3.zero;

            // تقليل حدة التوجيه تدريجياً عند السرعات العالية لسهولة التحكم على الطرق الضيقة
            if (Mathf.Abs(smoothedSteer) > 0.01f)
            {
                float speedPercent = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / maxSpeed);
                float currentTurnRate = Mathf.Lerp(turnSpeed, highSpeedTurnSpeed, speedPercent);
                float minTurnAuthority = Mathf.Clamp(Mathf.Abs(forwardSpeed) / 4f, 0.25f, 1f);
                float airFactor = IsGrounded ? 1f : 0.45f;
                float driftBoost = IsDrifting ? driftTurnMultiplier : 1f;
                float dir = forwardSpeed < -0.5f ? -1f : 1f;

                float yaw = smoothedSteer * currentTurnRate * driftBoost * airFactor * minTurnAuthority * dir * dt;
                Rb.MoveRotation(Rb.rotation * Quaternion.Euler(0f, yaw, 0f));
            }

            // تسارع سلس وسريع الاستجابة من الثبات + فرملة قوية
            float effAccel = IsNitroActive ? acceleration * 1.75f : (speedPadTimer > 0f ? acceleration * 1.5f : acceleration);
            if (inputThrottle > 0.05f || IsNitroActive || speedPadTimer > 0f)
            {
                float throttle = (IsNitroActive || speedPadTimer > 0f) ? 1f : inputThrottle;
                // دفعة انطلاق لطيفة عند السرعات المنخفضة لتفادي الإحساس بالثقل
                float launchBonus = (forwardSpeed < 10f) ? 1.25f : 1f;
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, targetMax * throttle, effAccel * launchBonus * dt);
            }
            else if (inputThrottle < -0.05f)
            {
                if (forwardSpeed > 0.5f)
                    forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, brakeDeceleration * dt);
                else
                    forwardSpeed = Mathf.MoveTowards(forwardSpeed, -reverseSpeed, acceleration * 0.75f * dt);
            }
            else
            {
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, coastDeceleration * dt);
            }

            if (forwardSpeed > targetMax) forwardSpeed = Mathf.MoveTowards(forwardSpeed, targetMax, 16f * dt);

            // ثبات جانبي متوازن يمنع الانزلاق الزائد مع الحفاظ على متعة الـ Drift
            float grip = IsGrounded ? (IsDrifting ? driftLateralGrip : lateralGrip) : 1.8f;
            sideSpeed = Mathf.MoveTowards(sideSpeed, 0f, grip * 9f * dt);

            Vector3 newFlat = transform.forward * forwardSpeed + transform.right * sideSpeed;

            // منع اندفاع السيارة داخل الجدران أو اختراقها عند الاصطدام المباشر أو بالسرعات العالية
            if (touchingWall && activeWallNormal.sqrMagnitude > 0.01f)
            {
                Vector3 wallDir = new Vector3(activeWallNormal.x, 0f, activeWallNormal.z).normalized;
                float intoWall = Vector3.Dot(newFlat, wallDir);
                if (intoWall < 0f)
                {
                    newFlat -= wallDir * intoWall;
                    newFlat += wallDir * 1.2f; // ارتداد خفيف يمنع التصاق السيارة بالجدار
                }
            }

            // فحص مسبق بـ BoxCast مرفوع عن سطح الطريق عند السرعات العالية لمنع اختراق الحواجز بدون التقاط فواصل البلاطات
            float flatMag = newFlat.magnitude;
            if (flatMag > 16f)
            {
                float castDist = flatMag * dt + 0.25f;
                Vector3 castCenter = transform.position + Vector3.up * 0.88f;
                Vector3 halfExtents = new Vector3(0.84f, 0.34f, 1.80f);
                Vector3 moveDir = newFlat / flatMag;
                int hitCount = Physics.BoxCastNonAlloc(castCenter, halfExtents, moveDir, forwardWallHits, transform.rotation, castDist, groundMask, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < hitCount; i++)
                {
                    Collider col = forwardWallHits[i].collider;
                    if (col == null || col.transform.IsChildOf(transform)) continue;
                    if (Mathf.Abs(forwardWallHits[i].normal.y) < 0.55f)
                    {
                        Vector3 hitNormal = new Vector3(forwardWallHits[i].normal.x, 0f, forwardWallHits[i].normal.z).normalized;
                        float intoHit = Vector3.Dot(newFlat, hitNormal);
                        if (intoHit < 0f)
                        {
                            newFlat -= hitNormal * intoHit;
                        }
                        break;
                    }
                }
            }

            Rb.linearVelocity = new Vector3(newFlat.x, vel.y, newFlat.z);
        }

        private void HandleJump()
        {
            if (!inputJumpPressed) return;
            inputJumpPressed = false;
            if (coyoteTimer <= 0f) return;

            coyoteTimer = 0f;
            IsGrounded = false;
            Rb.linearVelocity = new Vector3(Rb.linearVelocity.x, jumpVelocity, Rb.linearVelocity.z);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayJump();
        }

        private void UpdateVisualsAndVfx()
        {
            float dt = Time.deltaTime;
            float kmh = SpeedKmh;

            if (visualBody != null)
            {
                currentSteerTilt = Mathf.Lerp(currentSteerTilt, smoothedSteer, dt * 8f);
                float roll = -currentSteerTilt * (IsDrifting ? 9.5f : 4.5f) * Mathf.Clamp01(kmh / 60f);
                float pitch = (IsNitroActive || speedPadTimer > 0f) ? -3f : (inputThrottle < -0.1f ? 2.5f : 0f);
                visualBody.localRotation = Quaternion.Lerp(visualBody.localRotation, Quaternion.Euler(pitch, 0f, roll), dt * 10f);
            }

            if (wheelMeshes != null)
            {
                float spinAngle = (kmh / 3.6f) * 140f * dt;
                for (int i = 0; i < wheelMeshes.Length; i++)
                    if (wheelMeshes[i] != null) wheelMeshes[i].Rotate(Vector3.right, spinAngle, Space.Self);
            }

            bool showFlames = IsNitroActive || speedPadTimer > 0f;
            ToggleVfx(nitroFlameLeft, showFlames);
            ToggleVfx(nitroFlameRight, showFlames);

            bool showDrift = IsDrifting || (IsGrounded && Mathf.Abs(smoothedSteer) > 0.7f && kmh > 75f);
            ToggleVfx(driftSmokeLeft, showDrift);
            ToggleVfx(driftSmokeRight, showDrift);
            if (skidTrailLeft != null) skidTrailLeft.emitting = showDrift;
            if (skidTrailRight != null) skidTrailRight.emitting = showDrift;

            ToggleVfx(powerUpAuraVfx, IsShieldActive || HasEmpPowerUp || speedPadTimer > 0f);
        }

        private void ToggleVfx(ParticleSystem ps, bool active)
        {
            if (ps == null) return;
            ParticleSystem.EmissionModule em = ps.emission;
            em.enabled = active;
            if (active && !ps.isPlaying) ps.Play();
        }

        private void UpdateEngineAudio()
        {
            if (engineAudioSource == null) return;
            if (Time.timeScale == 0f) { engineAudioSource.volume = 0f; return; }

            float speedRatio = Mathf.Clamp01(SpeedKmh / (nitroMaxSpeed * 3.6f));
            float targetPitch = Mathf.Lerp(minEnginePitch, maxEnginePitch, speedRatio) + (IsNitroActive ? 0.25f : 0f);
            engineAudioSource.pitch = Mathf.Lerp(engineAudioSource.pitch, targetPitch, Time.deltaTime * 7f);
            engineAudioSource.volume = Mathf.Lerp(engineBaseVolume * 0.55f, engineBaseVolume * 1.15f, speedRatio) * GameSettings.SfxVolume;
        }

        // ==================== القدرات والبلاطات التفاعلية ====================

        public void CollectNitroPowerUp()
        {
            CurrentNitro = maxNitro;
            ApplySpeedPadBoost(14f, 1.8f);
            ShowNotification("NITRO FULL + BOOST!");
        }

        public void CollectShieldPowerUp()
        {
            shieldTimer = shieldDuration;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayShield();
            ShowNotification("ENERGY SHIELD ACTIVE!");
        }

        public void CollectEmpPowerUp()
        {
            HasEmpPowerUp = true;
            ShowNotification("EMP TRAP READY! [BOOST]");
        }

        public void UseEmpPowerUp()
        {
            if (!HasEmpPowerUp) return;
            HasEmpPowerUp = false;
            if (RaceManager.Instance == null) return;

            CarController rival = RaceManager.Instance.GetRival(this);
            if (rival != null && !rival.HasFinished)
            {
                rival.ApplySlowDown(empSlowFactor, empSlowDuration, "HIT BY RIVAL EMP!");
                ShowNotification("RIVAL EMP FIRED!");
                if (AudioManager.Instance != null) AudioManager.Instance.PlayTrap();
            }
        }

        public void ApplySpeedPadBoost(float bonusSpeed, float duration)
        {
            speedPadBonus = Mathf.Max(speedPadBonus, bonusSpeed);
            speedPadTimer = Mathf.Max(speedPadTimer, duration);
            Vector3 push = transform.forward * Mathf.Max(bonusSpeed * 0.6f, 9f);
            Rb.linearVelocity = new Vector3(Rb.linearVelocity.x + push.x, Rb.linearVelocity.y, Rb.linearVelocity.z + push.z);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayNitro();
            ShowNotification("SPEED BOOST!");
        }

        public void ApplyJumpPadLaunch(float upVel, float forwardBoost)
        {
            IsGrounded = false;
            coyoteTimer = 0f;
            Vector3 fwd = transform.forward * forwardBoost;
            Rb.linearVelocity = new Vector3(Rb.linearVelocity.x + fwd.x, Mathf.Max(Rb.linearVelocity.y, upVel), Rb.linearVelocity.z + fwd.z);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayJump();
            ShowNotification("JUMP PAD LAUNCH!");
        }

        public void ApplySlowDown(float factor, float duration, string msg)
        {
            if (IsShieldActive)
            {
                ShowNotification("SHIELD BLOCKED HAZARD!");
                if (AudioManager.Instance != null) AudioManager.Instance.PlayShield();
                return;
            }
            activeSlowFactor = Mathf.Clamp(factor, 0.35f, 0.85f);
            slowTimer = Mathf.Max(slowTimer, duration);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayTrap();
            ShowNotification(msg);
        }

        public void RefillNitroFull()
        {
            CurrentNitro = maxNitro;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayPowerUp();
            ShowNotification("SUPPLY PAD: NITRO 100%");
        }

        // ==================== نظام نقاط التفتيش المتسلسلة واللفات وإنهاء السباق ====================

        // التحقق الصارم من مرور اللاعب بنقاط التفتيش بالترتيب الصحيح (0 ثم 1 ثم 2 ... حتى آخر نقطة)
        public bool OnCheckpointReached(Checkpoint cp)
        {
            if (HasFinished || cp == null) return false;

            int expectedIndex = LastCheckpointIndex + 1;
            if (cp.checkpointIndex == expectedIndex)
            {
                LastCheckpointIndex = cp.checkpointIndex;
                CheckpointsClearedThisLap = LastCheckpointIndex + 1;
                respawnPosition = cp.GetRespawnPosition(playerIndex);
                respawnRotation = cp.GetRespawnRotation();
                if (AudioManager.Instance != null) AudioManager.Instance.PlayCheckpoint();
                ShowNotification("CHECKPOINT " + CheckpointsClearedThisLap + " / " + (RaceManager.Instance != null ? RaceManager.Instance.TotalCheckpoints : 8));
                return true;
            }
            return false;
        }

        // التحقق من إكمال جميع نقاط التفتيش قبل احتساب اللفة أو إعلان إنهاء اللاعب للسباق
        public void OnFinishLineCrossed()
        {
            if (HasFinished || RaceManager.Instance == null) return;

            int requiredCheckpoints = RaceManager.Instance.TotalCheckpoints;
            if (requiredCheckpoints <= 0 || CheckpointsClearedThisLap < requiredCheckpoints)
            {
                return; // رفض احتساب اللفة إذا لم يمر اللاعب بجميع نقاط التفتيش بالترتيب
            }

            if (CurrentLap < RaceManager.Instance.totalLaps)
            {
                // إكمال اللفة الأولى والانتقال للفة التالية
                CurrentLap++;
                LastCheckpointIndex = -1;
                CheckpointsClearedThisLap = 0;
                if (AudioManager.Instance != null) AudioManager.Instance.PlayCheckpoint();
                ShowNotification("LAP " + CurrentLap + " / " + RaceManager.Instance.totalLaps, 2.2f);
            }
            else
            {
                // إكمال اللفة الأخيرة: تسجيل اللاعب كـ FINISHED فوراً ومنعه من زيادة اللفات
                HasFinished = true;
                CanControl = false;
                FinishTime = RaceManager.Instance.RaceElapsedTime;
                ShowNotification("FINISHED!", 4f);
                RaceManager.Instance.OnPlayerFinished(this);
            }
        }

        public void SetInitialRespawn(Vector3 pos, Quaternion rot)
        {
            respawnPosition = pos;
            respawnRotation = rot;
        }

        // إعادة السيارة بأمان لآخر نقطة تفتيش مع الحفاظ على رقم اللفة وتقدم اللاعب
        public void RespawnAtLastCheckpoint(string message = "Respawning...")
        {
            if (HasFinished) return;
            respawnCooldown = 0.75f;
            Rb.linearVelocity = Vector3.zero;
            Rb.angularVelocity = Vector3.zero;
            Rb.position = respawnPosition;
            Rb.rotation = respawnRotation;
            transform.SetPositionAndRotation(respawnPosition, respawnRotation);
            Physics.SyncTransforms();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayRespawn();
            ShowNotification(message);
        }

        public void ShowNotification(string msg, float duration = 1.6f)
        {
            StatusNotification = msg;
            StatusNotificationTimer = duration;
        }

        private void OnCollisionEnter(Collision collision)
        {
            RecordWallContact(collision);

            float impact = collision.relativeVelocity.magnitude;
            if (impact <= 4.5f) return;

            int count = collision.GetContacts(contactBuffer);
            for (int i = 0; i < count; i++)
            {
                if (Mathf.Abs(contactBuffer[i].normal.y) < 0.65f)
                {
                    if (collisionSparksVfx != null)
                    {
                        collisionSparksVfx.transform.position = contactBuffer[i].point;
                        collisionSparksVfx.Play();
                    }
                    if (collisionSfxCooldown <= 0f)
                    {
                        collisionSfxCooldown = 0.25f;
                        if (AudioManager.Instance != null)
                            AudioManager.Instance.PlayCollision(Mathf.InverseLerp(4f, 32f, impact));
                    }
                    break;
                }
            }
        }

        private void OnCollisionStay(Collision collision)
        {
            RecordWallContact(collision);
        }

        // تسجيل اتجاه الجدار الصلب بدون حجز ذاكرة (GetContacts) مع استبعاد حواف فواصل الطريق المنخفضة
        private void RecordWallContact(Collision collision)
        {
            float minWallY = (carCollider != null ? carCollider.bounds.min.y : transform.position.y) + 0.22f;
            int count = collision.GetContacts(contactBuffer);
            for (int i = 0; i < count; i++)
            {
                Vector3 n = contactBuffer[i].normal;
                if (Mathf.Abs(n.y) < 0.55f && contactBuffer[i].point.y > minWallY)
                {
                    activeWallNormal += new Vector3(n.x, 0f, n.z);
                    touchingWall = true;
                }
            }
        }
    }
}
