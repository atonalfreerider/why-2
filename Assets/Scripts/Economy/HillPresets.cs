using System;
using System.Collections.Generic;
using UnityEngine;
using Why.Economy.Land;
using Why.Economy.Layers;

namespace Why.Economy
{
    /// <summary>Camera poses for the wave and the separate 3D decision program. Targets are land-local (the frame stands
    /// on the road's present moment: z is time, the hillside rises toward +x); yaw is relative to looking along the
    /// road into the future, so 180 looks back from the future at the crest's face and 90 looks across the wake.
    /// Each view's subtitle says in about fifteen plain words what the picture shows; how to read its colors and marks is
    /// the view's key (<see cref="Key"/>), which the HUD's legend shows, during the tour too.</summary>
    public static class HillPresets
    {
        public static List<ViewPreset> Build()
        {
            var f = EconomyStage.Land();
            var list = new List<ViewPreset>();
            float crest = HillLandscape.Z(EconomyState.Year);
            // 1972's view stands on the year its chip shows: opened on 1972, moved from there, it follows
            int then = LandView.PresetId == "y1972" ? EconomyState.Year : EconomyViews.Year1972;
            float back = HillLandscape.Z(then);
            // The views of the whole time axis (the overview, the companies' lives, the money chart) frame the wake up to the
            // present whatever year the crest stands at: an earlier year, or the replay, grows the wave across them instead of
            // carrying them into the empty past before the first rib. The other views stand on the crest.
            float axis = HillLandscape.Z(System.Math.Max(EconomyState.Year, EconomyState.DefaultYear(EconomyState.MaxYear)));
            // The Wave view is the sweep through time redrawn as point-cloud bodies (HillSweepLayer; Docs/hills-design/SWEEP.md),
            // unless the app runs with -classicwave: then the wave of ridges and ribs, for comparison. The layer fits the camera
            // to the year shown; this pose only starts the flight.
            if (HillSweepLayer.On)
                Add("overview", HillSweepLayer.Title, HillSweepLayer.Subtitle, KeyCode.Alpha1, HillSweepLayer.DefaultTarget, 180, 8, 1150);
            else
                Add("overview", "The US economy, a wave through time", "Each rib across the wave is one year's economy; the bright crest in front is the year shown, and the past stretches behind it.", KeyCode.Alpha1, new Vector3(95, 18, axis - 70), 140, 26, 270);
            Add("section", "Families through time", "Each line is one simulated life. Partners' lines meet, and a child's life begins where they join.", KeyCode.Alpha2, Vector3.zero, 0, 6, 6.2f);
            Add("landscape", "Layers of the economy", "Each industry is a ridge as wide as its share of what the economy produces, layered from raw materials up to tech.", KeyCode.Alpha3, new Vector3(105, 26, crest - 20), 152, 18, 210);
            // A lower camera than the other crest views: the owners' climbs end in the clouds above the hills, in frame. The
            // year's split of the dollar is printed once, in the scene over a bar of its parts (HillCaptureLayer): there it
            // follows a what-if program as the drawing does, and it shows during the tour too, when this subtitle is hidden.
            Add("capture", "Who keeps the money", "Where each household dollar goes at the market: to wages, to owners, to upkeep, to imports and to taxes.", KeyCode.Alpha4, new Vector3(120, 40, crest - 14), 150, 28, 150);
            // Lower and farther than the views of the slopes, so that the whole hill and the top 1% floating over it are in frame.
            Add("people", "Class is height on the hill that pays you", "Groups of households stand on the hill of the industry that pays them, higher with more income; the top 1% float above.", KeyCode.Alpha5, new Vector3(98, 30, crest - 14), 152, 20, 175);
            Add("rivers", "Rivers of desire and fear", "Household spending flows to the industries that sell what it buys, in two colours: rose for wants, ice blue for fears.", KeyCode.Alpha6, new Vector3(100, 24, crest - 18), 150, 42, 175);
            Add("mind", "Inside one decision", "One mind deciding: what is wanted ahead, what is feared behind, and what becomes of the money.", KeyCode.Alpha7, HillLandscapeLayer.MindOrigin + new Vector3(0, 1, 0), 0, 4, 15);
            Add("society", "Repeated encounters", "Groups of households meet again and again and choose to cooperate or cheat; most copy what the other did last time.", KeyCode.Alpha8, new Vector3(90, 20, crest - 14), 150, 46, 150);
            Add("foundation", "Government, the bedrock", "Federal spending as the bedrock under every hill, in layers by what it pays for; taxes flow in, and programmes flow out to people.", KeyCode.Alpha9, new Vector3(100, 11, crest - 16), 168, 9, 205);
            Add("companies", "Companies live and die", "Each road is a company's life on its industry's ridge, higher and broader with its market value.", KeyCode.Alpha0, new Vector3(100, 22, axis - 68), 104, 33, 302);
            Add("social", "Attention above capital", "The most-followed Americans (followers across platforms, 2025) float above the economy, placed by who follows whom on Instagram.", KeyCode.None, new Vector3(95, 70, crest - 10), 150, 18, 175);
            Add("roots", "Industries depend on each other", "Roads join the industries that buy the most from one another; the wider the road, the more money a year.", KeyCode.None, new Vector3(100, 25, crest - 16), 150, 34, 190);
            Add("betrayal", "One betrayal", "One group cheats a partner that trusted it. Play the rounds: roads turn rose where others strike back and blue again where they forgive.", KeyCode.None, new Vector3(90, 20, crest - 14), 150, 46, 150);
            // Aimed high enough that today's crest, outlined over 1972's (HillWaveLayer), stays below the title: its tech end,
            // highest and furthest up the hillside, stands about 150 px down at 1920x1080, right of the What if? chip (aimed 10
            // units lower, it stood behind the title). From 190 units the comparison's labels keep the size they were made for.
            // HillWaveLayer sizes the tiers' shares and places the bedrock's name for this pose (Then, Face): measure them
            // again if it changes.
            Add("y1972", "The economy in " + then, Subtitle1972(then), KeyCode.None, new Vector3(60, 15, back - 30), 140, 24, 201);
            Add("strategy", "Companies spend too", "Where one large company's money went in its latest year: to suppliers, workers, the future, its owners and the state.",
                KeyCode.None, new Vector3(107, 24, crest - 19), 162, 32, 270);
            // The price of money and the edge of trade stand beyond the far side of the wave (HillMoneyLayer), seen from
            // beyond them so time runs left to right with the wave behind. The chart ends at the year on screen.
            float first = HillLandscape.Z(1950);
            int shown = LandService.ShownYear > 0 ? LandService.ShownYear : EconomyState.Year;
            Add("money", "The price of money, and trade", "Yearly rates up to " + shown + ": the central bank's rate, what homebuyers and the government pay to borrow, and the tax on imports.",
                KeyCode.None, new Vector3(HillMoneyLayer.ChartX, MoneyAim, (first + axis) * .5f), 270, 6, 128);
            // Other governments (HillRegimeLayer): the crest's cross-section from the future, its bedrock redrawn by the regime;
            // aimed toward the valley so the whole section stands left of the panel (from the future, +x runs to the left).
            Add(HillRegimeLayer.View, "What if: the US economy on another government", "The same US hills standing on the government of Sweden, China, Saudi Arabia or the Soviet Union: a thought experiment.",
                KeyCode.None, new Vector3(88, 24, crest), 172, 6, 300);
            // The decade's ladder stands beside the wave (HillMobilityLayer): seen from the hills' side so time runs left
            // to right, its labels and the crest's year on the right.
            float decade = HillLandscape.Z(EconomyState.Year - Model.Mobility.DefaultWindow);
            Add("mobility", "Who moved up or down, and what came with it", "Five income levels ten years ago (left) and now (right): who climbed, stayed or fell, and what happened in their lives.",
                KeyCode.None, new Vector3(HillMobilityLayer.LadderX, HillMobilityLayer.LadderY + HillMobilityLayer.RungStep * 2 - 1, (decade + crest) * .5f - 4), 270, 4, 76);
            // The present, taken apart (HillPresentLayer): the crest's cut face exploded into the empty future beyond it, seen
            // from further on, looking back at the crest 20 degrees off the wave's axis (the design's pose, its distance grown
            // with the present's width). Entering plays the choreography (PresentFace, then PresentRise, then this pose).
            Add(HillPresentLayer.View, "The present, taken apart", "This year's economy taken apart: each industry a field of its firms, each peak as wide as its market share and as tall as its margin, gold above normal profit.",
                KeyCode.None, new Vector3(PresentX, 70, crest + PresentLayout.Gap0 + 100), 160, 24, 590);
            // The present as a contest (HillAdvantageLayer): the crest of 2026 opened into the arena past it, seen from the
            // future side and above, looking back toward the wave 20 degrees off its axis. Key I opens it (the crest's cut
            // face, then the floor spreading out of it as the peaks rise).
            Add(HillAdvantageLayer.View, "The present as a contest", "2026's economy as a contest: each company's balance sheet inside its market value, higher the more it dominates; money flows between them, owners in gold above.",
                KeyCode.I, HillAdvantageLayer.FrameTarget(crest), HillAdvantageLayer.FrameYaw, HillAdvantageLayer.FramePitch, HillAdvantageLayer.FrameDistance);
            // Advantage through history (HillHistoryLayer): the AI story's lanes over the wave of its years, seen from the
            // hillside so time runs left to right; the layer flies to the story and year shown, and opens the cross-section.
            Add(HillHistoryLayer.View, "Advantage through history", "Who held the advantage, and why: states, armies, alliances, companies and labs as tubes through time, opened into a cross-section at a moment.",
                KeyCode.None, new Vector3(HillHistoryLayer.LaneX, 170, HillLandscape.Z(1986)), 266, 5, 330);
            // Who holds power (HillPoliticsLayer): the government's cross-section at the crest's year, seen straight from the
            // future and 15 degrees from above, the parties' past slanting back to the left behind it; the layer flies to the
            // year shown, fitting the shell and the parties into the screen the HUD, the panel and the portrait cards leave
            // free. This pose only starts the flight.
            Add(HillPoliticsLayer.View, PoliticsTitle, "Parties rise and fall with power through time; the president's officers cascade below; the armed forces ring the country.",
                KeyCode.None, new Vector3(130, 84, crest), 180, 15, 400);
            // The followed person (HillPersonLayer, HillDilemmaLayer): poses follow where the person stands.
            foreach (string id in PersonViews) list.Add(Person(id));
            // The viewer (HillYouLayer): the pose follows where the "You" panel places them.
            list.Add(You());
            // The families: a side view of the road's last decades, from the valley side, with the wave rising behind.
            var section = list[1]; section.FixedTarget = EconomyStage.OnRoad(EconomyState.Year - 9, .55f, EconomyStyle.FramingRho) + Vector3.up * 1.5f;
            section.FixedYaw = f.Yaw + 70; section.Pitch = 14; section.Distance = 11; section.PortraitWidth = 9;
            // upright time runs from the foot of the screen to its head: seen along the road, from above
            section.PortraitYaw = f.Yaw + 12; section.PortraitPitch = 52;
            return list;

            void Add(string id, string title, string subtitle, KeyCode key, Vector3 target, float yaw, float pitch, float distance) =>
                list.Add(Make(id, title, subtitle, key, target, yaw, pitch, distance));
        }

