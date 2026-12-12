// Assets/Scripts/Presentation/UI/ClipPlayer.cs
// Plays a recorded clip in the Journal: one texture holding 30 frames in a 6 x 5 grid of 640 x 360 px cells
// (3840 x 1800 JPG, made by the ClipRecorder tool; 341 x 192 cells were blurry when enlarged - playtest), shown frame by frame on a RawImage. Loops, with a short hold on the last
// frame. Unscaled time, so it plays while a lesson pauses the museum.
using UnityEngine;
using UnityEngine.UI;

namespace RL.Presentation
{
    [RequireComponent(typeof(RawImage))]
    public class ClipPlayer : MonoBehaviour
    {
        public const int Cols = 6, Rows = 5, Frames = Cols * Rows, CellW = 640, CellH = 360, SheetW = 3840, SheetH = 1800;
        /// <summary>The frame shown in the Journal list before the clip is clicked.</summary>
        public const int Poster = 15;
        const float Fps = 7f, Hold = 1.2f;

        RawImage _img;
        float _t;
        bool _playing;

        /// <summary>The clip's texture, or null when it has not been recorded yet.</summary>
        public static Texture2D Load(string id) => Resources.Load<Texture2D>("Clips/" + id);

        public void Play(Texture2D sheet)
        {
            _img = GetComponent<RawImage>();
            _img.texture = sheet;
            _t = 0f; _playing = true;
            Show(0);
        }

        /// <summary>One still frame (the Journal list: clips play only when you click them - playtest).</summary>
        public void Still(Texture2D sheet, int frame = Poster)
        {
            _img = GetComponent<RawImage>();
            _img.texture = sheet; _playing = false;
            Show(Mathf.Clamp(frame, 0, Frames - 1));
        }

        void Update()
        {
            if (!_playing || _img == null || _img.texture == null) return;
            _t += Time.unscaledDeltaTime;
            float loop = Frames / Fps + Hold;
            float t = _t % loop;
            Show(Mathf.Min(Frames - 1, (int)(t * Fps)));
        }

        void Show(int frame)
        {
            int col = frame % Cols, row = frame / Cols;
            // rows are written from the top of the sheet down
            _img.uvRect = new Rect((float)(col * CellW) / SheetW, 1f - (float)((row + 1) * CellH) / SheetH,
                                   (float)CellW / SheetW, (float)CellH / SheetH);
        }
    }
}
