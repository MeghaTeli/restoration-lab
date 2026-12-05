// Assets/Scripts/Presentation/Agents/PathWalker.cs
// Moves a non-player character along a grid path (cell centres). Shared by visitors and staff.
using System.Collections.Generic;
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public class PathWalker : MonoBehaviour
    {
        public float speed = 1.2f;
        public CharacterSprite body;
        readonly Queue<Vector3> _points = new Queue<Vector3>();

        public bool Idle => _points.Count == 0;
        public (int c, int r) Cell
        {
            get { var p = transform.position; return IsoMath.WorldToCell(p.x, p.y); }
        }

        public bool GoTo((int c, int r) goal)
        {
            var path = GridPath.Find(Game.I.Layout.Walkable(), Cell, goal);
            _points.Clear();
            if (path == null) return false;
            foreach (var cell in path)
            {
                var w = IsoMath.CellCenter(cell.c, cell.r);
                _points.Enqueue(new Vector3(w.X, w.Y, 0f));
            }
            return true;
        }

        public void PlaceAt((int c, int r) cell)
        {
            var w = IsoMath.CellCenter(cell.c, cell.r);
            transform.position = new Vector3(w.X, w.Y, 0f);
            _points.Clear();
        }

        void Update()
        {
            Vector2 v = Vector2.zero;
            if (_points.Count > 0)
            {
                var next = _points.Peek();
                var d = next - transform.position;
                float step = speed * Time.deltaTime;
                if (d.magnitude <= step) { transform.position = next; _points.Dequeue(); }
                else { transform.position += d.normalized * step; v = d.normalized; }
            }
            if (body != null) body.Velocity = v;
        }
    }
}
