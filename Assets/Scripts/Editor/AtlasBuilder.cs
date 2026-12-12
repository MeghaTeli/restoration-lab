// Assets/Scripts/Editor/AtlasBuilder.cs
// Guide Day 18, step 3: packs the sprites into Sprite Atlases (V2) so the hall draws in few batches.
// Only sprites the game really uses go in: the ones the built scene references (floor, walls, props, desert,
// characters, artifacts on display) plus the folders loaded at run time from Resources (UI, shards, artifacts).
// The unused Kenney sprites (hundreds) stay out, so the atlases stay small.
// Windows builds store them as BC7 (a quarter of the size, Day 29).
// Menu: Restoration Lab > 3. Build Sprite Atlases (also run by Build Windows). Safe to run again: it rewrites them.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace RL.EditorTools
{
    public static class AtlasBuilder
    {
        const string Folder = "Assets/Art/Atlases";

        [MenuItem("Restoration Lab/3. Build Sprite Atlases", priority = 3)]
        public static void Build()
        {
            if (!File.Exists(RLMenu.ScenePath)) { EditorUtility.DisplayDialog("Restoration Lab", "Build the game scene first (menu step 2).", "OK"); return; }
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            Directory.CreateDirectory(Folder);

            // Every texture the scene uses, by path.
            var used = AssetDatabase.GetDependencies(RLMenu.ScenePath, true)
                .Where(p => p.EndsWith(".png") && p.StartsWith("Assets/Art/")).ToList();

            var groups = new Dictionary<string, List<string>>
            {
                // world: hall tiles, walls and props, the desert
                ["World"] = used.Where(p => p.StartsWith("Assets/Art/Kenney/") || p.StartsWith("Assets/Art/Sprites/Props/")
                                         || p.StartsWith("Assets/Art/Sprites/Rendered/") || p.StartsWith("Assets/Art/Markers/")).ToList(),
                // people: every frame of every character
                ["Characters"] = used.Where(p => p.StartsWith("Assets/Art/Sprites/Characters/")).ToList(),
            };
            int total = 0;
            foreach (var g in groups) total += Write(g.Key, g.Value.Select(AssetDatabase.LoadAssetAtPath<Object>).Where(o => o != null).ToArray(), 4096);
            // loaded at run time with Resources.Load: whole folders
            total += Write("UI_Shards", new[] { "Assets/Resources/UI", "Assets/Resources/Shards", "Assets/Resources/Artifacts" }
                .Where(AssetDatabase.IsValidFolder).Select(AssetDatabase.LoadAssetAtPath<Object>).ToArray(), 2048);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            SpriteAtlasUtility.PackAllAtlases(EditorUserBuildSettings.activeBuildTarget);
            Debug.Log($"Sprite atlases written to {Folder}: {total} entries. Play and check Game view > Stats > Batches (goal: under 150).");
        }

        /// <summary>Writes one .spriteatlasv2 with these sprites or folders; returns how many entries it holds.</summary>
        static int Write(string name, Object[] objects, int maxSize)
        {
            string path = $"{Folder}/{name}.spriteatlasv2";
            var atlas = new SpriteAtlasAsset();
            atlas.Add(objects);
            SpriteAtlasAsset.Save(atlas, path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(path) as SpriteAtlasImporter;
            if (importer != null)
            {
                importer.includeInBuild = true;
                importer.packingSettings = new SpriteAtlasPackingSettings
                {
                    enableRotation = false,          // rotated sprites break pivots-at-the-feet sorting checks
                    enableTightPacking = true,       // characters and props are mostly transparent
                    padding = 4,
                    blockOffset = 1,
                };
                importer.textureSettings = new SpriteAtlasTextureSettings
                {
                    readable = false, generateMipMaps = false, sRGB = true, filterMode = FilterMode.Bilinear,
                };
                var platform = importer.GetPlatformSettings("DefaultTexturePlatform");
                platform.maxTextureSize = maxSize;
                platform.textureCompression = TextureImporterCompression.Uncompressed;   // Editor fallback
                importer.SetPlatformSettings(platform);
                // Day 29: Windows builds use BC7 (DirectX 11+): near-lossless for painted art at 1 byte per pixel
                // instead of 4. Uncompressed, the Characters atlas alone was 131 MB of a 296 MB build.
                var win = importer.GetPlatformSettings("Standalone");
                win.overridden = true;
                win.maxTextureSize = maxSize;
                win.format = TextureImporterFormat.BC7;
                win.compressionQuality = 100;            // best BC7 encoding (slower to pack, same size)
                importer.SetPlatformSettings(win);
                importer.SaveAndReimport();
            }
            return objects.Length;
        }
    }
}
