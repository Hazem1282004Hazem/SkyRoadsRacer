using UnityEngine;
using SkyRoadsRacer.Vehicle;

namespace SkyRoadsRacer.Track
{
    public enum ZoneType
    {
        Checkpoint,
        FinishLine,
        KillZone
    }

    /// <summary>
    /// مناطق المسار الأساسية في سكريبت واحد بسيط:
    /// 1) نقطة تفتيش (Checkpoint)  2) خط النهاية (FinishLine)  3) منطقة السقوط (KillZone)
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class Checkpoint : MonoBehaviour
    {
        [Header("Zone Mode")]
        public ZoneType zoneType = ZoneType.Checkpoint;

        [Header("Checkpoint Settings")]
        public int checkpointIndex = 0;
        public Transform respawnPoint;
        public Renderer[] beaconRenderers;

        private float flashTimer;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Reset()
        {
            // تفعيل Trigger فقط بدون تغيير أبعاد الـ Collider حتى لا تنكمش مناطق KillZone أو FinishLine
            BoxCollider col = GetComponent<BoxCollider>();
            if (col != null) col.isTrigger = true;
        }

        private void Update()
        {
            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0f)
                {
                    SetBeaconColor(new Color(0.1f, 0.85f, 1f) * 1.4f);
                }
            }
        }

        public Vector3 GetRespawnPosition(int playerIndex)
        {
            Transform point = respawnPoint != null ? respawnPoint : transform;
            float sideOffset = (playerIndex == 0) ? -2.2f : 2.2f;
            return point.position + point.right * sideOffset + Vector3.up * 0.85f;
        }

        public Quaternion GetRespawnRotation()
        {
            Transform point = respawnPoint != null ? respawnPoint : transform;
            return point.rotation;
        }

        private void OnTriggerEnter(Collider other)
        {
            CarController car = other.GetComponentInParent<CarController>();
            if (car == null) return;

            if (zoneType == ZoneType.Checkpoint)
            {
                if (car.OnCheckpointReached(this))
                {
                    flashTimer = 0.5f;
                    SetBeaconColor(new Color(0.3f, 1f, 0.45f) * 3.2f);
                }
            }
            else if (zoneType == ZoneType.FinishLine)
            {
                car.OnFinishLineCrossed();
            }
            else if (zoneType == ZoneType.KillZone)
            {
                car.RespawnAtLastCheckpoint("Fell off track! Respawning...");
            }
        }

        private void SetBeaconColor(Color glowColor)
        {
            if (beaconRenderers == null) return;
            for (int i = 0; i < beaconRenderers.Length; i++)
            {
                Renderer r = beaconRenderers[i];
                if (r != null && r.material != null && r.material.HasProperty(EmissionColorId))
                {
                    r.material.SetColor(EmissionColorId, glowColor);
                }
            }
        }
    }
}
