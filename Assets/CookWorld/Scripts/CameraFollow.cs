using UnityEngine;

namespace CookWorld
{
    /// <summary>Smooth side-scrolling camera with look-ahead, level bounds and screen shake.</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector2 offset = new Vector2(0f, 1.2f);
        public float smoothTime = 0.18f;
        public float lookAhead = 1.5f;

        [Header("Level bounds (world units)")]
        public float minX = -10f, maxX = 50f, minY = -6f, maxY = 4f;

        static CameraFollow instance;
        static float shakeAmount, shakeUntil;

        Camera cam;
        Vector3 velocity;
        float currentLook;

        void Awake()
        {
            instance = this;
            cam = GetComponent<Camera>();
        }

        public static void Shake(float amount, float duration)
        {
            if (!instance) return;
            shakeAmount = amount;
            shakeUntil = Time.time + duration;
        }

        void Start()
        {
            if (target) transform.position = Clamp(Desired());
        }

        Vector3 Desired()
        {
            var pc = target.GetComponent<PlayerController>();
            float facing = pc ? pc.Facing : 1f;
            currentLook = Mathf.Lerp(currentLook, facing * lookAhead, Time.deltaTime * 2f);
            return new Vector3(target.position.x + offset.x + currentLook, target.position.y + offset.y, transform.position.z);
        }

        Vector3 Clamp(Vector3 p)
        {
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            p.x = (maxX - minX < halfW * 2f) ? (minX + maxX) * 0.5f : Mathf.Clamp(p.x, minX + halfW, maxX - halfW);
            p.y = (maxY - minY < halfH * 2f) ? (minY + maxY) * 0.5f : Mathf.Clamp(p.y, minY + halfH, maxY - halfH);
            return p;
        }

        void LateUpdate()
        {
            if (!target || !target.gameObject.activeInHierarchy) return;
            Vector3 p = Vector3.SmoothDamp(transform.position, Clamp(Desired()), ref velocity, smoothTime);
            transform.position = p;

            if (Time.time < shakeUntil)
            {
                Vector2 r = Random.insideUnitCircle * shakeAmount;
                transform.position = p + new Vector3(r.x, r.y, 0f);
            }
        }
    }
}
