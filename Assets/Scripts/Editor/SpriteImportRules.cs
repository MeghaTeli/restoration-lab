// Assets/Scripts/Editor/SpriteImportRules.cs
// Every PNG gets the right import settings automatically, based on its folder. You never set
// Pixels Per Unit or pivots by hand. Re-import a folder (right-click > Reimport) to apply after changes.
using UnityEditor;
using UnityEngine;

namespace RL.EditorTools
{
    public class SpriteImportRules : AssetPostprocessor
    {
        // Bump this number whenever the rules change: Unity then re-imports every affected file by itself.
        // 2 = sharper world art (mipmaps, trilinear, high-quality compression) and uncompressed UI.
        // 3 = station floor markers in Assets/Art/Markers.
        // 4 = outline.png (outlined cards and slots of the Game UI design).
        // 5 = Journal clips (Resources/Clips): full size, no mipmaps, high-quality compression.
        public override uint GetVersion() => 5;

        void OnPreprocessTexture()
        {
            var p = assetPath.Replace('\\', '/');
            if (p.StartsWith("Assets/Resources/Clips/"))
            {
                var ci = (TextureImporter)assetImporter;
                ci.textureType = TextureImporterType.Default;
                ci.mipmapEnabled = false;                     // shown at or near full size: mipmaps only blur
                ci.npotScale = TextureImporterNPOTScale.None;
                ci.maxTextureSize = 4096;                     // 3840 x 1800 (the default 2048 would halve it)
                ci.wrapMode = TextureWrapMode.Clamp;
                ci.filterMode = FilterMode.Bilinear;
                ci.textureCompression = TextureImporterCompression.CompressedHQ;
                return;
            }
            bool world = p.StartsWith("Assets/Art/Kenney/") || p.StartsWith("Assets/Art/Sprites/") || p.StartsWith("Assets/Resources/Artifacts/");
            bool ui = p.StartsWith("Assets/Resources/UI/") || p.StartsWith("Assets/Resources/ArtifactPieces/");   // pieces: drawn in the case sheet
            // Shards and the station floor markers: world scale (256 px per unit) but pivot in the centre.
            bool shards = p.StartsWith("Assets/Resources/Shards/") || p.StartsWith("Assets/Art/Markers/");
            if (!world && !ui && !shards) return;

            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            // pieces are clicked by their exact outline (Image.alphaHitTestMinimumThreshold needs the pixels)
            ti.isReadable = p.StartsWith("Assets/Resources/ArtifactPieces/");
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            if (world || shards)
            {
                // World art is drawn at 256 px per tile but shown at about 128 px per tile on a 1080p screen.
                // Mipmaps (Kaiser filter = sharp) + trilinear filtering keep that clean instead of grainy and soft.
                ti.mipmapEnabled = true;
                ti.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
                ti.filterMode = FilterMode.Trilinear;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;   // BC7: near-lossless
            }
            else
            {
                // UI is drawn close to its own size: no mipmaps, no compression artefacts on text-like icons.
                ti.mipmapEnabled = false;
                ti.filterMode = FilterMode.Bilinear;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
            }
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
                else if (f == "outline") ti.spriteBorder = new Vector4(30, 30, 30, 30);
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
