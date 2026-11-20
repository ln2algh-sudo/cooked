using UnityEngine;
using UnityEngine.SceneManagement;

namespace CookWorld
{
    /// <summary>Title screen in the style of the deck: big pixel "COOK WORLD" title and a START NOW button.</summary>
    public class MainMenu : MonoBehaviour
    {
        public Font font;
        public string firstLevelScene = "Level1_Kleja";
        [Header("Title (edit in the Inspector)")]
        public string titleLine1 = "YOU'RE";
        public string titleLine2 = "COOKED";
        public int titleLine1Size = 72;
        public int titleLine2Size = 112;
        public string tagline = "WHERE EVERY RECIPE COMES TO LIFE.";

        float openedAt;

        void Start()
        {
            Time.timeScale = 1f;
            openedAt = Time.unscaledTime;
        }

        void Update()
        {
            if (Time.unscaledTime - openedAt > 0.3f && GameInput.ConfirmPressed()) Play();
        }

        void Play()
        {
            if (Application.CanStreamedLevelBeLoaded(firstLevelScene)) SceneManager.LoadScene(firstLevelScene);
            else Debug.LogError("Cook World: scene '" + firstLevelScene + "' is not in Build Settings. Run Cook World > Build Game.");
        }

        void OnGUI()
        {
            if (font) PixelGUI.font = font;
            Vector2 v = PixelGUI.Begin();
            float cx = v.x * 0.5f;

            PixelGUI.Label(new Rect(0, 110, v.x, 130), titleLine1, titleLine1Size, Color.white);
            PixelGUI.Label(new Rect(0, 230, v.x, 130), titleLine2, titleLine2Size, Color.white);
            PixelGUI.Label(new Rect(0, 372, v.x, 30), tagline, 18, PixelGUI.Cream);

            float pulse = Mathf.PingPong(Time.unscaledTime * 2f, 1f);
            string arrows = pulse > 0.66f ? ">>>" : pulse > 0.33f ? ">> " : ">  ";
            if (PixelGUI.Button(new Rect(cx - 190, 440, 380, 72), "START NOW " + arrows, 26)) Play();

            if (!Application.isEditor && Application.platform != RuntimePlatform.WebGLPlayer)
                if (PixelGUI.Button(new Rect(cx - 100, 540, 200, 50), "QUIT", 18)) Application.Quit();

            PixelGUI.Label(new Rect(0, 680, v.x, 24), "PRESS ENTER OR SPACE", 12, PixelGUI.Cream);
        }
    }
}