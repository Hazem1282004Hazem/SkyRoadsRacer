using UnityEngine;
using SkyRoadsRacer.Core;
using SkyRoadsRacer.Vehicle;

namespace SkyRoadsRacer.Track
{
    public enum TileEffectType
    {
        SpeedBoostPad = 0,
        JumpPad = 1,
        SlowDownTrap = 2,
        SupplyRefill = 3,
        NitroPickup = 4,
        ShieldPickup = 5,
        EmpPickup = 6
    }

    /// <summary>
    /// سكريبت موحد لكل عناصر المسار التفاعلية والقدرات (Power-Ups):
    /// بلاطات السرعة والقفز والفخاخ وإعادة التزويد + الكريستالات القابلة للجمع (Nitro / Shield / EMP)
    /// </summary>
    public class InteractiveTile : MonoBehaviour
    {
        [Header("Effect Type")]
        public TileEffectType tileType = TileEffectType.SpeedBoostPad;

        [Header("Track Tile Values")]
        public float boostSpeedBonus = 20f;
        public float boostDuration = 1.6f;
        public float jumpUpwardVelocity = 15.2f;
        public float jumpForwardBoost = 11.5f;
        public float slowDuration = 2.2f;
        public float slowFactor = 0.52f;
        public float retriggerCooldown = 0.45f;

        [Header("Collectible Pickup Settings (Nitro / Shield / EMP)")]
        public float respawnTime = 8f;
        public float rotateSpeed = 95f;
        public float bobAmplitude = 0.28f;
        public float bobFrequency = 2.4f;
        public GameObject visualRoot;
        public ParticleSystem ambientParticles;
        public ParticleSystem pickupBurstParticles;

        private float[] lastTriggerTime = { -10f, -10f };
        private Vector3 baseVisualPos;
        private Collider triggerCollider;
        private float respawnTimer;
        private bool isAvailable = true;

        private bool IsPickupType()
        {
            return tileType == TileEffectType.NitroPickup
                || tileType == TileEffectType.ShieldPickup
                || tileType == TileEffectType.EmpPickup;
        }

        private void Awake()
        {
            triggerCollider = GetComponent<Collider>();
            if (triggerCollider != null) triggerCollider.isTrigger = true;
            if (visualRoot != null) baseVisualPos = visualRoot.transform.localPosition;
            // تعطيل Update للبلاطات الثابتة فقط لتحسين الأداء (تبقى أحداث OnTriggerEnter/Stay تعمل بشكل طبيعي تماماً)
            if (!IsPickupType()) enabled = false;
        }

        private void Update()
        {
            // حركة الدوران والطفو للكريستالات وإعادة إظهارها بعد انتهاء وقت الانتظار
            if (!IsPickupType()) return;

            if (isAvailable && visualRoot != null)
            {
                visualRoot.transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.Self);
                float yOffset = Mathf.Sin(Time.time * bobFrequency + transform.position.z * 0.2f) * bobAmplitude;
                visualRoot.transform.localPosition = baseVisualPos + Vector3.up * yOffset;
            }
            else if (!isAvailable)
            {
                respawnTimer -= Time.deltaTime;
                if (respawnTimer <= 0f)
                {
                    SetPickupVisible(true);
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            ApplyEffect(other);
        }

        private void OnTriggerStay(Collider other)
        {
            if (tileType == TileEffectType.SlowDownTrap)
            {
                ApplyEffect(other);
            }
        }

        private void ApplyEffect(Collider other)
        {
            CarController car = other.GetComponentInParent<CarController>();
            if (car == null) return;

            // التعامل مع الكريستالات القابلة للجمع (Pickups)
            if (IsPickupType())
            {
                if (!isAvailable) return;

                if (tileType == TileEffectType.NitroPickup) car.CollectNitroPowerUp();
                else if (tileType == TileEffectType.ShieldPickup) car.CollectShieldPowerUp();
                else if (tileType == TileEffectType.EmpPickup) car.CollectEmpPowerUp();

                if (AudioManager.Instance != null) AudioManager.Instance.PlayPowerUp();
                if (pickupBurstParticles != null) pickupBurstParticles.Play();

                SetPickupVisible(false);
                respawnTimer = respawnTime;
                return;
            }

            // منع تفعيل نفس البلاطة أكثر من مرة في لحظة واحدة لنفس اللاعب
            int idx = Mathf.Clamp(car.playerIndex, 0, 1);
            if (Time.time - lastTriggerTime[idx] < retriggerCooldown) return;
            lastTriggerTime[idx] = Time.time;

            if (tileType == TileEffectType.SpeedBoostPad)
                car.ApplySpeedPadBoost(boostSpeedBonus, boostDuration);
            else if (tileType == TileEffectType.JumpPad)
                car.ApplyJumpPadLaunch(jumpUpwardVelocity, jumpForwardBoost);
            else if (tileType == TileEffectType.SlowDownTrap)
                car.ApplySlowDown(slowFactor, slowDuration, "HAZARD TILE!");
            else if (tileType == TileEffectType.SupplyRefill)
                car.RefillNitroFull();
        }

        private void SetPickupVisible(bool visible)
        {
            isAvailable = visible;
            if (visualRoot != null) visualRoot.SetActive(visible);
            if (triggerCollider != null) triggerCollider.enabled = visible;
            if (ambientParticles != null)
            {
                if (visible) ambientParticles.Play();
                else ambientParticles.Stop();
            }
        }
    }
}
