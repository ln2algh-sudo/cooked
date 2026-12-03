using UnityEngine;

namespace CookWorld
{
    /// <summary>A floating, glowing recipe ingredient. Touch it to collect.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Ingredient : MonoBehaviour
    {
        public string displayName = "Ingredient";
        public Sprite icon;
        public SpriteRenderer body;
        public SpriteRenderer glow;
        public float bobHeight = 0.12f;
        public float bobSpeed = 2.2f;

        Vector3 basePos;
        float seed;

        void Awake()
        {
            basePos = transform.position;
            seed = Random.value * 10f;
            if (!body) body = GetComponent<SpriteRenderer>();
            if (!icon && body) icon = body.sprite;
            GetComponent<Collider2D>().isTrigger = true;
        }

        void Update()
        {
            float t = Time.time * bobSpeed + seed;
            transform.position = basePos + Vector3.up * Mathf.Sin(t) * bobHeight;
            if (glow)
            {
                float s = 1f + Mathf.Sin(t * 1.7f) * 0.08f;
                glow.transform.localScale = new Vector3(s, s, 1f) * 1.15f;
            }
        }

        // Collecting is handled by the Visual Scripting graph on this object (Score System).
    }
}