        /// <summary>The middle of the exploded present across the land (land-local x, at the latest year's width): the
        /// terraces run from about 50 to 580 at <see cref="PresentLayout.S"/> times the crest's width plus their gaps.</summary>
        const float PresentX = 290;

        /// <summary>The present's first pose (not in the catalog): the crest's cut face from the future, as the regimes view
        /// sees it, where the choreography starts.</summary>
        public static ViewPreset PresentFace() => Make(HillPresentLayer.View, "The present, taken apart", "", KeyCode.None,
            new Vector3(110, 24, HillLandscape.Z(EconomyState.Year)), 172, 6, 300);

        /// <summary>The present's second pose (not in the catalog): pulled back and up as the cut face grows to full scale.</summary>
        public static ViewPreset PresentRise() => Make(HillPresentLayer.View, "The present, taken apart", "", KeyCode.None,
            new Vector3(PresentX - 20, 40, HillLandscape.Z(EconomyState.Year) + PresentLayout.Gap0 + 100), 160, 18, 700);

        /// <summary>A pose of the contest at a world target (the strata's focus, HillAdvantageLayer.FocusOn): the view's yaw,
        /// the given pitch and distance (not in the catalog).</summary>
        public static ViewPreset AdvantagePose(Vector3 worldTarget, float pitch, float distance)
        {
            var p = Make(HillAdvantageLayer.View, "The present as a contest", "", KeyCode.None, Vector3.zero, HillAdvantageLayer.FrameYaw, pitch, distance);
            p.FixedTarget = worldTarget;
            return p;
        }

