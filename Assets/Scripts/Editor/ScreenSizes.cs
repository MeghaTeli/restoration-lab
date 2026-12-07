// Assets/Scripts/Editor/ScreenSizes.cs
// Guide Day 21, step 1, adapted to Windows: instead of phones in the Device Simulator, the Game view gets the
// desktop and laptop screens the game must fit. Menu: Restoration Lab > 4. Add Windows Screen Sizes. Then pick
// each "RL ..." entry in the Game view's resolution dropdown and check every screen. Safe to run again.
// Unity has no public API for Game view sizes, so this uses its internal GameViewSizes class by reflection; if a
// Unity update renames it, the menu shows a message and you add the sizes by hand (+ at the bottom of the list).
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RL.EditorTools
{
    public static class ScreenSizes
    {
        static readonly (int w, int h, string label)[] Sizes =
        {
            (1920, 1080, "RL desktop 16:9"),
            (1366,  768, "RL small laptop 16:9"),
            (1920, 1200, "RL laptop 16:10"),
            (1280,  800, "RL small laptop 16:10"),
            (2256, 1504, "RL Surface 3:2"),
            (2560, 1440, "RL desktop 1440p"),
            (2560, 1080, "RL ultrawide 21:9"),
            (1280,  720, "RL window 720p"),
        };

        [MenuItem("Restoration Lab/4. Add Windows Screen Sizes", priority = 4)]
        public static void Add()
        {
            try
            {
                var asm = typeof(Editor).Assembly;
                var sizesType = asm.GetType("UnityEditor.GameViewSizes", true);
                var instance = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
                var group = sizesType.GetProperty("currentGroup").GetValue(instance);
                var existing = (string[])group.GetType().GetMethod("GetDisplayTexts").Invoke(group, null);
                var sizeType = asm.GetType("UnityEditor.GameViewSize", true);
                var kindType = asm.GetType("UnityEditor.GameViewSizeType", true);
                var ctor = sizeType.GetConstructor(new[] { kindType, typeof(int), typeof(int), typeof(string) });
                var fixedRes = Enum.Parse(kindType, "FixedResolution");
                var add = group.GetType().GetMethod("AddCustomSize");
                int added = 0;
                foreach (var (w, h, label) in Sizes)
                {
                    if (existing.Any(t => t.StartsWith(label))) continue;
                    add.Invoke(group, new[] { ctor.Invoke(new object[] { fixedRes, w, h, label }) });
                    added++;
                }
                sizesType.GetMethod("SaveToHDD").Invoke(instance, null);
                EditorUtility.DisplayDialog("Restoration Lab",
                    $"{added} screen sizes added ({Sizes.Length - added} were already there).\n\nIn the Game view, open the resolution "
                    + "dropdown (next to Display 1) and check each \"RL ...\" size: title, HUD, case sheet (E2), Journal, Upgrades, Settings.", "OK");
            }
            catch (Exception e)
            {
                Debug.LogWarning("Could not add Game view sizes automatically: " + e.Message);
                EditorUtility.DisplayDialog("Restoration Lab",
                    "Unity did not allow adding the sizes automatically. Add them by hand: Game view > resolution dropdown > +.\n\n"
                    + string.Join("\n", Sizes.Select(s => $"{s.label}: {s.w} x {s.h}")), "OK");
            }
        }
    }
}
