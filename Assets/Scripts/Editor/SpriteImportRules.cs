// Assets/Scripts/Editor/SpriteImportRules.cs
// Every PNG gets the right import settings automatically, based on its folder. You never set
// Pixels Per Unit or pivots by hand. Re-import a folder (right-click > Reimport) to apply after changes.
using UnityEditor;
using UnityEngine;

namespace RL.EditorTools
{
    public class SpriteImportRules : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            var p = assetPath.Replace('\\', '/');
            bool world = p.StartsWith("Assets/Art/Kenney/") || p.StartsWith("Assets/Art/Sprites/") || p.StartsWith("Assets/Resources/Artifacts/");
            bool ui = p.StartsWith("Assets/Resources/UI/");
            bool shards = p.StartsWith("Assets/Resources/Shards/");
            if (!world && !ui && !shards) return;

            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.spritePixelsPerUnit = ui ? 100 : 256;   // world: 256 px = one tile (Kenney's own setting)

            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteAlignment = (int)(world ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
            ti.SetTextureSettings(s);

            if (ui)
            {
                string f = System.IO.Path.GetFileNameWithoutExtension(p);
                if (f == "panel") ti.spriteBorder = new Vector4(32, 32, 32, 32);
                else if (f == "pill") ti.spriteBorder = new Vector4(24, 24, 24, 24);
                else if (f == "button") ti.spriteBorder = new Vector4(30, 36, 30, 30);
            }
        }

        void OnPreprocessAudio()
        {
            var ai = (AudioImporter)assetImporter;
            var settings = ai.defaultSampleSettings;
            bool music = assetPath.Contains("/Music/");
            settings.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = music ? 0.5f : 0.7f;
            ai.defaultSampleSettings = settings;
            ai.forceToMono = true;
        }
    }
}
