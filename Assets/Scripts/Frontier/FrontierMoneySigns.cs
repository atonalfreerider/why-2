using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>The names on one land's circulation.</summary>
    public struct MoneySigns
    {
        /// <summary>The two rivers', each beside its own; and those of what comes down.</summary>
        public MoneySign Desire, Fear, Wages, Owners, Stays;

        public bool Same(in MoneySigns other) => Desire.Same(other.Desire) && Fear.Same(other.Fear) && Wages.Same(other.Wages) && Owners.Same(other.Owners) && Stays.Same(other.Stays);
    }

    /// <summary>
    /// Finds where the names of a land's rivers can be read as the lands are seen just now: beside what they name, off everything
    /// that shines. When the camera comes to rest a worker looks; a name moves only where it is read much better than where it is.
    /// </summary>
    public sealed class FrontierMoneySigns
    {
        struct Shine
        {
            public Vector3 At;
            public float Half, Light;
        }

        /// <summary>By how much a place must be emptier than the one a name has, as long as the view is the same.</summary>
        const float Better = 0.18f;

        /// <summary>A name also wants so many pixels round it empty.</summary>
        const float Around = 30;

        /// <summary>Where no place is emptier than this there is no name.</summary>
        const float Worst = 1.4f;

        readonly FrontierLand land;
        readonly MoneyCircuit[] circuits;
        readonly List<Shine>[] shines;        // what shines on each tile: its rivers, its companies, and its ground, the gold of the heights most
        readonly MoneyRoom room = new MoneyRoom();
        readonly MoneyRest rest = new MoneyRest();
        readonly Action work;
        Task task;
        Vector3 eye, at;
        float step, alike;
        int asked = -1;
        MoneySigns signs, found;

        /// <summary>The tile whose names were found, -1 for none, and their places.</summary>
        public int Tile { get; private set; } = -1;

        public ref readonly MoneySigns Signs => ref signs;

        /// <summary>Raised when they have changed.</summary>
        public int Version { get; private set; }

        /// <summary>Worker thread.</summary>
        public FrontierMoneySigns(FrontierLand land, MoneyCircuit[] circuits)
        {
            this.land = land;
            this.circuits = circuits;
            shines = new List<Shine>[circuits.Length];
            Parallel.For(0, shines.Length, i => shines[i] = Shining(i));
            work = Find;
        }

        /// <summary>One frame: the tile to be named, what the camera looks at and where it is, in the frontier's space.</summary>
        public void Tick(int tile, Vector3 lookedAt, Vector3 camera)
        {
            rest.Tick(lookedAt, camera);
            if (task != null)
            {
                if (!task.IsCompleted) return;
                if (task.Exception != null) Debug.LogException(task.Exception);
                task = null;
                if (Tile != asked || !found.Same(signs)) Version++;
                Tile = asked;
                signs = found;
            }

            if (tile != asked)
            {
                rest.Forget();
                if (Tile >= 0)
                {
                    // another land: its names come where they are found, those of the last one go
                    Tile = -1;
                    signs = default;
                    Version++;
                }
            }

            if (!rest.Asks) return;
            alike = rest.Look();
            asked = tile;
            at = lookedAt;
            eye = camera;
            step = FrontierLaw.StepHeight * land.Lift;
            task = Task.Run(work);
        }

        List<Shine> Shining(int tile)
        {
            const int coarse = 8;
            List<Shine> all = new List<Shine>(4096);
            FrontierLand.Tile t = land.Tiles[tile];
            float side = 2 * t.half / land.Size;
            for (int j = coarse / 2; j < land.Size; j += coarse)
                for (int i = coarse / 2; i < land.Size; i += coarse)
                {
                    Vector2 f = land.Field[(tile * land.Size + j) * land.Size + i];
                    if (f.y <= 0) continue;
                    float steps = Mathf.Max(0, land.StepsDrawn(t.Zone, FrontierLaw.GroundRank(f.x)));
                    all.Add(new Shine { At = new Vector3((i + 0.5f) * side - t.half, (j + 0.5f) * side - t.half, steps), Half = 0.5f * coarse * side, Light = 0.15f + 0.8f * MoneyRoom.Ground(steps) });   // from afar its lights stand close
                }

            foreach (MoneyRiver r in circuits[tile].All)
                for (int i = 0; i < r.Places; i++)
                {
                    Vector3 place = r.Place(i, out _, out float length, out float half);
                    if (length > 0 || i == 0) all.Add(new Shine { At = place, Half = Mathf.Max(1.3f * half, 0.008f), Light = 1.6f });
                }

            foreach (Vector4 b in circuits[tile].Bodies) all.Add(new Shine { At = b, Half = 0.8f * b.w, Light = 1.2f });
            return all;
        }

        Vector3 Unit(int tile, Vector3 p)
        {
            Vector2 c = land.Centre(tile);
            float grow = land.Grow(tile);
            return new Vector3(c.x + grow * p.x, p.z * step, c.y + grow * p.y);
        }

        MoneySign best;
        float least;

        /// <summary>Finds the places of a land's names, one after the other, each in what the others left. Worker thread.</summary>
        void Find()
        {
            room.Look(eye, at);
            float away = Vector3.Distance(eye, at);
            for (int t = 0; t < shines.Length; t++)
            {
                if (Vector2.Distance(land.Centre(t), new Vector2(at.x, at.z)) > 2.2f * away + land.Tiles[t].half) continue;
                foreach (Shine s in shines[t]) room.Mark(Unit(t, s.At), s.Half * land.Grow(t), s.Light);
            }

            MoneyCircuit circuit = circuits[asked];
            MoneySigns before = Tile == asked ? signs : default;
            found = default;
            best = default;
            least = Worst;
            found.Desire = Beside(circuit, MoneyKind.Desire, before.Desire);
            found.Fear = Beside(circuit, MoneyKind.Fear, before.Fear);

            float most = 0;
            foreach (MoneyRiver r in circuit.Arches) most = Mathf.Max(most, r.Carried);
            foreach (MoneyRiver r in circuit.Arches)
                for (float x = 0.2f; x < 0.9f && r.Carried > 0.3f * most; x += 0.1f)
                    for (int side = -1; side <= 1; side += 2) Offer(r.At(x * r.Length), side, 24, 0, 9, 0, 0.15f * (1 - r.Carried / most), before.Owners);
            found.Owners = Take(9, 0);

            float high = 0.1f;
            foreach (Vector3 p in circuit.Flakes) high = Mathf.Max(high, p.z);
            foreach (Vector3 p in circuit.Flakes)
                for (int side = -1; side <= 1; side += 2)
                    for (float off = 24; off < 100; off += 24) Offer(p, side, off, 0, 5, 19, 0.6f * (1 - p.z / high) + 0.004f * (off - 24), before.Stays);
            found.Stays = Take(5, 19);

            // in the rain, or right beside it
            foreach (Vector3 p in circuit.Drops)
                for (int side = -1; side <= 1; side++) Offer(p, side, 16 * Mathf.Abs(side), 0, 5, 0, 0.2f * Mathf.Abs(side), before.Wages);
            found.Wages = Take(5, 0);
        }

        /// <summary>
        /// A place for the name of one of the two rivers: beside one of its larger ones, near the summit, where it is plain what it does: the one
        /// at the height of a leap, the other where it lies on the ground.
        /// </summary>
        MoneySign Beside(MoneyCircuit circuit, MoneyKind kind, in MoneySign before)
        {
            const int letters = 14, numbers = 21;
            float most = 0;
            foreach (MoneyRiver r in circuit.Rivers)
                if (r.Kind == kind) most = Mathf.Max(most, r.Most);
            foreach (MoneyRiver r in circuit.Rivers)
            {
                if (r.Kind != kind || r.Most < 0.45f * most || r.Low) continue;
                for (int i = 1, step = Mathf.Max(1, r.Places / 24); i < r.Places - 1; i += step)
                {
                    Vector3 p = r.Place(i, out float x, out _, out float half);
                    if (!room.See(Unit(asked, p), out _, out float far)) continue;
                    float dislike = 0.35f * (1 - r.Most / most) + (kind == MoneyKind.Desire ? 0.45f * (1 - r.Open(i)) : 0), edge = 12 + 1.3f * MoneyRoom.Pixels(half * land.Grow(asked), far);
                    for (int side = -1; side <= 1; side += 2)
                        for (int k = 0; k < 3; k++)
                            for (int up = -1; up <= 1; up++) Offer(p, side, edge + 12 * k, 20 * up, letters, numbers, dislike + 0.05f * k + 0.03f * Mathf.Abs(up), before);
                }
            }

            return Take(letters, numbers);
        }

        /// <summary>Offers the next name a place; the emptiest stays.</summary>
        void Offer(Vector3 place, int side, float off, float up, int letters, int numbers, float dislike, in MoneySign before)
        {
            if (!room.See(Unit(asked, place), out Vector2 px, out _)) return;
            MoneySign s = new MoneySign { Shows = true, At = place, Side = side, Off = off, Up = up };
            Rect r = MoneyRoom.Beside(px, s.Side, s.Off, s.Up, letters, numbers);
            s.Behind = room.Full(r);
            float cost = dislike + MoneyRoom.Spoilt(s.Behind) - (s.Same(before) ? Better * alike : 0);
            if (cost >= least) return;
            cost += 0.4f * room.Full(new Rect(r.x - Around, r.y - Around, r.width + 2 * Around, r.height + 2 * Around));
            if (cost >= least) return;
            least = cost;
            best = s;
        }

        MoneySign Take(int letters, int numbers)
        {
            MoneySign taken = best;
            if (taken.Shows && room.See(Unit(asked, taken.At), out Vector2 px, out _))
            {
                room.Take(MoneyRoom.Beside(px, taken.Side, taken.Off, taken.Up, letters, numbers));
            }

            best = default;
            least = Worst;
            return taken;
        }
    }
}
