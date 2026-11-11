using System.Collections;
using UnityEngine;

namespace CookWorld
{
    /// <summary>Level goal: bring every ingredient here to finish the recipe.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class RecipeBowl : MonoBehaviour
    {
        public SpriteRenderer bowlSprite;
        public SpriteRenderer readyGlow;

        bool ready;
        float nextHintTime;
        Vector3 baseScale;

        void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            if (!bowlSprite) bowlSprite = GetComponent<SpriteRenderer>();
            baseScale = transform.localScale;
            if (readyGlow) readyGlow.enabled = false;
        }

        public void SetReady(bool value)
        {
            ready = value;
            if (readyGlow) readyGlow.enabled = value;
        }

        void Update()
        {
            if (ready && readyGlow)
            {
                float s = 1f + Mathf.Sin(Time.time * 4f) * 0.12f;
                readyGlow.transform.localScale = new Vector3(2.4f * s, 1.6f * s, 1f);
            }
        }

        void OnTriggerEnter2D(Collider2D other) => Touch(other);
        void OnTriggerStay2D(Collider2D other) => Touch(other);

        void Touch(Collider2D other)
        {
            if (!GameManager.IsPlaying || other.GetComponentInParent<PlayerController>() == null) return;
            if (!ready && Time.time < nextHintTime) return;
            nextHintTime = Time.time + 2.5f;
            GameManager.Instance.TryCompleteRecipe();
        }

        /// <summary>Little bounce when the recipe is mixed.</summary>
        public void Mix() => StartCoroutine(MixRoutine());

        IEnumerator MixRoutine()
        {
            for (int i = 0; i < 3; i++)
            {
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime / 0.18f;
                    float k = Mathf.Sin(t * Mathf.PI);
                    transform.localScale = new Vector3(baseScale.x * (1f + 0.15f * k), baseScale.y * (1f - 0.12f * k), baseScale.z);
                    yield return null;
                }
            }
            transform.localScale = baseScale;
        }
    }
}
