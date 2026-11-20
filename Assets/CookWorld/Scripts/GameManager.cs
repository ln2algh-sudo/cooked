using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CookWorld
{
    public enum GameState { Intro, Playing, Paused, Completing, GameOver, Win }

    /// <summary>
    /// Runs one Cook World level: lives, collected ingredients, checkpoints, pause,
    /// game over and the "recipe complete" sequence at the mixing bowl.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public static bool IsPlaying => Instance != null && Instance.State == GameState.Playing;

        [Header("Level info (shown on the intro card)")]
        public string levelTitle = "LEVEL 1";
        public string dessertName = "KLEJA";
        public string greeting = "SAY HI TO KLEJA!";

        [Header("Rules")]
        public int maxLives = 3;
        public float killY = -8f;

        [Header("References")]
        public PlayerController player;
        public Ingredient[] ingredients;
        public RecipeBowl bowl;
        public Material spriteMaterial;
        public string menuSceneName = "MainMenu";

        public GameState State { get; private set; } = GameState.Intro;
        public int Lives { get; private set; }
        public float ElapsedTime { get; private set; }
        public Vector2 RespawnPoint { get; set; }

        public string ToastText { get; private set; }
        public float ToastUntil { get; private set; }
        public float StateChangedAt { get; private set; }

        readonly HashSet<Ingredient> collected = new HashSet<Ingredient>();
        bool lastHitWasBurn;

        // Score System lives in Visual Scripting: read the "Score" scene variable.
        public int CollectedCount => Unity.VisualScripting.Variables.ExistInActiveScene
            && Unity.VisualScripting.Variables.ActiveScene.IsDefined("Score")
            ? Unity.VisualScripting.Variables.ActiveScene.Get<int>("Score") : 0;
        public int TotalIngredients => ingredients != null ? ingredients.Length : 0;
        public bool AllCollected => CollectedCount >= TotalIngredients;
        public bool IsCollected(Ingredient i) => i != null && !i.gameObject.activeSelf; // the VS graph hides collected ingredients

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            Lives = maxLives;

            if (ingredients == null) ingredients = new Ingredient[0]; // filled in by the level builder
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            if (player) RespawnPoint = (Vector2)player.transform.position + Vector2.up * 0.1f;
            SetState(GameState.Intro);
        }

        void Update()
        {
            switch (State)
            {
                case GameState.Intro:
                    if (Time.unscaledTime - StateChangedAt > 0.3f && GameInput.ConfirmPressed()) StartLevel();
                    break;

                case GameState.Playing:
                    ElapsedTime += Time.deltaTime;
                    if (GameInput.PausePressed()) Pause();
                    else if (player && player.transform.position.y < killY) PlayerFell();
                    break;

                case GameState.Paused:
                    if (GameInput.PausePressed()) Resume();
                    break;

                case GameState.GameOver:
                case GameState.Win:
                    if (Time.unscaledTime - StateChangedAt > 1f && GameInput.ConfirmPressed()) Restart();
                    break;
            }
        }

        void SetState(GameState s)
        {
            State = s;
            StateChangedAt = Time.unscaledTime;
        }

        public void Toast(string text, float duration = 2.4f)
        {
            ToastText = text;
            ToastUntil = Time.unscaledTime + duration;
        }

        // ---------- Flow ----------

        public void StartLevel()
        {
            if (State != GameState.Intro) return;
            SetState(GameState.Playing);
            if (player) { player.IgnoreJumpThisFrame(); player.OnLevelStart(); }
            Toast("FIND ALL " + TotalIngredients + " INGREDIENTS!");
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            SetState(GameState.Paused);
            Time.timeScale = 0f;
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
            if (player) player.IgnoreJumpThisFrame();
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameObject.scene.name);
        }

        public void GoToMenu()
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded(menuSceneName)) SceneManager.LoadScene(menuSceneName);
            else Restart();
        }

        // ---------- Gameplay events ----------

        public void Collect(Ingredient ingredient)
        {
            if (State != GameState.Playing || ingredient == null || collected.Contains(ingredient)) return;
            collected.Add(ingredient);
            if (player) player.OnCollect();

            if (AllCollected)
            {
                Toast("ALL INGREDIENTS! TAKE THEM TO THE MIXING BOWL", 3.5f);
                if (bowl) bowl.SetReady(true);
            }
            else
            {
                Toast(ingredient.displayName.ToUpperInvariant() + "!  " + CollectedCount + "/" + TotalIngredients);
            }
        }

        public void PlayerHurt(bool burn)
        {
            lastHitWasBurn = burn;
            Lives = Mathf.Max(0, Lives - 1);
            CameraFollow.Shake(0.25f, 0.25f);

            if (Lives <= 0) DoGameOver();
            else Toast(burn ? "OUCH! THE OVEN IS HOT!" : "CAREFUL! SHARP CUTTER!");
        }

        void PlayerFell()
        {
            Lives = Mathf.Max(0, Lives - 1);
            CameraFollow.Shake(0.2f, 0.2f);
            if (Lives <= 0)
            {
                lastHitWasBurn = false;
                DoGameOver();
                if (player) player.gameObject.SetActive(false);
            }
            else
            {
                if (player) player.Respawn(RespawnPoint);
                Toast("OOPS! MIND THE GAP");
            }
        }

        void DoGameOver()
        {
            SetState(GameState.GameOver);
            if (player) player.Die(lastHitWasBurn);
        }

        /// <summary>Called by the mixing bowl when Kleja touches it.</summary>
        public void TryCompleteRecipe()
        {
            if (State != GameState.Playing) return;

            if (!AllCollected)
            {
                var missing = new List<string>();
                foreach (var i in ingredients)
                    if (i && !IsCollected(i)) missing.Add(i.displayName.ToUpperInvariant());
                Toast("STILL MISSING: " + string.Join(", ", missing.ToArray()), 3f);
                return;
            }

            StartCoroutine(CompleteSequence());
        }

        IEnumerator CompleteSequence()
        {
            SetState(GameState.Completing);
            if (player) player.Celebrate();

            // Each ingredient hops from Kleja into the bowl.
            Vector3 from = player ? player.transform.position + Vector3.up * 1.2f : Vector3.zero;
            Vector3 to = bowl ? bowl.transform.position + Vector3.up * 0.8f : from;
            int k = 0;
            foreach (var ing in ingredients)
            {
                if (!ing) continue;
                StartCoroutine(FlyIcon(ing.icon, from + Vector3.right * (k - 2) * 0.35f, to, 0.6f));
                k++;
                yield return new WaitForSeconds(0.18f);
            }
            yield return new WaitForSeconds(0.7f);
            if (bowl) bowl.Mix();
            CameraFollow.Shake(0.12f, 0.3f);
            yield return new WaitForSeconds(0.9f);

            SetState(GameState.Win);
        }

        IEnumerator FlyIcon(Sprite sprite, Vector3 from, Vector3 to, float duration)
        {
            if (!sprite) yield break;
            var go = new GameObject("FlyingIngredient");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 30;
            if (spriteMaterial) sr.sharedMaterial = spriteMaterial;

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / duration;
                float e = Mathf.SmoothStep(0f, 1f, t);
                Vector3 p = Vector3.Lerp(from, to, e);
                p.y += Mathf.Sin(e * Mathf.PI) * 1.6f;
                go.transform.position = p;
                go.transform.localScale = Vector3.one * Mathf.Lerp(0.9f, 0.45f, e);
                go.transform.rotation = Quaternion.Euler(0f, 0f, e * 360f);
                yield return null;
            }
            Destroy(go);
        }
    }
}