using UnityEngine;

namespace CookWorld
{
    /// <summary>
    /// Kleja's platformer controller: run, jump (with coyote time, jump buffering and
    /// variable height), sprite animation, squash &amp; stretch, damage, knockback and i-frames.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        public float moveSpeed = 6f;
        public float groundAcceleration = 70f;
        public float airAcceleration = 40f;
        public float jumpVelocity = 12.5f;
        [Range(0f, 1f)] public float jumpCutMultiplier = 0.5f;
        public float coyoteTime = 0.1f;
        public float jumpBufferTime = 0.12f;
        public float maxFallSpeed = 18f;

        [Header("Damage")]
        public float invincibleTime = 1.5f;
        public float knockbackForce = 7f;
        public float hurtStunTime = 0.35f;

        [Header("Visuals")]
        public SpriteRenderer visual;
        [Tooltip("Frame 0 = normal, frame 1 = blink")]
        public Sprite[] idleFrames;
        public Sprite[] walkFrames;
        public Sprite jumpFrame;
        public Sprite happyFrame;
        public Sprite hurtFrame;
        public Sprite burntFrame;
        public Sprite celebrateFrame;
        public float walkFps = 8f;

        Rigidbody2D rb;
        readonly ContactPoint2D[] contacts = new ContactPoint2D[12];

        bool grounded, wasGrounded;
        float lastGroundedTime = -10f;
        float lastJumpPressTime = -10f;
        float invincibleUntil, stunUntil;
        Sprite overrideSprite;
        float overrideUntil;
        bool celebrating, dead;
        float animTime;
        Vector3 visualBaseScale;
        Vector2 squash = Vector2.one;
        float inputX;
        int ignoreJumpUntilFrame;
        bool jumpHeldLastFrame;

