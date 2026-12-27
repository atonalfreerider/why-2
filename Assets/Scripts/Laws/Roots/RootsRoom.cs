using System.Collections.Generic;
using UnityEngine;

namespace Why.Laws
{
    /// <summary>What of the screen is taken, kept by cells: a place is asked only about its own neighbourhood.</summary>
    sealed class RootsRoom
    {
        const float Cell = 48, Rim = 8;

        readonly List<Rect> taken = new List<Rect>(4096);
        readonly List<List<int>> cells = new List<List<int>>();
        Vector2 screen;
        int across = 1, down = 1;

        public void Clear(Vector2 screen)
        {
            this.screen = screen;
            taken.Clear();
            across = 1 + Mathf.Max(0, (int)(screen.x / Cell));
            down = 1 + Mathf.Max(0, (int)(screen.y / Cell));
            while (cells.Count < across * down) cells.Add(new List<int>());
            foreach (List<int> c in cells) c.Clear();
        }

        public void Take(Rect r)
        {
            if (r.width < 0) r = new Rect(r.xMax, r.y, -r.width, r.height);
            // off the screen nothing is asked for
            if (!(r.xMax >= 0 && r.yMax >= 0 && r.xMin <= screen.x && r.yMin <= screen.y)) return;
            for (int y = Row(r.yMin); y <= Row(r.yMax); y++)
            {
                for (int x = Column(r.xMin); x <= Column(r.xMax); x++) cells[y * across + x].Add(taken.Count);
            }

            taken.Add(r);
        }

        /// <summary>The whole of it lies on the screen, and nothing that is taken lies under it.</summary>
        public bool Free(Rect r)
        {
            if (r.xMin < Rim || r.xMax > screen.x - Rim || r.yMin < Rim || r.yMax > screen.y - Rim) return false;
            for (int y = Row(r.yMin); y <= Row(r.yMax); y++)
            {
                for (int x = Column(r.xMin); x <= Column(r.xMax); x++)
                {
                    List<int> here = cells[y * across + x];
                    for (int i = 0; i < here.Count; i++)
                    {
                        if (taken[here[i]].Overlaps(r)) return false;
                    }
                }
            }

            return true;
        }

        int Row(float y) => Mathf.Clamp((int)(y / Cell), 0, down - 1);

        int Column(float x) => Mathf.Clamp((int)(x / Cell), 0, across - 1);
    }
}
