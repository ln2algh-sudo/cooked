using UnityEngine;

namespace CookWorld
{
    /// <summary>Spinning blade hazard. Optionally patrols between two points along a counter.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class RotatingCutter : MonoBehaviour
    {
        public Transform blade;
        public float spinSpeed = 540f;

        [Header("Patrol (leave patrol off for a stationary cutter)")]
        public bool patrol;
        public Vector2 pointA;
        public Vector2 pointB;
        public float moveSpeed = 2f;
        public float pauseAtEnds = 0.4f;

        Rigidbody2D rb;
        bool toB = true;
        float pauseUntil;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        void Update()
        {
            if (blade) blade.Rotate(0f, 0f, -spinSpeed * Time.deltaTime);
        }

        void FixedUpdate()
        {
            if (!patrol || Time.time < pauseUntil) return;
            Vector2 target = toB ? pointB : pointA;
            Vector2 next = Vector2.MoveTowards(rb.position, target, moveSpeed * Time.fixedDeltaTime);
            rb.MovePosition(next);
            if ((next - target).sqrMagnitude < 0.0001f)
            {
                toB = !toB;
                pauseUntil = Time.time + pauseAtEnds;
            }
        }

        void OnDrawGizmosSelected()
        {
            if (!patrol) return;
            Gizmos.color = Color.red;
            Gizmos.DrawLine(pointA, pointB);
            Gizmos.DrawWireSphere(pointA, 0.15f);
            Gizmos.DrawWireSphere(pointB, 0.15f);
        }
    }
}
