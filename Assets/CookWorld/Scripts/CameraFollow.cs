using UnityEngine;

namespace CookWorld
{
    /// <summary>Smooth side-scrolling camera with look-ahead, level bounds and screen shake.</summary>
    [DefaultExecutionOrder(900)]
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector2 offset = new Vector2(0f, 1.2f);
        public float smoothTime = 0.18f;
        public float lookAhead = 1.5f;
        [Tooltip("Shake the screen when Kleja gets hurt. Off by default.")]
        public bool screenShake = false;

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
            if (!instance || !instance.screenShake) return;
            shakeAmount = amount;
            shakeUntil = Time.time + duration;
        }

        ParallaxBackground[] backgrounds;

        void Start()
        {
            if (target) transform.position = Clamp(Desired());
#if UNITY_2022_2_OR_NEWER
            backgrounds = FindObjectsByType<ParallaxBackground>(FindObjectsSortMode.None);
#else
            backgrounds = FindObjectsOfType<ParallaxBackground>();
#endif
            foreach (var b in backgrounds) b.drivenByCamera = true;
            MoveBackgrounds(transform.position);
        }

        // The camera moves the backgrounds itself, in the same frame, so they can never lag behind and jitter.
        void MoveBackgrounds(Vector3 camPos)
        {
            if (backgrounds == null) return;
            foreach (var b in backgrounds) if (b) b.Follow(camPos);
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

        Vector3 basePos;
        bool hasBase;

        void LateUpdate()
        {
            if (!hasBase) { basePos = transform.position; hasBase = true; }
            if (target && target.gameObject.activeInHierarchy)
                basePos = Vector3.SmoothDamp(basePos, Clamp(Desired()), ref velocity, smoothTime);

            Vector3 p = basePos;   // smoothing never feeds on the shake offset
            if (screenShake && Time.time < shakeUntil)
            {
                Vector2 r = Random.insideUnitCircle * shakeAmount;
                p += new Vector3(r.x, r.y, 0f);
            }
            transform.position = p;
            MoveBackgrounds(basePos);
        }
    }
}
