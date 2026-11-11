using System.Collections;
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
        bool taken;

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
            if (taken) return;
            float t = Time.time * bobSpeed + seed;
            transform.position = basePos + Vector3.up * Mathf.Sin(t) * bobHeight;
            if (glow)
            {
                float s = 1f + Mathf.Sin(t * 1.7f) * 0.08f;
                glow.transform.localScale = new Vector3(s, s, 1f) * 1.15f;
            }
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (taken || !GameManager.IsPlaying) return;
            if (other.GetComponentInParent<PlayerController>() == null) return;
            taken = true;
            GameManager.Instance.Collect(this);
            StartCoroutine(Pop());
        }

        IEnumerator Pop()
        {
            GetComponent<Collider2D>().enabled = false;
            float t = 0f;
            Vector3 start = transform.position;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.35f;
                transform.position = start + Vector3.up * t * 0.6f;
                transform.localScale = Vector3.one * (1f + t * 0.6f);
                SetAlpha(1f - t);
                yield return null;
            }
            gameObject.SetActive(false);
        }

        void SetAlpha(float a)
        {
            if (body) { var c = body.color; c.a = a; body.color = c; }
            if (glow) { var c = glow.color; c.a = a * 0.8f; glow.color = c; }
        }
    }
}