        /// <summary>The contest's first pose (not in the catalog): the crest's cut face from the future, where the arena opens.</summary>
        public static ViewPreset AdvantageFace() => Make(HillAdvantageLayer.View, "The present as a contest", "", KeyCode.None,
            new Vector3(110, 24, HillLandscape.Z(EconomyState.Year)), 172, 8, 320);

        /// <summary>The contest's history (not in the catalog): the wave from 1947 to the crest seen from the hillside, so time
        /// runs left to right into the arena on the right (as the money view's yaw 270); the lineage's lane and the contests on
        /// the companies' lifelines in front of the wave.</summary>
        public static ViewPreset AdvantageHistory()
        {
            float first = HillLandscape.Z(1947), crest = HillLandscape.Z(EconomyState.Year);
            return Make(HillAdvantageLayer.View, "The present as a contest: its history", "", KeyCode.None,
                new Vector3(190, 22, (first + crest) * .5f + 30), 262, 12, 285);
        }

        /// <summary>A pose of history (not in the catalog): a land-local target, the yaw from the road's direction, pitch and
        /// distance, as the layer frames the story and year shown (HillHistoryLayer.FlyToState).</summary>
        public static ViewPreset HistoryPose(Vector3 target, float yaw, float pitch, float distance) =>
            Make(HillHistoryLayer.View, "Advantage through history", "", KeyCode.None, target, yaw, pitch, distance);

        /// <summary>The politics view's title, in the catalog and in its fitted poses.</summary>
        const string PoliticsTitle = "Who holds power";

        /// <summary>A pose of the politics view (not in the catalog): a land-local target, the yaw from the road's direction,
        /// pitch and distance, as the layer frames the year shown (HillPoliticsLayer.FlyToState).</summary>
        public static ViewPreset PoliticsPose(Vector3 target, float yaw, float pitch, float distance) =>
            Make(HillPoliticsLayer.View, PoliticsTitle, "", KeyCode.None, target, yaw, pitch, distance);

        /// <summary>A pose of the sweep through time (not in the catalog): a land-local target, the yaw from the road's direction,
        /// pitch and distance, as the layer fits the year shown (HillSweepLayer.FlyToState); its portrait width is 0, the fitted
        /// distance standing on a portrait screen too.</summary>
        public static ViewPreset SweepPose(Vector3 target, float yaw, float pitch, float distance)
        {
            var p = Make(HillSweepLayer.View, HillSweepLayer.Title, "", KeyCode.None, target, yaw, pitch, distance);
            p.PortraitWidth = 0;
            return p;
        }

        /// <summary>The views of the followed person (keyless; the tour points at them by id).</summary>
        public static readonly string[] PersonViews = { "atom", "dilemma", "ladder" };

