using UnityEngine;
using SkyRoadsRacer.Core;

namespace SkyRoadsRacer.Vehicle
{
    /// <summary>
    /// كاميرا المتابعة لكل لاعب مع حماية من اختراق الجدران والأنفاق (SphereCast) وثبات أفقي أثناء القفز
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CarCameraFollow : MonoBehaviour
    {
        public CarController targetCar;

        [Header("Follow Offsets")]
        public Vector3 localOffset = new Vector3(0f, 3.45f, -7.6f);
        public Vector3 lookAheadOffset = new Vector3(0f, 1.15f, 7.0f);
        public float positionSmooth = 10f;
        public float rotationSmooth = 10f;

        [Header("Camera Collision Avoidance")]
        public float collisionRadius = 0.35f;
        public float collisionBuffer = 0.35f;
        public float minFollowDistance = 1.5f;
        public float pullInSpeed = 24f;
        public float pullBackSpeed = 6f;
        public LayerMask collisionMask = ~0;

        [Header("Dynamic Speed FOV")]
        public float baseFov = 62f;
        public float boostFov = 74f;
        public float fovSmooth = 6f;

        private Camera cam;
        private float currentDistance;
        private Vector3 smoothedForward = Vector3.forward;
        private Transform rivalCarTransform;
        private readonly RaycastHit[] sphereHits = new RaycastHit[12];

        private void Awake()
        {
            cam = GetComponent<Camera>();
            if (cam != null) cam.nearClipPlane = 0.15f;
            currentDistance = localOffset.magnitude;
        }

        private void Start()
        {
            if (targetCar != null)
            {
                if (RaceManager.Instance != null)
                {
                    CarController rival = RaceManager.Instance.GetRival(targetCar);
                    if (rival != null) rivalCarTransform = rival.transform;
                }
                Vector3 flatFwd = Vector3.ProjectOnPlane(targetCar.transform.forward, Vector3.up);
                if (flatFwd.sqrMagnitude > 0.01f) smoothedForward = flatFwd.normalized;
                // وضع الكاميرا في مكانها الصحيح فوراً عند بداية المشهد بدون قفزة مفاجئة
                Quaternion initRot = Quaternion.LookRotation(smoothedForward, Vector3.up);
                transform.position = targetCar.transform.position + initRot * localOffset;
                Vector3 initLook = targetCar.transform.position + initRot * lookAheadOffset;
                transform.rotation = Quaternion.LookRotation(initLook - transform.position, Vector3.up);
            }
        }

        private void LateUpdate()
        {
            if (targetCar == null) return;

            float dt = Time.deltaTime;
            Transform carTransform = targetCar.transform;

            // استخدام الاتجاه الأفقي فقط (Yaw) حتى لا تهتز الكاميرا بعنف عند القفز أو صعود المنحدرات
            Vector3 flatForward = Vector3.ProjectOnPlane(carTransform.forward, Vector3.up);
            if (flatForward.sqrMagnitude > 0.01f)
            {
                smoothedForward = Vector3.Slerp(smoothedForward, flatForward.normalized, dt * rotationSmooth);
            }
            Quaternion yawRot = Quaternion.LookRotation(smoothedForward, Vector3.up);

            // نقطة ارتكاز الكاميرا فوق منتصف السيارة والموقع المثالي خلفها
            Vector3 pivotPos = carTransform.position + Vector3.up * 1.45f;
            Vector3 idealCamPos = carTransform.position + yawRot * localOffset;
            Vector3 toCamera = idealCamPos - pivotPos;
            float idealDistance = toCamera.magnitude;
            Vector3 castDir = idealDistance > 0.01f ? (toCamera / idealDistance) : -smoothedForward;

            // فحص وجود أي عائق أو جدار أو سقف نفق بدون حجز ذاكرة (SphereCastNonAlloc) مع تجاهل السيارتين
            float targetDistance = idealDistance;
            bool obstructed = false;
            int hitCount = Physics.SphereCastNonAlloc(pivotPos, collisionRadius, castDir, sphereHits, idealDistance, collisionMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hitCount; i++)
            {
                Collider col = sphereHits[i].collider;
                if (col == null || col.transform.IsChildOf(carTransform)) continue;
                if (rivalCarTransform != null && col.transform.IsChildOf(rivalCarTransform)) continue;
                if (sphereHits[i].distance <= 0.05f) continue; // تجاهل التداخل الصفري مع نقطة البداية
                float safeDist = Mathf.Max(minFollowDistance, sphereHits[i].distance - collisionBuffer);
                if (safeDist < targetDistance)
                {
                    targetDistance = safeDist;
                    obstructed = true;
                }
            }

            // سحب فوري للكاميرا أمام الجدار عند وجود عائق، وعودة ناعمة عند خلو الطريق
            if (obstructed && targetDistance < currentDistance)
            {
                currentDistance = Mathf.Lerp(currentDistance, targetDistance, dt * pullInSpeed);
                if (currentDistance > targetDistance + 0.15f) currentDistance = targetDistance;
            }
            else
            {
                currentDistance = Mathf.Lerp(currentDistance, targetDistance, dt * pullBackSpeed);
            }

            Vector3 resolvedPos = pivotPos + castDir * currentDistance;
            transform.position = obstructed ? resolvedPos : Vector3.Lerp(transform.position, resolvedPos, dt * positionSmooth);

            Vector3 lookTarget = carTransform.position + yawRot * lookAheadOffset;
            Quaternion desiredRot = Quaternion.LookRotation(lookTarget - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, dt * rotationSmooth);

            // تعديل زاوية الرؤية بسلاسة مع السرعة والنيترو
            if (cam != null)
            {
                float speedRatio = Mathf.Clamp01(targetCar.SpeedKmh / 160f);
                float targetFov = targetCar.IsNitroActive ? boostFov : Mathf.Lerp(baseFov, baseFov + 8f, speedRatio);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, dt * fovSmooth);
            }
        }
    }
}
