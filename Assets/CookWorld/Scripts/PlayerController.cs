using UnityEngine;

namespace CookWorld
{
    /// <summary>
    /// Kleja's platformer controller: run, jump (coyote time, jump buffering, variable height),
    /// damage, knockback and i-frames.
    ///
    /// ANIMATION: the visuals are driven by a Unity Animator (Assets/CookWorld/Animations/Kleja.controller).
    /// Each state below has its own clip you can edit in Window > Animation:
    ///   Idle, IdleFun, Walk, JumpUp, Fall, Land, Collect, Hello, Hurt, Burnt, Celebrate
    /// This script decides WHICH state plays; the clips decide WHAT it looks like.
    /// If no Animator is assigned, it falls back to the sprite fields below.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        // Animator state names (must match the states in Kleja.controller).
        public const string StIdle = "Idle", StIdleFun = "IdleFun", StWalk = "Walk", StJumpUp = "JumpUp",
            StFall = "Fall", StLand = "Land", StCollect = "Collect", StHello = "Hello",
            StHurt = "Hurt", StBurnt = "Burnt", StCelebrate = "Celebrate";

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

        [Header("Animation")]
        public SpriteRenderer visual;
        public Animator animator;
        [Tooltip("Seconds standing still before Kleja does a little happy dance (IdleFun).")]
        public float idleFunDelay = 6f;
        [Tooltip("How long the IdleFun clip lasts before returning to Idle.")]
        public float idleFunLength = 1.7f;
        public float landTime = 0.14f;
        public float collectTime = 0.55f;
        public float helloTime = 1.1f;
        public float hurtTime = 0.7f;

        [Header("Fallback sprites (only used if no Animator)")]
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
        float airborneSince;
        float invincibleUntil, stunUntil;
        float landUntil, collectUntil, helloUntil, hurtUntil;
        bool lastHitBurn;
        bool celebrating, dead;
        float animTime, stateTime, idleTime;
        string currentState = "";
        Vector3 visualBaseScale;
        Vector2 squash = Vector2.one;
        float inputX;
        int ignoreJumpUntilFrame;
        bool jumpHeldLastFrame;

        public bool IsInvincible => Time.time < invincibleUntil;
        public bool IsGrounded => grounded;
        public float Facing { get; private set; } = 1f;
        public string CurrentAnimation => currentState;

        // Smooths out one-frame contact flicker so the sprite never vibrates between states.
        bool VisuallyGrounded => Time.time - lastGroundedTime < 0.08f;
        bool UsingAnimator => animator != null && animator.runtimeAnimatorController != null;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            rb.sharedMaterial = new PhysicsMaterial2D("KlejaNoFriction") { friction = 0f, bounciness = 0f };
            if (!visual) visual = GetComponentInChildren<SpriteRenderer>();
            if (!animator) animator = visual ? visual.GetComponent<Animator>() : null;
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
            if (!grounded && wasGrounded) airborneSince = Time.time;
            if (grounded && !wasGrounded && Time.time - airborneSince > 0.15f)
            {
                squash = new Vector2(1.18f, 0.84f);
                landUntil = Time.time + landTime;
            }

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

        // ------------------------------------------------------------------ animation

        string ChooseState(Vector2 v)
        {
            float t = Time.time;
            if (dead) return lastHitBurn ? StBurnt : StHurt;
            if (t < hurtUntil) return lastHitBurn ? StBurnt : StHurt;
            if (celebrating) return StCelebrate;
            if (t < collectUntil) return StCollect;
            if (!VisuallyGrounded) return v.y > 0.5f ? StJumpUp : StFall;
            if (t < landUntil) return StLand;
            if (Mathf.Abs(v.x) > 0.3f) return StWalk;
            if (t < helloUntil) return StHello;
            if (currentState == StIdleFun && stateTime < idleFunLength) return StIdleFun;
            if (idleTime > idleFunDelay) return StIdleFun;
            return StIdle;
        }