        static ViewPreset Make(string id, string title, string subtitle, KeyCode key, Vector3 target, float yaw, float pitch, float distance)
        {
            var f = EconomyStage.Land();
            var preset = new ViewPreset { Id = id, Title = title, Subtitle = subtitle, Key = key, FixedTarget = f.World(target), FixedYaw = f.Yaw + yaw,
                Pitch = pitch, Distance = distance, PortraitWidth = id == "foundation" ? 275 : id == "companies" || id == "social" || id == "society" || id == "betrayal" ? 215 : id == "y1972" ? 245 : id == "mind" ? 12 : id == "atom" || id == "dilemma" ? 24 : id == "you" ? 44 : id == "mobility" ? HillMobilityLayer.UprightWidth : id == "strategy" ? 270 : id == HillRegimeLayer.View ? 305 : id == HillPoliticsLayer.View ? 330 : id == HillPresentLayer.View || id == HillAdvantageLayer.View ? 600 : id == "landscape" ? 275 : id == "money" ? MoneyAcross : 165,
                YaOld = DeepTime.NowYear - EconomyStyle.FirstYear, YaNew = 0, LogOffset = EconomyStyle.WindowLogOffset, Length = EconomyStyle.WindowLength,
                RhoScale = EconomyStyle.RhoScale, YScale = EconomyStyle.YScale };
            // upright there is no panel beside the land: it stands in the middle, and above the panel folded at the foot
            if (id == "mobility") preset.PortraitTarget = f.World(new Vector3(HillMobilityLayer.LadderX, 18,
                HillMobilityLayer.Middle(EconomyState.Year - Model.Mobility.DefaultWindow, EconomyState.Year)));
            else if (id == "foundation")
            {
                preset.PortraitTarget = f.World(target + new Vector3(41, -18, -6));
                preset.PortraitYaw = f.Yaw + yaw + 30; preset.PortraitPitch = 24;
            }
            // upright 1972's land stands right of the middle: the latest crest's outline reaches out to the left
            else if (id == "y1972") preset.PortraitTarget = f.World(target + new Vector3(38, 0, 14));
            // upright the season's panel lies over the foot of the encounters: the pair that is named, at the near corner, stands above it
            else if (id == "society" || id == "betrayal") preset.PortraitTarget = f.World(target + new Vector3(-16, -18, 12));
            else if (id == "strategy") preset.PortraitTarget = f.World(new Vector3(128, -44, HillLandscape.Z(EconomyState.Year) - 8));
            // upright there is room for the top 1% also over slopes seen more from above
            else if (id == "people") { preset.PortraitTarget = f.World(new Vector3(80, 20, target.z)); preset.PortraitPitch = 34; }
            else if (id == HillRegimeLayer.View)
            {
                // upright the block is turned, so that its long face recedes and the camera comes nearer
                preset.PortraitTarget = f.World(new Vector3(118, -52, target.z));
                preset.PortraitYaw = f.Yaw + yaw + 24; preset.PortraitPitch = 16;
            }
            return preset;
        }

        /// <summary>A view of the followed person, posed on where <see cref="PersonFocus"/> last placed them (a default
        /// near the crest before a person is placed).</summary>
        public static ViewPreset Person(string id)
        {
            float crest = HillLandscape.Z(EconomyState.Year);
            bool ready = PersonFocus.Ready;
            Vector3 place = ready ? PersonFocus.Place : new Vector3(80, 20, crest - 3);
            // the person is one of the simulation's, never a real record: say so wherever they are named
            string name = ready && PersonFocus.Life != null ? "Synthetic person #" + PersonFocus.Life.Person : "One simulated person";
            string who = ready && PersonFocus.Life != null && !string.IsNullOrEmpty(PersonFocus.Life.Why) ? name + ", " + PersonFocus.Life.Why : name;
            switch (id)
            {
                case "atom":
                    Vector3 mind = ready ? PersonFocus.Mind : place + Vector3.up * PersonFocus.HeadHigh * .6f;
                    ViewPreset atom = Make(id, "One person, up close", who + ": the wants that pull their spending, the fears that push it, and where their income comes from.",
                        KeyCode.None, mind, 150, 12, 24);
                    // upright the card or the bar takes the lower third: the head stands higher
                    atom.PortraitTarget = EconomyStage.Land().World(mind + Vector3.down * 2);
                    return atom;
                case "dilemma":
                    return Make(id, "Cooperate or cheat?", name + ": each round both sides choose, blue to cooperate, red to cheat.",
                        KeyCode.None, (ready ? PersonFocus.Arena : place + new Vector3(-12, 5.5f, -5)) + Vector3.up * 2.4f, 155, 24, 27);
                default:
                    ViewPreset ladder = Make("ladder", "The economic ladder", who + ", year by year: the higher their household's income, the higher they stand on the hill that pays them.",
                        KeyCode.None, ready ? PersonFocus.LadderCenter : new Vector3(60, 12, crest - 30), PersonFocus.LadderYaw, PersonFocus.LadderPitch,
                        ready ? PersonFocus.LadderDistance : 90);
                    if (ready)
                    {
                        ladder.PortraitWidth = PersonFocus.LadderWidth;
                        // upright the key takes the foot: the life stands higher, clear of it
                        Vector3 up = Quaternion.Euler(PersonFocus.LadderPitch, PersonFocus.LadderYaw, 0) * Vector3.up;
                        ladder.PortraitTarget = EconomyStage.Land().World(PersonFocus.LadderCenter - up * (Mathf.Max(PersonFocus.LadderDistance, PersonFocus.LadderWidth * 2.2f) * .07f));
                    }
                    return ladder;
            }
        }