        public bool IsInvincible => Time.time < invincibleUntil;
        public bool IsGrounded => grounded;
        public float Facing { get; private set; } = 1f;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            rb.sharedMaterial = new PhysicsMaterial2D("KlejaNoFriction") { friction = 0f, bounciness = 0f };
            if (!visual) visual = GetComponentInChildren<SpriteRenderer>();
            visualBaseScale = visual.transform.localScale;
        }

        /// <summary>Stops a key press that started the level from also triggering a jump.</summary>
        public void IgnoreJumpThisFrame() => ignoreJumpUntilFrame = Time.frameCount + 1;

        void Update()
        {
            bool canControl = GameManager.IsPlaying && !dead && !celebrating && Time.time >= stunUntil;

            inputX = canControl ? GameInput.Horizontal() : 0f;
            if (canControl && Time.frameCount > ignoreJumpUntilFrame)
            {
                if (GameInput.JumpPressed()) lastJumpPressTime = Time.time;
                // Variable jump height: releasing the button early cuts the rise.
                bool held = GameInput.JumpHeld();
                Vector2 v = Rb2D.GetVelocity(rb);
                if (jumpHeldLastFrame && !held && v.y > 0f)
                    Rb2D.SetVelocity(rb, new Vector2(v.x, v.y * jumpCutMultiplier));
                jumpHeldLastFrame = held;
            }

            if (Mathf.Abs(inputX) > 0.01f) Facing = Mathf.Sign(inputX);
            Animate();
        }

        void FixedUpdate()
        {
            // Ground check from physics contacts: no layers or tags needed.
            wasGrounded = grounded;
            grounded = false;
            int n = rb.GetContacts(contacts);
            for (int i = 0; i < n; i++)
            {
                if (contacts[i].collider != null && !contacts[i].collider.isTrigger && contacts[i].normal.y > 0.6f)
                {
                    grounded = true;
                    break;
                }
            }
            if (grounded) lastGroundedTime = Time.time;
            if (grounded && !wasGrounded && Rb2D.GetVelocity(rb).y <= 0.5f) squash = new Vector2(1.18f, 0.84f);

            Vector2 vel = Rb2D.GetVelocity(rb);

            if (dead || celebrating)
            {
                vel.x = Mathf.MoveTowards(vel.x, 0f, groundAcceleration * Time.fixedDeltaTime);
            }
            else if (Time.time >= stunUntil)
            {
                float target = inputX * moveSpeed;
                float accel = grounded ? groundAcceleration : airAcceleration;
                vel.x = Mathf.MoveTowards(vel.x, target, accel * Time.fixedDeltaTime);

                bool buffered = Time.time - lastJumpPressTime <= jumpBufferTime;
                bool coyote = Time.time - lastGroundedTime <= coyoteTime;
                if (buffered && coyote)
                {
                    vel.y = jumpVelocity;
                    lastJumpPressTime = -10f;
                    lastGroundedTime = -10f;
                    grounded = false;
                    squash = new Vector2(0.82f, 1.2f);
                }
            }

            vel.y = Mathf.Max(vel.y, -maxFallSpeed);
            Rb2D.SetVelocity(rb, vel);
        }

        void Animate()
        {
            animTime += Time.deltaTime;
            Vector2 v = rb ? Rb2D.GetVelocity(rb) : Vector2.zero;
            Sprite s;
            float bob = 0f;

            if (overrideSprite != null && (Time.time < overrideUntil || dead))
                s = overrideSprite;
            else if (celebrating)
                s = (Mathf.FloorToInt(animTime * 4f) % 2 == 0) ? celebrateFrame : happyFrame;
            else if (!grounded)
                s = jumpFrame;
            else if (Mathf.Abs(v.x) > 0.3f && walkFrames != null && walkFrames.Length > 0)
            {
                int f = Mathf.FloorToInt(animTime * walkFps) % walkFrames.Length;
                s = walkFrames[f];
                bob = Mathf.Abs(Mathf.Sin(animTime * walkFps * Mathf.PI * 0.5f)) * 0.06f;
            }
            else
            {
                // Mostly eyes open, quick blink every ~2.6s.
                bool blink = idleFrames != null && idleFrames.Length > 1 && (animTime % 2.6f) > 2.45f;
                s = (idleFrames != null && idleFrames.Length > 0) ? idleFrames[blink ? 1 : 0] : visual.sprite;
            }

            if (s) visual.sprite = s;
            visual.flipX = Facing < 0f;

            // Squash & stretch eases back to normal.
            squash = Vector2.Lerp(squash, Vector2.one, Time.deltaTime * 12f);
            visual.transform.localScale = new Vector3(visualBaseScale.x * squash.x, visualBaseScale.y * squash.y, visualBaseScale.z);
            visual.transform.localPosition = new Vector3(0f, bob, 0f);

            // Flash while invincible.
            var c = visual.color;
            c.a = (IsInvincible && !dead && Mathf.FloorToInt(Time.time * 14f) % 2 == 0) ? 0.35f : 1f;
            visual.color = c;
        }

        void ShowOverride(Sprite s, float duration)
        {
            if (!s) return;
            overrideSprite = s;
            overrideUntil = Time.time + duration;
        }

        /// <summary>Called by hazards. burn = true for the hot oven.</summary>
        public void Hit(Vector2 source, bool burn)
        {
            if (IsInvincible || dead || celebrating || !GameManager.IsPlaying) return;

            invincibleUntil = Time.time + invincibleTime;
            stunUntil = Time.time + hurtStunTime;
            ShowOverride(burn ? burntFrame : hurtFrame, 0.7f);

            float dir = Mathf.Sign(transform.position.x - source.x);
            if (dir == 0f) dir = -Facing;
            Rb2D.SetVelocity(rb, new Vector2(dir * knockbackForce, knockbackForce * 0.9f));
            squash = new Vector2(1.25f, 0.8f);

            GameManager.Instance.PlayerHurt(burn);
        }

        public void OnCollect()
        {
            ShowOverride(happyFrame, 0.45f);
            squash = new Vector2(0.9f, 1.12f);
        }

        public void Respawn(Vector2 point)
        {
            transform.position = point;
            Rb2D.SetVelocity(rb, Vector2.zero);
            invincibleUntil = Time.time + invincibleTime;
            stunUntil = 0f;
        }

        public void Die(bool burn)
        {
            dead = true;
            overrideSprite = burn ? burntFrame : hurtFrame;
            overrideUntil = float.MaxValue;
        }

        public void Celebrate()
        {
            celebrating = true;
            animTime = 0f;
        }
    }
}