        void Animate()
        {
            float dt = Time.deltaTime;
            animTime += dt;
            stateTime += dt;
            Vector2 v = rb ? Rb2D.GetVelocity(rb) : Vector2.zero;

            string st = ChooseState(v);
            if (st != currentState)
            {
                if (currentState == StIdleFun) idleTime = 0f;
                currentState = st;
                stateTime = 0f;
                if (UsingAnimator) animator.Play(st, 0, 0f);
            }
            if (st == StIdle) idleTime += dt;
            else if (st != StIdleFun) idleTime = 0f;

            if (!UsingAnimator)
            {
                var s = FallbackSprite(st);
                if (s) visual.sprite = s;
            }

            float bob = (st == StWalk) ? Mathf.Abs(Mathf.Sin(animTime * walkFps * Mathf.PI * 0.5f)) * 0.06f : 0f;
            visual.flipX = Facing < 0f;

            // Squash & stretch eases back to normal.
            squash = Vector2.Lerp(squash, Vector2.one, dt * 12f);
            visual.transform.localScale = new Vector3(visualBaseScale.x * squash.x, visualBaseScale.y * squash.y, visualBaseScale.z);
            visual.transform.localPosition = new Vector3(0f, bob, 0f);

            // Flash while invincible.
            var c = visual.color;
            c.a = (IsInvincible && !dead && Mathf.FloorToInt(Time.time * 14f) % 2 == 0) ? 0.35f : 1f;
            visual.color = c;
        }

        Sprite FallbackSprite(string st)
        {
            bool alt = Mathf.FloorToInt(stateTime * 4f) % 2 == 0;
            Sprite idle0 = idleFrames != null && idleFrames.Length > 0 ? idleFrames[0] : null;
            Sprite idle1 = idleFrames != null && idleFrames.Length > 1 ? idleFrames[1] : idle0;
            switch (st)
            {
                case StWalk:
                    return walkFrames != null && walkFrames.Length > 0
                        ? walkFrames[Mathf.FloorToInt(stateTime * walkFps) % walkFrames.Length] : idle0;
                case StJumpUp: return jumpFrame;
                case StFall: return happyFrame;
                case StLand: return idle1;
                case StCollect:
                case StHello: return celebrateFrame;
                case StHurt: return hurtFrame;
                case StBurnt: return burntFrame;
                case StIdleFun:
                case StCelebrate: return alt ? celebrateFrame : happyFrame;
                default: return (animTime % 2.6f) > 2.45f ? idle1 : idle0;
            }
        }

        // ------------------------------------------------------------------ events

        /// <summary>Called by hazards. burn = true for the hot oven.</summary>
        public void Hit(Vector2 source, bool burn)
        {
            if (IsInvincible || dead || celebrating || !GameManager.IsPlaying) return;

            invincibleUntil = Time.time + invincibleTime;
            stunUntil = Time.time + hurtStunTime;
            lastHitBurn = burn;
            hurtUntil = Time.time + hurtTime;

            float dir = Mathf.Sign(transform.position.x - source.x);
            if (dir == 0f) dir = -Facing;
            Rb2D.SetVelocity(rb, new Vector2(dir * knockbackForce, knockbackForce * 0.9f));
            squash = new Vector2(1.25f, 0.8f);

            GameManager.Instance.PlayerHurt(burn);
        }

        /// <summary>Kleja waves hello when the level starts.</summary>
        public void OnLevelStart() => helloUntil = Time.time + helloTime;

        public void OnCollect()
        {
            collectUntil = Time.time + collectTime;
            squash = new Vector2(0.9f, 1.12f);
        }

        public void Respawn(Vector2 point)
        {
            transform.position = point;
            Rb2D.SetVelocity(rb, Vector2.zero);
            invincibleUntil = Time.time + invincibleTime;
            stunUntil = 0f;
            hurtUntil = 0f;
        }

        public void Die(bool burn)
        {
            dead = true;
            lastHitBurn = burn;
        }

        public void Celebrate()
        {
            celebrating = true;
            animTime = 0f;
        }
    }
}
