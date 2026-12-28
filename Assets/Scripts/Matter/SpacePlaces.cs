using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Why.Matter
{
    /// <summary>
    /// Where the icons of each view float on the screen as it is (<see cref="SpaceChain"/>): looked for on a worker thread, the open view's first and then the
    /// others', once the window has kept its size for a moment. Nobody waits for it: till the answer is there the places found before stand.
    /// </summary>
    public sealed class SpacePlaces
    {
        /// <summary>So long (seconds) a window keeps its size before the search begins: none does while a hand drags its edge.</summary>
        const float Rests = 0.3f;

        readonly string[] views;
        readonly Func<string, Func<CancellationToken, SpaceChain.Place[]>> search;
        readonly Dictionary<string, SpaceChain.Place[]> found = new Dictionary<string, SpaceChain.Place[]>();

        /// <summary>The views asked for on the screen as it is.</summary>
        readonly HashSet<string> asked = new HashSet<string>();

        Task<SpaceChain.Place[]> running;
        CancellationTokenSource stop;
        string runs;
        Vector3 screen;
        float since = Rests;

        /// <param name="search">Gathers, on the main thread, what the search for a view needs, and gives back the search.</param>
        public SpacePlaces(string[] views, Func<string, Func<CancellationToken, SpaceChain.Place[]>> search)
        {
            this.views = views;
            this.search = search;
        }

        /// <summary>The places of a view, by look; null while none are known.</summary>
        public SpaceChain.Place[] Of(string view) => view != null && found.TryGetValue(view, out SpaceChain.Place[] places) ? places : null;

        /// <summary>Once a frame: the view whose places have just been found, or null.</summary>
        /// <param name="now">How broad and how high the picture is, and how large its words are: another one is searched anew.</param>
        public string Tick(Vector3 now, string open, float dt)
        {
            if (now != screen)
            {
                if (screen != Vector3.zero) since = 0;
                screen = now;
                asked.Clear();
                Stop();
            }

            since += dt;
            if (running != null)
            {
                if (!running.IsCompleted) return null;
                Task<SpaceChain.Place[]> done = running;
                running = null;
                if (done.IsFaulted) Debug.LogError($"[Why] no places for the icons of '{runs}': {done.Exception?.GetBaseException()}");
                if (done.Status != TaskStatus.RanToCompletion) return null;
                found[runs] = done.Result;
                return runs;
            }

            if (since < Rests || asked.Count == views.Length) return null;
            runs = Array.IndexOf(views, open) >= 0 && !asked.Contains(open) ? open : Array.Find(views, v => !asked.Contains(v));
            asked.Add(runs);
            stop = new CancellationTokenSource();
            CancellationToken token = stop.Token;
            Func<CancellationToken, SpaceChain.Place[]> work = search(runs);
            running = Task.Run(() => work(token), token);
            return null;
        }

        /// <summary>Lets go of a search that runs: its answer is for a screen that is no more.</summary>
        public void Stop()
        {
            stop?.Cancel();
            running = null;
        }
    }
}