        /// <summary>The height the money view looks at, and the land units its upright frame holds across
        /// (<see cref="HillMoneyLayer"/> stands its chart by them).</summary>
        public const float MoneyAim = 26, MoneyAcross = 165;

        /// <summary>How high the "you" picture with its words stands on a screen 1080 wide at the view's own distance.</summary>
        const float YouPictureHigh = 640;

        /// <summary>The viewer's own place (keyless "you" view), posed on where <see cref="YouFocus"/> last placed them:
        /// from the future, in front of the crest and a little to the valley side, so the ruler of possible futures stands
        /// beside the viewer on screen and the road of lives (which ends at the crest) stays out of the way.</summary>
        public static ViewPreset You()
        {
            Vector3 place = YouFocus.Ready ? YouFocus.Place : new Vector3(60, 14, HillLandscape.Z(EconomyState.Year) - 6);
            Vector3 target = place + new Vector3(-5, 4, 2);
            ViewPreset you = Make("you", "Where do you stand?", "Enter your household's age, income, savings and work in the panel to see your place among simulated Americans and where your spending goes.",
                KeyCode.None, target, 166, 19, 46);
            // upright the head stands in the middle of the room between the heading and the panel, the view so far back that
            // the head and what stands over and under it fit the room's height
            Vector2 room = UI.YouPanel.Room;
            if (room.y > room.x && Screen.height > 0)
            {
                float tan = Mathf.Tan(CameraRig.FieldOfView * .5f * Mathf.Deg2Rad), aspect = ScreenLayout.Aspect;
                float farther = Mathf.Max(1, YouPictureHigh * Screen.width / 1080f / (room.y - room.x));
                you.PortraitWidth *= farther;
                float distance = Mathf.Max(you.Distance, you.PortraitWidth / (2 * tan * aspect));
                float aim = 1 - (room.x + room.y) / Screen.height;   // the room's middle, in normalized device coordinates
                Quaternion turn = Quaternion.Euler(you.Pitch, 166, 0);
                Vector3 head = place + Vector3.up * 3, right = turn * Vector3.right, up = turn * Vector3.up;
                you.PortraitTarget = EconomyStage.Land().World(head + right * Vector3.Dot(target - head, right) - up * (aim * distance * tan));
            }
            return you;
        }

        /// <summary>The 1972 view's caption: real growth since then and the services tier's share then and now, read off the
        /// industries' value added (industries.json, in 2025 dollars), so then-versus-now is on screen, not left to memory.</summary>
        static string Subtitle1972(int then)
        {
            var data = LandService.Model?.Data;
            if (data != null && ReferenceEquals(data, subtitleData) && then == subtitleYear) return subtitle1972;
            subtitleData = data; subtitleYear = then;
            return subtitle1972 = Growth1972(data, then);
        }

        static Data.EconomyData subtitleData;
        static string subtitle1972;
        static int subtitleYear;

        static string Growth1972(Data.EconomyData data, int then)
        {
            int now = EconomyState.DefaultYear(EconomyState.MaxYear);
            if (then >= now) return "The wave's bright crest at " + then + ", the latest year.";
            double past = data != null ? data.Real(data.ValueAddedTotal(then), then) : 0, present = data != null ? data.Real(data.ValueAddedTotal(now), now) : 0;
            if (past <= 0 || present <= 0) return "The wave's bright crest set back to " + then + ": a smaller economy, before most of today's companies were born.";
            double Services(int year)
            {
                double s = 0;
                foreach (var industry in data.Industries) if (industry.TierId == "services") s += industry.ValueAdded.GrowthAt(year);
                return s / Math.Max(1e-9, data.ValueAddedTotal(year));
            }
            return "The wave's bright crest set back to " + then + ". Since then the economy has become " + LandFacts.Num(present / past, 1) +
                   " times as large after inflation, and services went from " + LandFacts.Percent(Services(then)) + " to " + LandFacts.Percent(Services(now)) + " of it.";
        }

        // ------------------------------------------------------------------ the bar, the help sheet and the legend

        /// <summary>Captions of the HUD's view bar: one to three words, so every view reads at full size (the tooltip has the
        /// full title).</summary>
        static readonly Dictionary<string, string> ShortTitles = new Dictionary<string, string>
        {
            { "overview", "Wave" }, { "section", "Families" }, { "landscape", "Layers" }, { "capture", "Who keeps it" }, { "people", "Class" },
            { "rivers", "Rivers" }, { "mind", "Mind" }, { "society", "Encounters" }, { "foundation", "Bedrock" }, { "companies", "Companies" },
            { "social", "Attention" }, { "roots", "Supply chains" }, { "betrayal", "Betrayal" }, { "y1972", "1972" }, { "strategy", "Firm spending" },
            { "money", "Money & trade" }, { HillRegimeLayer.View, "Other states" }, { "mobility", "Mobility" }, { "atom", "One person" },
            { "dilemma", "Dilemma" }, { "ladder", "Ladder" }, { "you", "You" }, { HillPresentLayer.View, "Industries" },
            { HillAdvantageLayer.View, "Advantage" }, { HillHistoryLayer.View, "History" }, { HillPoliticsLayer.View, "Power" },
        };

