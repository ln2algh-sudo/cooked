using UnityEngine;

namespace CookWorld
{
    /// <summary>Plays a list of sprite frames with per-frame durations, with an optional hop. Used on the menu.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SimpleFrameAnimator : MonoBehaviour
    {
        public Sprite[] frames;
        public float[] durations;
        public float hopHeight = 0f;
        public float hopSpeed = 3f;

        SpriteRenderer sr;
        Vector3 basePos;
        int index;
        float timer;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            basePos = transform.localPosition;
            if (frames != null && frames.Length > 0) sr.sprite = frames[0];
        }

        void Update()
        {
            if (frames != null && frames.Length > 1)
            {
                timer += Time.deltaTime;
                float d = (durations != null && index < durations.Length) ? durations[index] : 0.2f;
                if (timer >= d)
                {
                    timer -= d;
                    index = (index + 1) % frames.Length;
                    sr.sprite = frames[index];
                }
            }
            if (hopHeight > 0f)
                transform.localPosition = basePos + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * hopSpeed)) * hopHeight;
        }
    }
}
