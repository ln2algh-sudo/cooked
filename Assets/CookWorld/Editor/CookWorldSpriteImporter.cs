using UnityEditor;
using UnityEngine;

namespace CookWorld.EditorTools
{
    /// <summary>
    /// Automatically configures every texture under Assets/CookWorld/Art as a crisp pixel-art sprite
    /// with the right Pixels-Per-Unit and pivot, so the level builder lines everything up.
    /// </summary>
    public class CookWorldSpriteImporter : AssetPostprocessor
    {
        const string ArtRoot = "Assets/CookWorld/Art/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot)) return;
            var ti = (TextureImporter)assetImporter;
            string folder = assetPath.Substring(ArtRoot.Length).Split('/')[0];
            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = (folder == "Backgrounds" || folder == "FX") ? FilterMode.Bilinear : FilterMode.Point;
            ti.maxTextureSize = 2048;

            float ppu = 100f;
            Vector2 pivot = new Vector2(0.5f, 0.5f);
            bool fullRect = false;

            switch (folder)
            {
                case "Characters": pivot = new Vector2(0.5f, 0f); break;
                case "Ingredients": ppu = 128f; break;
                case "Hazards":
                    if (file == "stove_base" || file == "stove_flame") pivot = new Vector2(0.5f, 0f);
                    else if (file == "cutter_stand") pivot = new Vector2(0.5f, (140f - 55f) / 140f); // pivot = blade hub
                    break;
                case "Tiles": ppu = file == "cabinet_tile" ? 40f : 64f; fullRect = true; ti.wrapMode = TextureWrapMode.Repeat; break;
                case "Props": ppu = 64f; pivot = new Vector2(0.5f, 0f); break;
                case "UI": ppu = 64f; break;
            }

            ti.spritePixelsPerUnit = ppu;
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            settings.spriteExtrude = 1;
            ti.SetTextureSettings(settings);
        }
    }
}