        /// <summary>A view's caption in the bar (its title when it has no short one).</summary>
        public static string ShortTitle(ViewPreset preset) =>
            preset == null ? "" : ShortTitles.TryGetValue(preset.Id, out string s) ? s : preset.Title;

        /// <summary>The views grouped for the words at the foot (<see cref="Why.UI.HudPresetBar"/>) and the help sheet, each chapter in the
        /// order a first visit would take them.</summary>
        public static readonly (string chapter, string[] ids)[] Chapters =
        {
            ("The wave", new[] { "overview", "landscape", "foundation", "roots", "y1972", "section" }),
            ("The contest", new[] { HillPresentLayer.View, HillAdvantageLayer.View, HillHistoryLayer.View, HillPoliticsLayer.View, HillRegimeLayer.View }),
            ("Money", new[] { "capture", "rivers", "companies", "strategy", "money", "social" }),
            ("People", new[] { "people", "mobility", "mind", "society", "betrayal" }),
            ("One life", new[] { "atom", "ladder", "dilemma", "you" }),
        };

        /// <summary>
        /// A view's own key for the HUD's legend: its swatches (a color and what it marks there) and one short reading of
        /// its marks. The views of the whole wave share the legend's own key (the hills' hues and grammar); a view that
        /// tells its story with other marks (a flat chart, a mind, a ladder, a flow split by motive) brings its own. Colors
        /// are the palette's (<see cref="EconomyStyle"/>), so a key follows the palette when the layers do.
        /// </summary>
        public sealed class ViewKey
        {
            public readonly (string label, Color color)[] Swatches;
            public readonly string Reading;
            public ViewKey((string, Color)[] swatches, string reading) { Swatches = swatches; Reading = reading; }
        }

        /// <summary>White of the attention cloud's stars and of the regimes' votes; amber of a firm's spending on its suppliers
        /// (the layers' own hues, which the palette does not name yet).</summary>
        public static readonly Color White = new Color(1f, .97f, .92f), Amber = new Color(1f, .80f, .52f);

        /// <summary>The bedrock's key (HillFoundationLayer): how many programme roads are drawn and how much of the money they
        /// carry (none when one household is chosen, whose roads are all drawn).</summary>
        public static ViewKey FoundationKey(int roads, float share) => new ViewKey(
            new (string, Color)[] { ("Taxes", EconomyStyle.Government), ("Pensions and health", EconomyStyle.Fear), ("Schools, police, roads", EconomyStyle.Wages), ("Interest on the debt", EconomyStyle.Capital) },
            (roads > 0 ? "The " + roads + " widest roads out, " + Mathf.RoundToInt(100 * share) + " of 100 dollars. " : "") +
            "Plates on each hill: rules bind it (steel), it shapes them (gold), ≈ judged by Jev, an AI.");

        /// <summary>The key of the view of one firm's money (HillStrategyLayer), which says how much of what it pays its
        /// suppliers the roads carry.</summary>
        public static ViewKey StrategyKey(int suppliers, float share) => new ViewKey(
            new (string, Color)[] { ("Suppliers", Amber), ("Workers", EconomyStyle.Wages), ("Investing so as not to fall behind", EconomyStyle.Fear),
                ("Investing and advertising for new demand", EconomyStyle.Desire), ("Owners", EconomyStyle.Capital), ("Taxes and lobbying", EconomyStyle.Government) },
            "One firm's money in a year; the wider a road, the more dollars" +
            (suppliers > 0 ? "; the " + suppliers + " largest supplying industries, " + Mathf.RoundToInt(100 * share) + " of 100 dollars to suppliers" : "") +
            ". White arrows: which way the money moves it, ≈ judged by Jev, an AI.");

        /// <summary>The key of a view, or null for the views of the whole wave (the legend's own key); the present's carries its
        /// year's area scale (HillPresentLayer).</summary>
        public static ViewKey Key(string id) => id == HillSweepLayer.View && HillSweepLayer.On ? HillSweepLayer.Key :
            id == "foundation" ? HillFoundationLayer.Key : id == HillRegimeLayer.View ? HillRegimeLayer.Key : id == "strategy" ? HillStrategyLayer.Key :
            id == HillPresentLayer.View ? HillPresentLayer.Key : id == HillAdvantageLayer.View ? HillAdvantageLayer.Key : id == HillHistoryLayer.View ? HillHistoryLayer.Key :
            id == HillPoliticsLayer.View ? HillPoliticsLayer.Key : id == "society" || id == "betrayal" ? Encounters() : id == "roots" ? SupplyKey() : id == "companies" ? HillWaveLayer.CompaniesKey : id == "social" ? AttentionKey() :
            id == "mobility" && ScreenLayout.IsPortrait ? LadderUpright : id != null && Keys.TryGetValue(id, out ViewKey k) ? k : null;

        /// <summary>The first year the attention cloud is drawn on the wave: Instagram's, whose follows place its stars (the
        /// cloud's own gate, HillSocialLayer's PlatformYear, is set from it).</summary>
        public const int AttentionFirstYear = 2010;

