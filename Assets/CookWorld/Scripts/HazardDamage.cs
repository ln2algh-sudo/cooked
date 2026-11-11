using UnityEngine;

namespace CookWorld
{
    /// <summary>Hurts Kleja on contact with this trigger. Used by the oven flame and the cutter blade.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class HazardDamage : MonoBehaviour
    {
        [Tooltip("True for heat (shows the burnt Kleja sprite).")]
        public bool burns;

        void OnTriggerEnter2D(Collider2D other) => TryHit(other);
        void OnTriggerStay2D(Collider2D other) => TryHit(other);

        void TryHit(Collider2D other)
        {
            if (!enabled) return;
            var p = other.GetComponentInParent<PlayerController>();
            if (p) p.Hit(transform.position, burns);
        }
    }
}
