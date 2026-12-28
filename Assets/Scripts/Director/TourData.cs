using System;
using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;

namespace Why.Director
{
    /// <summary>One narrated stop of the guided tour (a step of Data/tour.json, see Docs/DATA.md).</summary>
    public sealed class TourStep
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("title")] public string Title;
        [JsonProperty("text")] public string Text;

        /// <summary>Id of the view preset (<see cref="ViewPresets"/>) the graph is re-scaled to.</summary>
        [JsonProperty("focus")] public string Focus;

        /// <summary>Above 0: the camera comes this close (the share of the view's own distance it keeps) and centres on
        /// <see cref="CloseOnKey"/> (the anchor when empty), for a stop about something too small to see in the whole view.
        /// <see cref="CloseOnKey"/> alone only centres on it.</summary>
        [JsonProperty("closer")] public float Closer;

        [JsonProperty("closeOn")] public string CloseOnKey;

        /// <summary>The stop's own turn of the camera, where the view's does not show what is said; absent: the view's.
        /// Degrees about the upright (0 looks north) and down from level, and how far off the camera stands, as the view
        /// counts it on a wide screen (a tall one stands as much farther as the view itself does).</summary>
        [JsonProperty("yaw")] public float? Yaw;

        [JsonProperty("pitch")] public float? Pitch;
        [JsonProperty("distance")] public float? Distance;

        /// <summary>Highlighted anchors that glow without their small ring: it would mark an empty place.</summary>
        [JsonProperty("unringed")] public List<string> Unringed;

        /// <summary>Anchor keys whose names alone stand while the stop plays (a stop whose picture is too crowded to read);
        /// absent: every name the view has.</summary>
        [JsonProperty("names")] public List<string> Names;

        /// <summary>Anchor keys whose names step aside for this stop.</summary>
        [JsonProperty("hide")] public List<string> Hide;

        /// <summary>What a tall screen needs differently (<see cref="TourTall"/>); null: nothing.</summary>
        [JsonProperty("tall")] public TourTall Tall;

        /// <summary>"top": on a wide screen the arrow leaves the card's upper edge and bends over what lies between.</summary>
        [JsonProperty("arrow")] public string Arrow;

        /// <summary>Anchor key ("kind:id") the attention arrow points at.</summary>
        [JsonProperty("anchor")] public string AnchorKey;

        /// <summary>Further anchor keys whose geometry glows during the step.</summary>
        [JsonProperty("highlight")] public List<string> HighlightKeys = new List<string>();

        /// <summary>Minimum seconds on screen during autoplay (reading time may extend it).</summary>
        [JsonProperty("hold")] public float Hold;

        /// <summary>A scripted effect the stop plays instead of a camera flight: "genesis" (the Big Bang's flash and the
        /// graph growing from it, <see cref="Genesis"/>).</summary>
        [JsonProperty("effect")] public string Effect;

        /// <summary>
        /// The card's own key: a few swatches of what the view draws. During the tour the view's subtitle steps aside,
        /// so without these the global legend is the only key on screen.
        /// </summary>
        [JsonProperty("key")] public List<TourSwatch> Key = new List<TourSwatch>();

        /// <summary>One sentence under the swatches: how to read the view (what height, width or position mean).</summary>
        [JsonProperty("reading")] public string Reading;

        /// <summary>The card's footnote, in three kinds of evidence the narration keeps apart: what is measured, what Jev
        /// (an AI model) judged, and what the drawing assumes. Empty parts are left out.</summary>
        [JsonProperty("measured")] public string Measured;

        [JsonProperty("judged")] public string Judged;
        [JsonProperty("assumed")] public string Assumed;

        /// <summary>What the arrow's caption calls the anchor instead of its own name.</summary>
        [JsonProperty("caption")] public string Caption;

        /// <summary>
        /// The screen side the card prefers ("left", "right", or either with "top" or "bottom"): views whose subject sits
        /// where the card would otherwise land (<see cref="PanelPlacement.Preferred"/>). Empty: away from the anchor.
        /// </summary>
        [JsonProperty("side")] public string Side;

        /// <summary>The stop waits for the viewer instead of moving on (it asks them to do something).</summary>
        [JsonProperty("wait")] public bool Wait;

        /// <summary>States of the stop's view shown in turn as the narration reaches them (<see cref="ViewVariants"/>).</summary>
        [JsonProperty("cues")] public List<TourCue> Cues = new List<TourCue>();

        /// <summary>
        /// Picture cards shown beside the narration while the stop plays (ids of Data/pictures/index.json, whose images are
        /// Data/pictures/&lt;id&gt;.jpg or .png; at most three show, <see cref="UI.TourPictures"/>), in the order they are named.
        /// </summary>
        [JsonProperty("pictures")] public List<string> Pictures = new List<string>();
    }

    /// <summary>A stop on a tall screen: the camera's distance as a multiple of what it would be, the picture moved right and
    /// down by shares of the screen, and the widest a picture card may be (canvas units of the 500-wide canvas; 0: no
    /// pictures).</summary>
    public sealed class TourTall
    {
        [JsonProperty("distance")] public float Distance = 1;
        [JsonProperty("right")] public float Right;
        [JsonProperty("down")] public float Down;
        [JsonProperty("picture")] public float? Picture;

        /// <summary>The pictures stand at the screen's top, in the title's place: the tour shows no title there.</summary>
        [JsonProperty("high")] public bool High;
    }

    /// <summary>A swatch of a stop's key: a color ("gold", "rose" ... or "#RRGGBB") and what it marks.</summary>
    public sealed class TourSwatch
    {
        [JsonProperty("color")] public string Hue;
        [JsonProperty("label")] public string Label;

        /// <summary>
        /// The economy's hues by name: the palette's (<see cref="Economy.EconomyStyle"/>), which the HUD's legend draws its
        /// swatches in, so a card's key and the legend beside it through the tour show the same mark in the same tone and
        /// follow the palette together. Two marks the palette does not name keep their own: grey, the stone grey of rules
        /// (the bedrock's regulation strands, HillFoundationLayer), and wake, the darker steel blue of the wave's yearly
        /// ribs, which would otherwise share a swatch with the legend's "Government".
        /// </summary>
        static readonly Dictionary<string, Color> Named = new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase)
        {
            ["gold"] = Economy.EconomyStyle.Capital, ["rose"] = Economy.EconomyStyle.Desire, ["ice"] = Economy.EconomyStyle.Fear,
            ["blue"] = Economy.EconomyStyle.Wages, ["steel"] = Economy.EconomyStyle.Government, ["white"] = Economy.HillPresets.White,
            ["grey"] = new Color(.80f, .78f, .74f), ["wake"] = new Color(.46f, .58f, .72f), ["red"] = GraphStyle.Matter,
            ["green"] = GraphStyle.Life, ["humans"] = GraphStyle.Humans
        };

        public Color Resolve()
        {
            if (!string.IsNullOrEmpty(Hue) && Named.TryGetValue(Hue.Trim(), out Color c)) return c;
            return ColorUtility.TryParseHtmlString(Hue ?? "", out c) ? c : GraphStyle.Text;
        }
    }

    /// <summary>A moment within a stop: from <see cref="At"/> seconds on, the view shows its state <see cref="Show"/>.</summary>
    public sealed class TourCue
    {
        [JsonProperty("at")] public float At;

        /// <summary>The state's name, as the view registers it with <see cref="ViewVariants"/> (e.g. "se" for Sweden).</summary>
        [JsonProperty("show")] public string Show;
    }

    /// <summary>The narrated guide through the whole graph: a title and an ordered list of steps.</summary>
    public sealed class TourScript
    {
        /// <summary>Resources path of a local tour draft for the current scene (without extension; ignored by Git).</summary>
        public static string ResourcePath => GraphScene.IsEconomy ? "Data/economy/tour" : "Data/tour";

        /// <summary>A story's walkthrough played instead of the scene's own (the history stories, Docs/hills-design/HISTORY.md:
        /// a Resources path such as "Data/Walkthrough/story_ai_tour"), or null for the scene's tour.</summary>
        public static string Story;

        /// <summary>Resources path of the narrated walkthrough tracked with the project (without extension).</summary>
        public static string WalkthroughPath => Story ?? (GraphScene.IsEconomy ? "Data/Walkthrough/economy_tour" : "Data/Walkthrough/tour");

        [JsonProperty("title")] public string Title;
        [JsonProperty("steps")] public List<TourStep> Steps = new List<TourStep>();

        /// <summary>A story's own words for its title card and end card (null: the scene's tour's own).</summary>
        [JsonProperty("intro")] public string Intro;
        [JsonProperty("end")] public string End;

        /// <summary>
        /// Loads the tour (main thread): a local draft (<see cref="ResourcePath"/>) when there is one, otherwise the
        /// narrated walkthrough (<see cref="WalkthroughPath"/>, whose clips are Resources/Audio/Tour and EconomyTour),
        /// otherwise <see cref="BuiltIn"/>, so the director always has something to narrate. The economy wave skips
        /// the draft path, which still holds the retired bowl's tour on older checkouts.
        /// </summary>
        public static TourScript Load()
        {
            bool hills = GraphScene.IsEconomy && Economy.EconomyLayouts.UseHills;
            if (Story == null && !hills && TryLoad(ResourcePath, out TourScript draft)) return draft;
            if (TryLoad(WalkthroughPath, out TourScript walkthrough)) return walkthrough;
            Debug.LogWarning($"[Why] director: no tour at '{WalkthroughPath}', using the built-in tour");
            return hills ? HillsBuiltIn() : BuiltIn();
        }

        static bool TryLoad(string path, out TourScript script)
        {
            script = null;
            TextAsset asset = Resources.Load<TextAsset>(path);
            if (asset == null) return false;

            string json = asset.text;
            Resources.UnloadAsset(asset);
            JsonSerializerSettings settings = new JsonSerializerSettings
            {
                // a value of the wrong type (e.g. "hold": null) skips that member instead of discarding the
                // whole tour; malformed JSON syntax still falls through to the next source
                Error = (sender, args) =>
                {
                    if (args.ErrorContext.Error is JsonReaderException) return;
                    Debug.LogWarning($"[Why] director: '{path}' at {args.ErrorContext.Path}: " +
                                     args.ErrorContext.Error.Message);
                    args.ErrorContext.Handled = true;
                }
            };

            try
            {
                script = JsonConvert.DeserializeObject<TourScript>(json.TrimStart('\uFEFF'), settings);
                if (script != null && Normalize(script)) return true;
                Debug.LogWarning($"[Why] director: '{path}' has no steps");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Why] director: could not parse '{path}' ({e.Message})");
            }

            script = null;
            return false;
        }

        /// <summary>Drops empty steps and replaces missing strings; false if nothing is left.</summary>
        static bool Normalize(TourScript script)
        {
            if (script.Steps == null) return false;
            script.Steps.RemoveAll(s => s == null);
            for (int i = 0; i < script.Steps.Count; i++)
            {
                TourStep s = script.Steps[i];
                s.Id = string.IsNullOrEmpty(s.Id) ? "step" + (i + 1) : s.Id;
                s.Title = s.Title ?? "";
                s.Text = s.Text ?? "";
                s.Focus = s.Focus?.Trim();
                s.HighlightKeys = s.HighlightKeys ?? new List<string>();
                s.HighlightKeys.RemoveAll(string.IsNullOrWhiteSpace);
                s.Key = s.Key ?? new List<TourSwatch>();
                s.Key.RemoveAll(k => k == null || string.IsNullOrWhiteSpace(k.Label));
                s.Cues = s.Cues ?? new List<TourCue>();
                s.Cues.RemoveAll(c => c == null || string.IsNullOrWhiteSpace(c.Show));
                s.Cues.Sort((a, b) => a.At.CompareTo(b.At));
                s.Pictures = s.Pictures ?? new List<string>();
                s.Pictures.RemoveAll(string.IsNullOrWhiteSpace);
                for (int p = 0; p < s.Pictures.Count; p++) s.Pictures[p] = s.Pictures[p].Trim();
            }

            script.Title = string.IsNullOrWhiteSpace(script.Title) ? "Why: from the Big Bang to this moment" : script.Title;
            return script.Steps.Count > 0;
        }

        /// <summary>
        /// The economy scene's short tour, used when Data/economy/tour.json is unavailable: steps 1, 3, 5, 7 and 9 of the
        /// full tour (the road, the land, capture, the rivers, the society; numbers that need the log are left out).
        /// </summary>
        static TourScript EconomyBuiltIn()
        {
            return new TourScript
            {
                Title = "The economy: one year opened into a land",
                Steps = new List<TourStep>
                {
                    Step("road", "overview", "smv:us", 12, "The road of time",
                        "Time runs along the road: lines of 100,000 people above the wall of 25 industries. At the road's " +
                        "end, one year opens into a land."),
                    Step("land", "landscape", "land:tier:services", 12, "Where value is created",
                        "The cut lies back and curls into a bowl: government is the floor, tech the highest terrace, the " +
                        "people on the rim. Each industry's area is the value it adds."),
                    Step("capture", "capture", "land:tower:NVDA", 12, "Where value is captured",
                        "Gold is what owners keep. Payouts rise into the crown and fall on those who own. The towers are " +
                        "the most valuable companies."),
                    Step("rivers", "rivers", "land:river:jeopardy", 12, "Where the money goes",
                        "Spending runs down into the industries that are paid. Ice is money spent away from fear, rose is " +
                        "money spent toward desire, glitter is fantasy."),
                    Step("society", "society", "land:coalition:1", 12, "How people organize",
                        "Tit for tat: strangers open warily; forgiveness lets cooperation climb. Coalitions form along " +
                        "the land, not along party."),
                }
            };
        }

        static TourScript HillsBuiltIn()
        {
            return new TourScript { Title="The economy wave", Steps=new List<TourStep>{
                Step("hills_wave","overview",null,12,"A wave moving into the future","The road of lives ends at the present, and its cross-section opens into the economy: a wave whose crest is now. Each rib behind it is one year's economy, widening as real output grows."),
                Step("hills_land","landscape",null,12,"Layers standing on layers","Raw materials, manufacturing and infrastructure, services and tech stand on one another, on a government bedrock. Each industry's band is its share of value added; the tiers' heights are a model of dependence, not measured influence."),
                Step("hills_companies","companies",null,12,"Companies live and die","Like people, companies are born, rise and end. Height is market value; failed firms fall to the ground, bought ones merge into their buyer, survivors reach the crest. Color is how Jev judged each company sells: need, manufactured want or fear. Values are approximate."),
                Step("hills_people","people",null,12,"Class is altitude","Each group lives on the slope of the industry that pays it, from the valley side up to the owners under the summit; the top 1% float above every hill. Each marker stands for a group of people."),
                Step("hills_owners","capture",null,12,"Who keeps the money","Every household dollar splits at a market: wages flow back down, taxes to the bedrock, and the owners' surplus climbs to the gold halos and on to whoever holds the claims."),
                Step("hills_rivers","rivers",null,12,"Rivers of desire and fear","Spending runs from the people to each market as rose and ice rivers. Saving leaves over the crest as capital for the future; debt arrives from the future as spending drawn from income not yet earned."),
                Step("hills_mind","mind",null,12,"The decision program","Desire and fear interact with memory and deliberation. Step year runs an illustrative counterfactual for every player. Psychological weights and allowances are assumptions, separate from measured accounts."),
                Step("hills_games","society",null,12,"Repeated encounters","Run the season controls to explore cooperation, retaliation and forgiveness between groups. These are model experiments, not forecasts of a population's behavior.")
            }};
        }

        /// <summary>A short tour through the main stops, used when Data/tour.json is unavailable.</summary>
        public static TourScript BuiltIn()
        {
            if (GraphScene.IsEconomy) return EconomyBuiltIn();
            return new TourScript
            {
                Title = "Why: from the Big Bang to this moment",
                Steps = new List<TourStep>
                {
                    Step("welcome", "overview", "now", 10, "Why are you here, right now?",
                        "This path is one chain of causes. It starts with the Big Bang at 6 o'clock, runs clockwise " +
                        "through deep time and ends at this exact moment. Red is matter, green is life, blue is " +
                        "humans; the closer to the inner track, the more directly it led to you."),
                    Step("big_bang", "cosmos", "epoch:big_bang", 12, "Everything from almost nothing",
                        "13.8 billion years ago space itself expanded from a hot, dense state. Every atom in your " +
                        "body was made in the minutes and the billions of years that followed.",
                        "matter:universe"),
                    Step("earth", "earth", "matter:earth", 12, "A rocky planet in the right place",
                        "Out of a collapsing cloud of gas and dust came the Sun and, 4.5 billion years ago, the " +
                        "Earth: close enough to its star for liquid water, far enough not to boil it away.",
                        "matter:sun"),
                    Step("life", "life", "lifeevent:earliest_life", 12, "Matter that copies itself",
                        "Within a few hundred million years, chemistry in the oceans crossed a threshold: " +
                        "molecules that make copies of themselves. Every living thing descends from them.",
                        "clade:life"),
                    Step("sapiens", "hominins", "lifeevent:homo_sapiens", 12, "Our lineage rises",
                        "Of all the branches of the tree of life, one line of apes learned to shape stone, tame " +
                        "fire and talk. 300,000 years ago Homo sapiens rises out of the green layer into the blue.",
                        "clade:hominidae"),
                    Step("civilizations", "civilizations", "civ:egyptians", 12, "Civilizations",
                        "At 3 o'clock the clock becomes a road. The blue streams are civilizations, their width " +
                        "their relative power; peoples closest to our own story run on the inside.",
                        "civ:chinese"),
                    Step("lifelines", "smv", "smv:us", 12, "Individual lives",
                        "Up close, the human layer resolves into lifelines, men and women, rising and falling " +
                        "with their social market value. Each line stands for many people."),
                    Step("now", "present", "now", 10, "This moment",
                        "Every line arrives here. Everything you have seen, from the first particles to the last " +
                        "generation, is part of the reason this moment exists."),
                }
            };
        }

        static TourStep Step(string id, string focus, string anchor, float hold, string title, string text,
            params string[] highlight)
        {
            return new TourStep
            {
                Id = id, Focus = focus, AnchorKey = anchor, Hold = hold, Title = title, Text = text,
                HighlightKeys = new List<string>(highlight)
            };
        }
    }

    /// <summary>A tour step with its preset and anchors resolved against the loaded graph.</summary>
    public sealed class ResolvedStep
    {
        public TourStep Step;

        /// <summary>The view to re-scale to; null keeps the current view.</summary>
        public ViewPreset Preset;

        /// <summary>What the attention arrow points at; null shows the text without an arrow.</summary>
        public Anchor Target;

        /// <summary>Resolved highlight anchors (the arrow target is not repeated).</summary>
        public readonly List<Anchor> Highlights = new List<Anchor>();

        /// <summary>Autoplay duration: max(hold, reading time, narration clip + pause).</summary>
        public float Duration;

        /// <summary>The recorded narration for this stop (Resources/Audio/Tour), or null when none exists.</summary>
        public AudioClip Narration;

        /// <summary>Reading time for autoplay: seconds per character plus a pause.</summary>
        public const float SecondsPerCharacter = 0.06f;

        public const float ReadingPause = 2f;

        /// <summary>
        /// Distance from a lens window's center (fraction of its half length) beyond which an anchor is
        /// refitted: the window edge, where the lens starts fading. Presets may deliberately put anchors near
        /// their edge (the cosmos view packs the early universe against the Big Bang), and those stay as they are.
        /// </summary>
        const double FitThreshold = 1.0;

        /// <summary>Where a widened window puts the anchor (fraction of its half length from the center).</summary>
        const double FitTarget = 0.85;

        /// <summary>
        /// Resolves every step of a script. Call after the graph is loaded (anchors are registered while
        /// layers build); logs one warning per step with unresolved keys and counts them. Lens presets whose
        /// window does not contain the step's anchor are widened (see <see cref="FitToAnchor"/>).
        /// </summary>
        public static List<ResolvedStep> ResolveAll(TourScript script, out int unresolved)
        {
            List<ResolvedStep> result = new List<ResolvedStep>(script.Steps.Count);
            List<string> problems = new List<string>();
            List<string> widened = new List<string>();
            unresolved = 0;
            foreach (TourStep step in script.Steps)
            {
                problems.Clear();
                // the card's sentence on how to read the view is read with its text
                int characters = step.Text.Length + (step.Reading?.Length ?? 0);
                ResolvedStep r = new ResolvedStep
                {
                    Step = step,
                    Duration = Mathf.Max(step.Hold, SecondsPerCharacter * characters + ReadingPause)
                };

                if (!string.IsNullOrWhiteSpace(step.Focus))
                {
                    r.Preset = FindPreset(step.Focus);
                    if (r.Preset == null) problems.Add($"focus '{step.Focus}'");
                }

                if (!string.IsNullOrWhiteSpace(step.AnchorKey) && !Anchors.TryGet(step.AnchorKey, out r.Target))
                {
                    problems.Add($"anchor '{step.AnchorKey}'");
                }

                foreach (string key in step.HighlightKeys)
                {
                    if (!Anchors.TryGet(key, out Anchor a))
                    {
                        problems.Add($"highlight '{key}'");
                        continue;
                    }

                    if (r.Target != null && a.Key == r.Target.Key) continue;
                    r.Highlights.Add(a);
                }

                ViewPreset fitted = FitToAnchor(r.Preset, r.Target);
                if (fitted != r.Preset)
                {
                    widened.Add($"{step.Id} ({step.Focus}: {DeepTime.FormatShort(fitted.YaOld, DeepTime.NowYear)} to " +
                                $"{DeepTime.FormatShort(fitted.YaNew, DeepTime.NowYear)})");
                    r.Preset = fitted;
                }

                if (problems.Count > 0)
                {
                    unresolved += problems.Count;
                    Debug.LogWarning($"[Why] tour step '{step.Id}': unresolved {string.Join(", ", problems)}");
                }

                result.Add(r);
            }

            if (widened.Count > 0)
            {
                Debug.Log($"[Why] director: widened the time window of {widened.Count} steps whose anchor lies " +
                          $"outside their view: {string.Join(", ", widened)}");
            }

            return result;
        }

        /// <summary>
        /// Lens presets fade everything outside their time window, so an arrow at an anchor beyond it would
        /// point at nothing and the camera would drift off the window. Returns a copy of the preset whose
        /// window is extended (in lens time, on the anchor's side only) until the anchor sits well inside it,
        /// or the preset itself when it is polar, already contains the anchor, or there is nothing to fit.
        /// </summary>
        public static ViewPreset FitToAnchor(ViewPreset preset, Anchor anchor)
        {
            if (preset == null || anchor == null || preset.Polar) return preset;

            // the lens window in ln(yearsAgo + C), exactly as WarpState.Window lays it out
            double c = Math.Max(preset.LogOffset, 1e-9);
            double lo = Math.Log(Math.Max(preset.YaNew, 0) + c);
            double hi = Math.Log(Math.Max(preset.YaOld, 0) + c);
            if (hi - lo < 1e-9) return preset;
            double x = Math.Log(Math.Max(anchor.YearsAgo, 0) + c);
            double center = 0.5 * (lo + hi), half = 0.5 * (hi - lo);
            if (Math.Abs(x - center) <= FitThreshold * half) return preset;

            // move only the edge on the anchor's side so the anchor lands at FitTarget of the new half length
            double yaOld = preset.YaOld, yaNew = preset.YaNew;
            if (x > center) yaOld = Math.Min(DeepTime.AgeU, Math.Exp((2 * x - (1 - FitTarget) * lo) / (1 + FitTarget)) - c);
            else yaNew = Math.Max(0, Math.Exp((2 * x - (1 - FitTarget) * hi) / (1 + FitTarget)) - c);

            // e.g. "now" on the present edge of a window that already ends now
            if (yaOld <= preset.YaOld && yaNew >= preset.YaNew) return preset;

            ViewPreset fitted = Copy(preset);
            fitted.YaOld = Math.Max(yaOld, preset.YaOld);
            fitted.YaNew = Math.Min(yaNew, preset.YaNew);
            return fitted;
        }

        /// <summary>
        /// A field-by-field copy of a preset (by reflection, so fields added to ViewPreset later carry over).
        /// It keeps the id, so the HUD and the layers treat it as the original view.
        /// </summary>
        static ViewPreset Copy(ViewPreset source)
        {
            ViewPreset copy = new ViewPreset();
            foreach (FieldInfo f in typeof(ViewPreset).GetFields(BindingFlags.Instance | BindingFlags.Public |
                                                                 BindingFlags.NonPublic))
            {
                f.SetValue(copy, f.GetValue(source));
            }

            return copy;
        }

        /// <summary>The preset with this id, or null (ViewPresets.Get silently falls back to the overview).</summary>
        public static ViewPreset FindPreset(string id)
        {
            foreach (ViewPreset p in ViewPresets.All)
            {
                if (p.Id == id) return p;
            }

            return null;
        }
    }
}