        /// <summary>Whether the land on screen draws the attention cloud in the views of the whole wave: not in 1972's view, nor
        /// in an earlier year of the slider or the replay, where the legend's key leaves the cloud's swatch out.</summary>
        public static bool AttentionDrawn => (HillLandscapeLayer.Current?.Year ?? EconomyState.Year) >= AttentionFirstYear;

        /// <summary>The key of the encounters' two views, worded again only when the share its roads carry changes.</summary>
        /// <summary>The attention view's key: before the year the companies' towers stand, the view draws no loop of money
        /// and attention, so the key names none.</summary>
        static ViewKey AttentionKey()
        {
            int loop = EconomyState.Year >= LandStyle.TowersFromYear ? 1 : 0;
            if (attention[loop] != null) return attention[loop];
            var swatches = new List<(string, Color)> { ("The most-followed Americans", White), (loop > 0 ? "Money paid · owns a company" : "Owns a company", EconomyStyle.Capital), ("In office", EconomyStyle.Government) };
            if (loop > 0) swatches.Add(("Attention, then spending", EconomyStyle.Desire));
            return attention[loop] = new ViewKey(swatches.ToArray(),
                "A larger stone has more followers (Instagram, TikTok, YouTube and X, 2025), placed by who follows whom on Instagram. White rings and numbers: how many of the 1,139 most-followed accounts follow them." +
                (loop > 0 ? " The loop: companies pay platforms (IAB/PwC), platforms pay creators (IAB 2025), people give attention (eMarketer 2025), then spend. Point at a road for its sum." : ""));
        }
        static readonly ViewKey[] attention = new ViewKey[2];

        static ViewKey Encounters()
        {
            var ties = HillLandscapeLayer.Ties;
            bool one = EconomyState.SelectedPlayer >= 0;
            if (encounters == null || ties != encountersOf || one != encountersOne)
                encounters = new ViewKey(new (string, Color)[] { ("Cooperate", EconomyStyle.Wages), ("Cheat", EconomyStyle.Desire) },
                    "Roads join groups on two hills that keep meeting: the wider, the more often; blue where they cooperate, rose where they cheat, violet where about half the time. " +
                    "The " + (encountersOf = ties).roads + " widest, " + ties.of100 + " of " + ((encountersOne = one) ? "100 of this group's meetings" : "100 meetings") + ". Click a road for its two groups.");
            return encounters;
        }
        static ViewKey encounters; static (int roads, int of100) encountersOf; static bool encountersOne;

        /// <summary>The key of the supply chains: the count, share and year are the drawn roads' own.</summary>
        static ViewKey SupplyKey()
        {
            var of = HillLandscapeLayer.Supplies;
            if (supplyKey == null || of != supplyOf)
                supplyKey = new ViewKey(Array.Empty<(string, Color)>(),
                    "Roads: the " + of.roads + " widest purchases of one industry from another (US accounts, " + of.year + "), " + of.of100 +
                    " of 100 dollars; the wider, the more a year. The light runs from buyer to seller.");
            supplyOf = of;
            return supplyKey;
        }
        static ViewKey supplyKey; static (int roads, int of100, int year) supplyOf;

        /// <summary>The raw materials' stone as the hills show it (HillGround's, lit): brown red, not the palette's pure one.</summary>
        static readonly Color RawStone = new Color(.60f, .27f, .21f);

