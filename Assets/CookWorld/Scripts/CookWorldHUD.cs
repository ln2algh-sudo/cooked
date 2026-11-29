using UnityEngine;

namespace CookWorld
{
    /// <summary>In-level UI: lives, timer, recipe card, toasts, and the intro / pause / game over / win screens.</summary>
    public class CookWorldHUD : MonoBehaviour
    {
        public Font font;
        public Sprite heartFull;
        public Sprite heartEmpty;
        public Sprite portraitIdle;
        public Sprite portraitBlink;
        public Sprite portraitCelebrate;
        public Sprite portraitBurnt;
        public Sprite portraitHurt;

        GameManager gm;

        void Start() => gm = GameManager.Instance;

        void OnGUI()
        {
            if (!gm) gm = GameManager.Instance;
            if (!gm) return;
            if (font) PixelGUI.font = font;
            Vector2 v = PixelGUI.Begin();

            if (gm.State != GameState.Intro) DrawHud(v);

            switch (gm.State)
            {
                case GameState.Intro: DrawIntro(v); break;
                case GameState.Paused: DrawPause(v); break;
               // case GameState.GameOver: DrawGameOver(v); break;
                case GameState.Win: DrawWin(v); break;
            }
        }

        static string FormatTime(float t)
        {
            int m = Mathf.FloorToInt(t / 60f);
            int s = Mathf.FloorToInt(t % 60f);
            return m.ToString("00") + ":" + s.ToString("00");
        }

        void DrawHud(Vector2 v)
        {
            // Lives + timer
            PixelGUI.Panel(new Rect(20, 20, 236, 104), PixelGUI.CreamSoft, PixelGUI.Dark, 6);
            for (int i = 0; i < gm.maxLives; i++)
                PixelGUI.DrawSprite(new Rect(36 + i * 62, 30, 50, 46), i < gm.Lives ? heartFull : heartEmpty);
            PixelGUI.Label(new Rect(36, 84, 200, 28), "TIME " + FormatTime(gm.ElapsedTime), 16, PixelGUI.Dark, TextAnchor.MiddleLeft, false);

            // Recipe card
            int n = gm.TotalIngredients;
            float w = Mathf.Max(300f, 40f + n * 70f);
            Rect card = new Rect(v.x - w - 20, 20, w, 124);
            PixelGUI.Panel(card, PixelGUI.CreamSoft, PixelGUI.Dark, 6);
            PixelGUI.Label(new Rect(card.x + 20, card.y + 14, w - 40, 22), gm.dessertName + " RECIPE", 16, PixelGUI.Dark, TextAnchor.MiddleLeft, false);
           // PixelGUI.Label(new Rect(card.x + 20, card.y + 14, w - 40, 22), gm.CollectedCount + "/" + n, 16, PixelGUI.Green, TextAnchor.MiddleRight, false); i did it using visual this is just to compare and learn
            for (int i = 0; i < n; i++)
            {
                var ing = gm.ingredients[i];
                if (!ing) continue;
                bool got = gm.IsCollected(ing);
                Rect slot = new Rect(card.x + 20 + i * 70, card.y + 46, 62, 62);
                PixelGUI.Fill(slot, got ? new Color(1f, 0.85f, 0.45f, 0.55f) : new Color(0.3f, 0.18f, 0.1f, 0.18f));
                PixelGUI.DrawSprite(new Rect(slot.x + 5, slot.y + 5, 52, 52), ing.icon, got ? Color.white : new Color(0.15f, 0.1f, 0.08f, 0.45f));
            }

            // Toast
            if (!string.IsNullOrEmpty(gm.ToastText) && Time.unscaledTime < gm.ToastUntil
                && gm.State != GameState.GameOver && gm.State != GameState.Win)
            {
                float a = Mathf.Clamp01((gm.ToastUntil - Time.unscaledTime) / 0.3f);
                var old = GUI.color;
                GUI.color = new Color(1, 1, 1, a);
                float tw = Mathf.Min(v.x - 80, 60 + gm.ToastText.Length * 17f);
                Rect tr = new Rect((v.x - tw) * 0.5f, 720 - 110, tw, 64);
                PixelGUI.Panel(tr, PixelGUI.Cream, PixelGUI.Dark, 6);
                PixelGUI.Label(tr, gm.ToastText, 18, PixelGUI.Dark, TextAnchor.MiddleCenter, false);
                GUI.color = old;
            }
        }

        Rect CenterPanel(Vector2 v, float w, float h)
        {
            PixelGUI.Fill(new Rect(0, 0, v.x, v.y), PixelGUI.Shade);
            Rect r = new Rect((v.x - w) * 0.5f, (v.y - h) * 0.5f, w, h);
            PixelGUI.Panel(r, new Color32(120, 70, 42, 245), PixelGUI.Dark, 8);
            return r;
        }

