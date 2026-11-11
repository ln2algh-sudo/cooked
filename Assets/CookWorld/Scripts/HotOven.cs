using UnityEngine;

namespace CookWorld
{
    /// <summary>
    /// Stove hazard. The flame cycles: OFF (safe) -> WARNING (small flicker, safe) -> ON (burns).
    /// Set alwaysOn for a permanently hot oven.
    /// </summary>
    public class HotOven : MonoBehaviour
    {
        public SpriteRenderer flame;
        public Collider2D flameTrigger;
        public bool alwaysOn;
        public float onDuration = 2.2f;
        public float offDuration = 1.6f;
        public float warnDuration = 0.7f;
        [Tooltip("Seconds to offset this oven's cycle so ovens don't all fire together.")]
        public float phaseOffset;

        Vector3 flameBaseScale;

        public bool IsHot { get; private set; }

        void Awake()
        {
            if (flame) flameBaseScale = flame.transform.localScale;
        }

        void Update()
        {
            float cycle = onDuration + offDuration;
            float t = alwaysOn ? 0f : Mathf.Repeat(Time.time + phaseOffset, cycle);

            float size;
            if (alwaysOn || t < onDuration)
            {
                IsHot = true;
                size = 1f;
            }
            else if (t > cycle - warnDuration)
            {
                IsHot = false;
                size = 0.35f; // warning flicker
            }
            else
            {
                IsHot = false;
                size = 0f;
            }

            if (flameTrigger) flameTrigger.enabled = IsHot;
            if (flame)
            {
                flame.enabled = size > 0f;
                float flick = 1f + Mathf.Sin(Time.time * 28f + phaseOffset) * 0.07f + Mathf.Sin(Time.time * 47f) * 0.04f;
                flame.transform.localScale = new Vector3(flameBaseScale.x * (0.9f + 0.1f * size), flameBaseScale.y * size * flick, flameBaseScale.z);
            }
        }
    }
}
