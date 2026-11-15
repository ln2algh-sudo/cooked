using UnityEngine;

namespace CookWorld
{
    /// <summary>
    /// Keeps a background sprite behind the camera, sized to always cover the view,
    /// scrolling slower than the foreground for a parallax effect.
    /// </summary>
    [DefaultExecutionOrder(1000)] // move AFTER the camera every frame, otherwise the background jitters
    [RequireComponent(typeof(SpriteRenderer))]
    public class ParallaxBackground : MonoBehaviour
    {
        public Camera cam;
        [Range(0f, 1f), Tooltip("1 = glued to the camera, 0 = fixed in the world")]
        public float followFactor = 0.85f;
        public float levelMinX = -10f;
        public float levelMaxX = 50f;

        [HideInInspector] public bool drivenByCamera;

        SpriteRenderer sr;
        float levelCenter;

        void Start()
        {
            if (!cam) cam = Camera.main;
            sr = GetComponent<SpriteRenderer>();
            levelCenter = (levelMinX + levelMaxX) * 0.5f;
            FitToView();
        }

        void FitToView()
        {
            if (!cam || !sr.sprite) return;
            float viewH = cam.orthographicSize * 2f;
            float viewW = viewH * cam.aspect;
            float travel = Mathf.Max(0f, (levelMaxX - levelMinX) - viewW) * 0.5f * (1f - followFactor);
            float needW = viewW + travel * 2f + 0.5f;
            float needH = viewH + 0.5f;
            Vector2 size = sr.sprite.bounds.size;
            float s = Mathf.Max(needW / size.x, needH / size.y);
            transform.localScale = new Vector3(s, s, 1f);
        }

        void LateUpdate()
        {
            // Scenes without a CameraFollow (the main menu) position the background here.
            if (!drivenByCamera && cam) Follow(cam.transform.position);
        }

        public void Follow(Vector3 c)
        {
            float x = levelCenter + (c.x - levelCenter) * followFactor;
            transform.position = new Vector3(x, c.y, transform.position.z);
        }
    }
}
