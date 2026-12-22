using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Why.Frontier
{
    /// <summary>
    /// How the present opens. First the lands, into which the lives of all who came before pour; then, by itself, the tree grows
    /// out of them: why things are as they are comes before where everyone stands. Only for whoever has not chosen a way to see yet:
    /// a hand on the map, and it stays the map. Later it opens as it was left.
    /// </summary>
    public sealed class FrontierArrival : GraphModule
    {
        /// <summary>Seconds one looks at the lands before the tree rises from them, and how long that takes.</summary>
        const float Looks = 1.6f, Rises = 3.2f;

        public override int Order => 78;

        GraphRoot root;
        float stood;
        bool stays, listed;

        // what was asked in the present, while the clock has the screen
        static Lens? asked;

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            stood = 0;
            stays = false;
            asked = null;
            // a list of pictures says itself what it wants to see
            listed = Array.IndexOf(Environment.GetCommandLineArgs(), "-frshots") >= 0;
            FrontierShots.Setting("arrive", v => listed = v == "0");
            FrontierShots.Setting("open", v => root.Focus(v)); // as a press on its name does: with the flight
            root.FocusChanged += Opened;
        }

        void OnDestroy()
        {
            if (root != null) root.FocusChanged -= Opened;
        }

        /// <summary>
        /// A view of the clock or the present was opened: the way to see the present keeps its place, or takes it again. Whatever was told
        /// before the tree, a moat, a law or somebody in the river, is over then.
        /// </summary>
        void Opened(ViewPreset preset)
        {
            if (preset == null || root.TourActive || !FrontierRoot.Ready) return;
            bool there = preset.Id == FrontierRoot.View, told = ChainScene.Before;
            if (!there)
            {
                FrontierMode.Leave(!told);
                root.Rig.Leaving = told;
            }

            if (told)
            {
                if (FrontierState.Picked?.Kind == PersonState.Kind) FrontierState.Picked = null;
                PersonState.Close();
                ChainScene.Begin(Scene.None);
            }

            if (there) FrontierMode.Come(3f);
        }

        /// <summary>A question that opens the present, asked from anywhere.</summary>
        public static void Ask(Lens lens)
        {
            asked = null;
            FrontierState.Lens = lens;
        }

        /// <summary>
        /// From the clock the small lands are about their people: a question asked in the present rests while one is out there and stands
        /// again when one is back.
        /// </summary>
        static void Rest()
        {
            if (!FrontierRoot.Ready) return;
            if (!FrontierRoot.Here && FrontierState.Lens != Lens.People)
            {
                asked = FrontierState.Lens;
                FrontierState.Lens = Lens.People;
            }
            else if (FrontierRoot.Here && asked is Lens was)
            {
                asked = null;
                if (FrontierState.Lens == Lens.People) FrontierState.Lens = was;
            }
        }

        void Update()
        {
            if (root != null) Rest();
            if (root == null || listed || FrontierMode.Chosen || !FrontierMode.Has(Mode.Why)) return;
            if (!FrontierRoot.Here || root.TourActive || FrontierWalk.Running || root.CurrentPreset == null || root.CurrentPreset.Id != FrontierRoot.View)
            {
                stood = 0;
                stays = false;
                return;
            }

            if (root.Rig.Flying || stays) return;
            stays = Touched() || FrontierState.Picked != null || FrontierState.Placing || FrontierState.Sea > 0;
            stood += GraphTime.Delta;
            if (!stays && stood > Looks) FrontierMode.Set(Mode.Why, Rises);
        }

        /// <summary>Somebody has begun to do something on the map.</summary>
        static bool Touched()
        {
            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.scroll.ReadValue().sqrMagnitude > 0)) return true;
            Touchscreen touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame) return true;
            Keyboard keys = Keyboard.current;
            return keys != null && keys.anyKey.wasPressedThisFrame;
        }
    }
}
