// Assets/Scripts/Presentation/Systems/Palette.cs
// Hall I palette from the GDD. Change colours here only.
using UnityEngine;

namespace RL.Presentation
{
    public static class Palette
    {
        public static readonly Color Ink = Hex("2B2118");
        public static readonly Color Cream = Hex("FFFAF1");
        public static readonly Color Sand = Hex("F3EAD9");
        public static readonly Color Line = Hex("E2D4BB");
        public static readonly Color Muted = Hex("8A6A4A");
        public static readonly Color Teal = Hex("2A9D8F");
        public static readonly Color Gold = Hex("E9B44C");
        public static readonly Color Red = Hex("D1495B");
        public static readonly Color Dark = new Color(0.12f, 0.09f, 0.07f, 0.88f);
        public static readonly Color Dim = new Color(0.08f, 0.06f, 0.04f, 0.55f);
        // Game UI design (Restoration Lab - Game UI.pdf)
        public static readonly Color Purple = Hex("7E5BB5");
        public static readonly Color Brown = Hex("8C7461");
        public static readonly Color Night = Hex("2B211B");        // case sheet background
        public static readonly Color Panel = Hex("3A2D25");        // dark panel on the case sheet
        public static readonly Color Pink = Hex("FBE1E4");         // warning / wrong clue tile
        public static readonly Color Glass = new Color(0.17f, 0.13f, 0.11f, 0.86f);   // dark HUD pills

        public static Color Material(string mat)
        {
            switch (mat)
            {
                case "alabaster": return Hex("F1E8D4");
                case "limestone": return Hex("D9CBB0");
                case "faience": return Hex("7FC4BC");
                case "granite": return Hex("9A8F86");
                case "marble": return Hex("F4F1EC");
                case "bronze": return Hex("A9824F");
                case "terracotta": return Hex("D08259");
                case "glass": return Hex("A8D8D2");
                default: return Color.white;
            }
        }

        public static Color Hex(string h) => ColorUtility.TryParseHtmlString("#" + h, out var c) ? c : Color.magenta;
    }

    public static class Haptics
    {
        public static void Buzz()
        {
#if UNITY_ANDROID || UNITY_IOS
            if (Game.I != null && Game.I.Save.settings.vibration) Handheld.Vibrate();
#endif
        }
    }
}
