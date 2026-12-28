using System;
using UnityEngine;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The coming years of a firm and of a state, from the forecasts locked on 27 December 2026 (<see cref="TodayBook"/>). With a year ahead on
    /// the time bar, but none past what was locked, the card of a firm or a state that has such a forecast shows it; its other card (as firms
    /// like it went, the lands' incomes) is one button away, and on today's card and on a card of a farther year one button leads here. It draws nothing on the map and does nothing while no card is asked for.
    /// </summary>
    [GraphScenes(GraphScene.Why)]
    public sealed class ComingLayer : GraphLayer
    {
        public override int Order => 64;

        readonly ComingFirm firm = new ComingFirm();
        readonly ComingState state = new ComingState();

        // the pick whose card the viewer turned to its other side
        static Pick turned;

        // upright: whose card shows its second side
        static Pick second;

        // the year a button of such a card went on to from today, while it is still the year shown
        static float? led;

        public override void Prepare(GraphContext ctx)
        {
        }

        public override void Upload(GraphContext ctx)
        {
            turned = second = claimed = null;
            led = null;
            FrontierCards.RegisterComing(Write);
            FrontierShots.Setting("coming", Choose);
            FrontierShots.Setting("side", v =>
            {
                second = v == "2" ? FrontierState.Picked : null;
                FrontierCards.AskAgain();
            });
            FrontierShots.Setting("about", v =>
            {
                turned = v == "1" ? FrontierState.Picked : null;
                FrontierCards.AskAgain();
            });
        }

        /// <summary>A card led the time bar forward: with that card gone (by Escape or its cross) the year is today again.</summary>
        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (led == null) return;
            // the year was chosen elsewhere: it is the viewer's own now
            if (Mathf.Abs(FrontierState.Year - led.Value) > 0.01f) led = null;
            // (the upright sheet of rules takes the card only for as long as it is read)
            else if (FrontierState.Picked == null && (LawColumn.Current == null || !LawColumn.Current.Open))
            {
                led = null;
                FrontierState.Year = FrontierState.Today;
            }
        }

        /// <summary>
        /// The year on the time bar has not come, and what was locked still speaks of it: up to a year after the last date a forecast was
        /// made for. Farther on the older card says more.
        /// </summary>
        static bool Speaks(float last) => FrontierState.Year > FrontierState.Today + 0.5f && FrontierState.Year <= last + 1;

        static float Last(TodayBook.Firm f)
        {
            float last = 0;
            foreach (TodayBook.Dated d in f.sales) last = Mathf.Max(last, d.at);
            foreach (TodayBook.Chance c in f.ten) last = Mathf.Max(last, c.at);
            return last;
        }

        static float Last(TodayBook.Group states) => states.dates[states.dates.Length - 1].at;

        // the last pick asked about below, and the last date locked for it: asked every frame, so not looked up anew
        static Pick claimed;
        static float locked;

        /// <summary>Whether the card of this pick shows the coming years now: then other marks of its future stay away.</summary>
        public static bool Claims(Pick pick)
        {
            if (!Here || ReferenceEquals(pick, turned)) return false;
            if (!ReferenceEquals(pick, claimed))
            {
                claimed = pick;
                TodayBook.Firm f = FirmOf(pick);
                locked = f != null ? Last(f) : StateOf(pick) != null ? Last(Group("states")) : -1;
            }

            return locked > 0 && Speaks(locked);
        }

        static bool Here => LawDesk.Today != null && FrontierMode.Now == Mode.Where && !FrontierWalk.Running && (GraphRoot.Instance == null || !GraphRoot.Instance.TourActive);

        static TodayBook.Firm FirmOf(Pick pick) => pick != null && pick.Kind == "company" && pick.Id != null ? LawDesk.Today?.FirmOf(pick.Id) : null;

        /// <summary>A land that is a state, or a country of one of the lands that was looked up by its name.</summary>
        static TodayBook.State StateOf(Pick pick)
        {
            if (pick == null || pick.Kind != "zone" || pick.Zone < 0 || LawDesk.Today == null) return null;
            if (!ReferenceEquals(pick, FrontierPlaces.Called)) return LawDesk.Today.StateOf(FrontierRoot.Land.Zones[pick.Zone].id);
            string name = FrontierPlaces.CalledName;
            return Array.Find(LawDesk.Today.states, s => s.name == name || s.name == "Democratic Republic of the Congo" && name == "Democratic Republic of Congo");
        }

        static TodayBook.Group Group(string id) => Array.Find(LawDesk.Today.groups, g => g.id == id);

        Card Write(Pick pick, Card usual)
        {
            if (!Here) return usual;
            TodayBook.Firm f = FirmOf(pick);
            TodayBook.State s = f == null ? StateOf(pick) : null;
            if (f == null && s == null) return usual;
            TodayBook.Group group = Group(f != null ? "firms" : "states");
            if (!Speaks(f != null ? Last(f) : Last(group)))
            {
                // from a past year the way does not lead here
                if (FrontierState.Year < FrontierState.Today - 0.5f) return usual;
                // on to the first date of a firm's forecast, or to the last one of a state's
                float to = f != null ? (f.sales.Length > 0 ? f.sales[0].at : group.dates[1].at - 1) : Last(group) - 1;
                return usual?.Button(FrontierState.Year > FrontierState.Today + 0.5f ? "Its coming years" : "Coming years", () => FrontierState.Year = (led = Mathf.Floor(to)).Value);
            }

            if (ReferenceEquals(pick, turned) && usual != null)
            {
                return usual.Button("Its coming years", () =>
                {
                    turned = null;
                    FrontierCards.AskAgain();
                });
            }

            Card card = new Card { Title = f != null ? f.name : s.name, Subtitle = "Its coming years" };
            if (f != null)
            {
                card.Text = f.salesNow;
                card.Accent = FrontierTiers.Color(FrontierTiers.Now.CompanyTier(f.id));
                card.Source = group.foot;
                firm.Firm = f;
                firm.Tier = card.Accent;
                firm.Year = FrontierState.Year;
                card.Part = firm;
            }
            else
            {
                card.Accent = FrontierLaw.State;
                card.Source = ScreenLayout.IsPortrait && !ReferenceEquals(pick, second) ? group.foot : group.foot + " " + LawDesk.Today.readerIs;
                state.State = s;
                card.Part = state;
            }

            bool other = ReferenceEquals(pick, second);
            (f != null ? (ComingPart)firm : state).Side = other ? 1 : 0;
            card.Button("Today", () => FrontierState.Year = FrontierState.Today);
            if (ScreenLayout.IsPortrait && (f == null || f.sales.Length > 0 && (f.keeps != null || f.ten.Length > 0)))
            {
                card.Button(f != null ? other ? "Its sales" : "Keeps and rank" : other ? "People and output" : "Growth and votes", () =>
                {
                    second = other ? null : pick;
                    FrontierCards.AskAgain();
                });
            }

            if (usual != null)
            {
                card.Button(f == null ? "About the land" : FrontierState.Lens == Frontier.Lens.Future ? "In ten years" : "About the firm", () =>
                {
                    turned = pick;
                    FrontierCards.AskAgain();
                });
            }

            return card;
        }

        // ---------------------------------------------------------------- for a list of pictures

        /// <summary>
        /// coming=nvidia, coming=CHN, coming=Germany (a country inside a land, spaces as underscores), coming=none. A state is asked for
        /// first: the search of the firms takes parts of names, and would find Inditex for IND.
        /// </summary>
        static void Choose(string v)
        {
            turned = second = null;
            string name = v.Replace('_', ' ');
            TodayBook.State s = LawDesk.Today == null ? null : LawDesk.Today.StateOf(v) ?? Array.Find(LawDesk.Today.states, x => string.Equals(x.name, name, StringComparison.OrdinalIgnoreCase));
            int zone = FrontierRoot.Land.ZoneOf(s != null ? s.id : v);
            if (v == "none") FrontierState.Picked = null;
            else if (zone >= 0) FrontierState.Picked = FrontierPlaces.Land(zone);
            else if (s == null && FrontierCompaniesLayer.Find(v, out Pick p)) FrontierState.Picked = p;
            // the box knows one of them by a shorter name
            else if (!FrontierSearch.Visit(s == null ? name : s.id == "COD" ? "Democratic Republic of Congo" : s.name)) Debug.LogError($"[Why] coming: nobody knows '{v}'");
        }
    }
}