        static readonly Dictionary<string, ViewKey> Keys = new Dictionary<string, ViewKey>
        {
            [HillMomentsLayer.View] = new ViewKey(new (string, Color)[] { ("Government, the bedrock", EconomyStyle.Government), ("Raw materials", RawStone) },
                "Each ridge is an industry, as wide as its share of what the economy produces; the past runs back. Plates: the government's key moments, in the colour of their kind, as high as Jev (an AI model) judged each touched the industry, 2 to 4 (dim: unsure)."),
            ["y1972"] = new ViewKey(Array.Empty<(string, Color)>(),
                "The land as it stood then, each ridge an industry as wide as its share of what the economy produced. The white outline: the crest of the latest year, for scale."),
            ["section"] = new ViewKey(new (string, Color)[] { ("One simulated American life", EconomyStyle.People) },
                "Each line is a life through time. Where two lines meet, partners join; where a new line starts at a junction, their child is born."),
            ["capture"] = new ViewKey(new (string, Color)[] { ("To owners", EconomyStyle.Capital), ("To wages", EconomyStyle.Wages), ("To taxes", EconomyStyle.Government) },
                "At each market the dollar splits: gold climbs to a ring over the hill as wide as the owners' share, blue runs back to the workers, steel falls into the bedrock as taxes. Small industries go with their layer. A chosen group: rose is what it pays into the rings, gold what comes back."),
            ["people"] = new ViewKey(new (string, Color)[] { ("Climbed", EconomyStyle.Capital), ("Fell", EconomyStyle.Desire) },
                "Height: each group's income rank on the hill that pays it; the top 1% float above. A blue stone: a group of households; gold: one that lives by owning, or the top 1%. Roads: each hill's groups that climbed or fell, from where they stood ten years ago; the wider, the more people (simulated)."),
            ["rivers"] = new ViewKey(new (string, Color)[] { ("Spent toward a want", EconomyStyle.Desire), ("Spent away from a fear", EconomyStyle.Fear) },
                "Each road carries a year of spending from where people live to the market that sells to them; the broader, the more money. Which purchases are driven by fear was judged item by item by an AI model."),
            ["mind"] = new ViewKey(new (string, Color)[] { ("Wants", EconomyStyle.Desire), ("Fears", EconomyStyle.Fear), ("Saved", EconomyStyle.Capital) },
                "Bowls and blades are as large as their share of the motive. Money comes in at the nape."),
            ["money"] = new ViewKey(new (string, Color)[] { ("Central bank rate", EconomyStyle.Capital), ("Mortgage rate", EconomyStyle.Desire), ("Government borrowing rate", EconomyStyle.Fear), ("Tariff on imports", EconomyStyle.Government) },
                "Each line shows percent a year, left to right up to the year shown, starting with the first year of its data (some start later). The strip below: exports above its line, imports below, as shares of GDP on its own scale; hatched, the gap between them, a deficit financed from abroad or a surplus lent abroad. Moving squares are goods, dots the money paid for them."),
            ["mobility"] = new ViewKey(new (string, Color)[] { ("Climbed", EconomyStyle.Capital), ("Fell", EconomyStyle.Desire), ("Stayed", EconomyStyle.Government) },
                LadderReading + "; dashed outlines: the US tax records (the panel switches to every adult)."),
            ["atom"] = new ViewKey(new (string, Color)[] { ("Wants", EconomyStyle.Desire), ("Fears", EconomyStyle.Fear), ("Pay from work", EconomyStyle.Wages), ("Income from owning", EconomyStyle.Capital), ("Help from the state", EconomyStyle.Government) },
                "Rose lines pull toward what the person buys; ice lines push away from threats. A number beside a want or a fear: its parts of 100 of what moves them."),
            ["dilemma"] = new ViewKey(new (string, Color)[] { ("Cooperates", EconomyStyle.Wages), ("Cheats", EconomyStyle.Defect) },
                "In each round both sides choose. The two rings: the groups play the same game. A gold arc shows how often a party cooperates among its own."),
            ["ladder"] = new ViewKey(new (string, Color)[] { ("Living on wages", EconomyStyle.Wages), ("Living on savings and investments", EconomyStyle.Capital), ("Their parents' level", White) },
                "One life, year by year, on a road of plates: higher, more income than others on its hill; broader, more net worth. The thin white rail: the level of their parents. A stone for each event, the five that weigh most named."),
            ["you"] = new ViewKey(new (string, Color)[] { ("Your spending on wants", EconomyStyle.Desire), ("Your spending on fears", EconomyStyle.Fear), ("Income that goes to people ranked above you", EconomyStyle.Capital) },
                "You stand at your income rank on the hill you work in. Gold, up: the share of all wages and owners' income that goes to people ranked above you (the population's, not traced from your purchases). The gold ring under your head is your cushion; one turn is ten years. Beside you: where people like you were ten years later, one step per fifth."),
        };

        const string LadderReading = "Left: a household's income level ten years ago; right: now. Stream width: number of people. Life events go with the moves in the simulation; they are not shown to cause them. The ladder counts simulated adults 25 and older, ranked as the tax records rank people";

        /// <summary>The ladder's key on a tall screen, where a rung's own figures and the records' outlines show while it is
        /// pointed at.</summary>
        static readonly ViewKey LadderUpright = new ViewKey(Keys["mobility"].Swatches,
            LadderReading + ". Point at a rung for its figures and, dashed, the US tax records.");

        /// <summary>The viewer moved: the catalog's "you" view takes the new pose, and the camera follows when it is on screen.</summary>
        public static void RefreshYouView()
        {
            var root = GraphRoot.Instance; var catalog = ViewPresets.All;
            if (catalog == null) return;
            for (int i = 0; i < catalog.Count; i++)
            {
                if (catalog[i].Id != "you") continue;
                bool moved = EconomyPresets.CopyPose(You(), catalog[i]);
                var now = root != null ? root.CurrentPreset : null;
                if (moved && now != null && now.Id == "you" && root.Rig != null)
                {
                    if (!ReferenceEquals(now, catalog[i])) EconomyPresets.CopyPose(catalog[i], now);
                    root.Rig.FlyTo(now.Pose(), 1.2f);
                }
            }
        }

        /// <summary>The person moved (a new person or land): the catalog's person views take the new poses in place, and
        /// the camera follows when one of them is on screen.</summary>
        public static void RefreshPersonViews()
        {
            var root = GraphRoot.Instance; var catalog = ViewPresets.All;
            if (catalog == null) return;
            foreach (string id in PersonViews)
                for (int i = 0; i < catalog.Count; i++)
                {
                    if (catalog[i].Id != id) continue;
                    bool moved = EconomyPresets.CopyPose(Person(id), catalog[i]);
                    var now = root != null ? root.CurrentPreset : null;
                    if (moved && now != null && now.Id == id && root.Rig != null)
                    {
                        if (!ReferenceEquals(now, catalog[i])) EconomyPresets.CopyPose(catalog[i], now);
                        root.Rig.FlyTo(now.Pose(), 1.6f);
                    }
                }
        }
    }
}