        void DrawIntro(Vector2 v)
        {
            Rect r = CenterPanel(v, 820, 560);
            PixelGUI.Label(new Rect(r.x, r.y + 30, r.width, 40), gm.levelTitle + ":", 28, Color.white);
            PixelGUI.Label(new Rect(r.x, r.y + 80, r.width, 50), gm.greeting, 36, PixelGUI.Gold);

            float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f)) * 10f;
            bool blink = (Time.unscaledTime % 2.6f) > 2.45f;
            PixelGUI.DrawSprite(new Rect(r.x + 60, r.y + 150 - bob, 190, 160), blink ? portraitBlink : portraitIdle);

            PixelGUI.Label(new Rect(r.x + 290, r.y + 150, 480, 30), "COLLECT THE INGREDIENTS:", 18, Color.white, TextAnchor.MiddleLeft);
            for (int i = 0; i < gm.TotalIngredients; i++)
            {
                var ing = gm.ingredients[i];
                if (!ing) continue;
                float y = r.y + 188 + i * 38;
                PixelGUI.DrawSprite(new Rect(r.x + 296, y, 34, 34), ing.icon);
                PixelGUI.Label(new Rect(r.x + 344, y, 420, 34), ing.displayName.ToUpperInvariant(), 18, PixelGUI.Cream, TextAnchor.MiddleLeft);
            }

            PixelGUI.Label(new Rect(r.x + 30, r.y + 390, r.width - 60, 60),
                "AVOID THE HOT OVENS AND ROTATING CUTTERS, THEN BRING EVERYTHING TO THE MIXING BOWL.", 14, PixelGUI.Cream);
            PixelGUI.Label(new Rect(r.x + 30, r.y + 448, r.width - 60, 24), "MOVE: A/D OR ARROWS    JUMP: SPACE    PAUSE: ESC", 13, PixelGUI.Gold);

            if (PixelGUI.Button(new Rect(r.x + (r.width - 300) * 0.5f, r.y + r.height - 76, 300, 54), "START  >>>", 22))
                gm.StartLevel();
        }

        void DrawPause(Vector2 v)
        {
            Rect r = CenterPanel(v, 520, 330);
            PixelGUI.Label(new Rect(r.x, r.y + 40, r.width, 60), "PAUSED", 44, Color.white);
            if (PixelGUI.Button(new Rect(r.x + 110, r.y + 140, 300, 54), "RESUME", 22)) gm.Resume();
            if (PixelGUI.Button(new Rect(r.x + 110, r.y + 214, 300, 54), "MAIN MENU", 22)) gm.GoToMenu();
        }

        void DrawGameOver(Vector2 v)
        {
            Rect r = CenterPanel(v, 640, 470);
            PixelGUI.Label(new Rect(r.x, r.y + 36, r.width, 70), "GAME OVER", 52, Color.white);
            PixelGUI.DrawSprite(new Rect(r.x + (r.width - 170) * 0.5f, r.y + 120, 170, 140), portraitBurnt ? portraitBurnt : portraitHurt);
            PixelGUI.Label(new Rect(r.x, r.y + 270, r.width, 30), "INGREDIENTS: " + gm.CollectedCount + "/" + gm.TotalIngredients, 18, PixelGUI.Cream);
            if (PixelGUI.Button(new Rect(r.x + 60, r.y + 330, 240, 54), "TRY AGAIN", 20)) gm.Restart();
            if (PixelGUI.Button(new Rect(r.x + 340, r.y + 330, 240, 54), "MENU", 20)) gm.GoToMenu();
        }

        void DrawWin(Vector2 v)
        {
            Rect r = CenterPanel(v, 720, 520);
            PixelGUI.Label(new Rect(r.x, r.y + 34, r.width, 60), gm.dessertName + " IS READY!", 40, PixelGUI.Gold);
            float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)) * 14f;
            PixelGUI.DrawSprite(new Rect(r.x + (r.width - 190) * 0.5f, r.y + 110 - bob, 190, 160), portraitCelebrate);

            PixelGUI.Label(new Rect(r.x, r.y + 292, r.width, 30), "TIME  " + FormatTime(gm.ElapsedTime), 20, Color.white);
            float hx = r.x + (r.width - gm.maxLives * 56) * 0.5f;
            for (int i = 0; i < gm.maxLives; i++)
                PixelGUI.DrawSprite(new Rect(hx + i * 56, r.y + 332, 46, 42), i < gm.Lives ? heartFull : heartEmpty);

            if (PixelGUI.Button(new Rect(r.x + 90, r.y + 410, 250, 54), "PLAY AGAIN", 20)) gm.Restart();
            if (PixelGUI.Button(new Rect(r.x + 380, r.y + 410, 250, 54), "MENU", 20)) gm.GoToMenu();
        }
    }
}
