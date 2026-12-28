using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Why.Personal
{
    /// <summary>
    /// Standardized offline Personal Life-Story Profile (schema v1.0) for <c>Assets/Scenes/Personal.unity</c>.
    /// <para>
    /// PRIVACY &amp; GIT ISOLATION: Private user profiles are NEVER stored inside <c>Assets/Resources/</c> or tracked in Git.
    /// <see cref="LoadActive"/> checks offline local locations first:
    /// <list type="number">
    /// <item>Command-line <c>-personalprofile PATH</c>; where it is given, only that file</item>
    /// <item><c>~/.why-personal/profile.json</c> (outside the repository)</item>
    /// <item><c>&lt;ProjectRoot&gt;/LocalPersonal/profile.json</c> or <c>&lt;AppDir&gt;/LocalPersonal/profile.json</c> (gitignored)</item>
    /// <item>Fallback: fictional tracked <c>Assets/Resources/Data/personal/sample-profile.json</c></item>
    /// </list>
    /// From a folder of your own: <c>python3 Tools/personal/analyze.py --input &lt;folder&gt;</c>. Nothing leaves this computer unless you
    /// add <c>--ask-jev</c>. Or tell your story in the scene's Narrate tab and save it here.
    /// </para>
    /// <para>
    /// What a file does not say stays null, a word empty: no number, date or judgement is filled in for anybody, the app says "not told".
    /// A chapter needs its year; one without is left out.
    /// </para>
    /// </summary>
    public sealed class PersonalProfile
    {
        public const string SampleResourcePath = "Data/personal/sample-profile";
        public const string SchemaVersionCurrent = "1.0";
        static readonly CultureInfo Ci = CultureInfo.InvariantCulture;

        /// <summary>The year the scene calls today: no chapter and no birth lies after it.</summary>
        public const int ThisYear = 2026;

        public string SchemaVersion = SchemaVersionCurrent;
        public string GeneratedAt = "";
        public bool IsSample;
        public string SourcePath = "";
        public string PrivacyNote = "";

        /// <summary>An own file was there and could not be read, and this is shown in its place.</summary>
        public bool Unreadable;

        /// <summary>An own file was looked for and none lay anywhere.</summary>
        public bool NotFound;

        /// <summary>The file it was read from, whole, so that saving loses nothing of it; null for what was typed in the scene.</summary>
        JObject source;

        /// <summary>It was typed in the scene: a saved file holds only that.</summary>
        public bool Typed => source == null;

        /// <summary>Both hold the same life, wherever their files lie; a typed one is no file's.</summary>
        public bool Same(PersonalProfile other) =>
            other == this || other?.source != null && IsSample == other.IsSample && source != null && JToken.DeepEquals(Life(source), Life(other.source));

        /// <summary>What a file tells of a life: not when and by what it was written, nor what stands there empty (a saved copy leaves that out).</summary>
        static JObject Life(JObject source)
        {
            var told = (JObject)source.DeepClone();
            foreach (string of in new[] { "generatedAt", "isSample", "schemaVersion" }) told.Remove(of);
            Prune(told);
            return told;
        }

        public IdentityInfo Identity = new IdentityInfo();
        public FinancialInfo Financial = new FinancialInfo();
        public FameInfo Fame = new FameInfo();
        public MotivesInfo Motives = new MotivesInfo();
        public readonly List<LifeChapter> Timeline = new List<LifeChapter>();
        public readonly List<CalendarYear> Calendar = new List<CalendarYear>();
        public readonly List<EconomicRiver> Rivers = new List<EconomicRiver>();
        public StrategicIntelligence Intelligence = new StrategicIntelligence();
        public JevMetadata Jev = new JevMetadata();

        public sealed class IdentityInfo
        {
            public string DisplayName = "";
            public int? BirthYear, BirthMonth, BirthDay, Age;
            public string Location = "", HomeRegion = "", Bio = "", HealthNotes = "";
            public readonly List<string> Skills = new List<string>();
            public readonly List<string> NetworkAnchors = new List<string>();
        }

        public sealed class FinancialInfo
        {
            public int? Year;
            public double? AnnualIncome, NetWorth, LiquidAssets, Debt, MonthlyTargetBurn, MonthlySocialBudget;
            public string LivingSituation = "", PrimaryIndustry = "";
            public readonly List<string> SecondaryIndustries = new List<string>();
            public float? IncomePercentile, WealthPercentile, FinancialAutonomy, RunwayMonths;
        }

        public sealed class CloudBridge
        {
            public string Handle, Name;
            public int? Degree, SharedNetworkCount;
            public int CloudIndex = -1;
            public double? CloudFollowers;
            public bool Mutual;
        }

        public sealed class SocialTie
        {
            public string Handle, Name;
            public double? Followers;
            public float? TieStrength;
            public bool Verified;
            public int? Dms;
        }

        public sealed class FameInfo
        {
            public string Handle = "", FameTierId = "";
            public double? Followers;
            public int? Following, Mutuals, SecondDegreeReach, Communities, DmThreads, InteractionEvents, CloudOverlapCount;
            public float? FamePercentileInCloud;
            public readonly List<CloudBridge> CloudBridges = new List<CloudBridge>();
            public readonly List<SocialTie> TopTies = new List<SocialTie>();
        }

        public sealed class MotivesInfo
        {
            public float? FearShare, DesireShare, Reason, Agency, Cooperation, AutonomyDesire;
            public string CoreTension = "";
            public readonly List<string> DominantFears = new List<string>();
            public readonly List<string> DominantDesires = new List<string>();

            public bool Told => FearShare.HasValue || DesireShare.HasValue || Reason.HasValue || Agency.HasValue || Cooperation.HasValue ||
                                AutonomyDesire.HasValue || CoreTension.Length > 0 || DominantFears.Count > 0 || DominantDesires.Count > 0;
        }

        public sealed class LifeChapter
        {
            public int Year;
            public int? EndYear;
            public string Title = "", Category = "", IndustryId = "", Location = "", Summary = "";
            public float? EconomicLevel, Happiness, Agency, FameSignal;
            public readonly List<string> CausalEffects = new List<string>();
            public string JevCausalRole = "";
            public float? JevRoleConfidence, JevEconomicLeverage, JevFulfillment;

            /// <summary>The last year of it, as far as is told. A method, so that no saved file holds it.</summary>
            public int Last() => EndYear ?? Year;
        }

        public sealed class CalendarYear
        {
            public int Year;
            public int? EventCount;
            public float? TravelIntensity;
            public readonly List<string> TopThemes = new List<string>();
            public readonly List<string> TopLocations = new List<string>();
        }

        public sealed class EconomicRiver
        {
            public string Id = "", Name = "", IndustryId = "", ChannelId = "", Stage = "", Why = "";
            public double? MonthlyPotentialLow, MonthlyPotentialHigh, CapitalRequired;
            public int? TimeToCashMonths;
            public float? AutonomyFit;
            public string JevVerdict = "";
            public float? JevConfidence, JevCashViability, JevParetoUpside, JevAutonomyFit, JevCompositeScore;

            /// <summary>The file holds something Jev said of it.</summary>
            public bool Judged() => JevVerdict.Length > 0 || Scored();

            /// <summary>The file holds a score of Jev's for it: a verdict alone is none.</summary>
            public bool Scored() => JevCashViability.HasValue || JevParetoUpside.HasValue || JevAutonomyFit.HasValue || JevCompositeScore.HasValue;
        }

        /// <summary>The place of a way among those with a composite score, from 1; 0 for one without: the order of a file is no rank.</summary>
        public int WayRank(EconomicRiver way)
        {
            if (!(way.JevCompositeScore is float mine)) return 0;
            int rank = 1, at = Rivers.IndexOf(way);
            for (int i = 0; i < Rivers.Count; i++)
            {
                if (Rivers[i].JevCompositeScore is float other && (other > mine || other == mine && i < at)) rank++;
            }

            return rank;
        }

        public sealed class StrategicDecision
        {
            public int? Rank;
            public string Horizon = "", Title = "", Action = "", RiverSiphoned = "", ExpectedMonthlyImpact = "", Tradeoff = "", AvoidPitfall = "";
            public float? ValueCaptureGain, HappinessGain, AutonomyGain, JevPriorityScore, JevPriorityConfidence, JevHappinessAlignment;

            public bool Judged() => JevPriorityScore.HasValue || JevHappinessAlignment.HasValue;
        }

        public sealed class ScenarioPath
        {
            public string Id = "", Name = "", ColorRole = "", Summary = "", KeyDriver = "";
            public float? Probability, EndEconomicLevel, EndHappiness, EndFame;
        }

        public sealed class StrategicIntelligence
        {
            public string Archetype = "", FameVsHappinessNote = "", MacroSummary = "";
            public float? ValueCaptureScore, HappinessScore, ProsperityScore, AutonomyScore;
            public readonly List<StrategicDecision> Decisions = new List<StrategicDecision>();
            public readonly List<ScenarioPath> Scenarios = new List<ScenarioPath>();
        }

        public sealed class JevMetadata
        {
            public bool Used;
            public string Model = "", JudgedAt = "";
            public int? Tokens;
        }

        /// <summary>
        /// This life with a name, a birth year and its chapters as a transcript alone would give them, and nothing else: for pictures of
        /// what is said where little is told. Only of the made-up person; an own file is given back as it is.
        /// </summary>
        public PersonalProfile Bare()
        {
            if (!IsSample) return this;
            var p = new PersonalProfile { IsSample = true, SourcePath = SourcePath };
            p.Identity.DisplayName = Identity.DisplayName;
            p.Identity.BirthYear = Identity.BirthYear;
            foreach (LifeChapter c in Timeline)
                p.Timeline.Add(new LifeChapter { Year = c.Year, EndYear = c.EndYear, Title = c.Title, Category = c.Category, Summary = c.Summary });
            return p;
        }

        // ------------------------------------------------------------------ Offline resolution & IO

        /// <summary>The words of a command line that save what is on the screen.</summary>
        static readonly string[] picturing = { "-screenshots", "-frshots", "-lifeshots", "-iconshot", "-smokeclip", "-smokegenesis" };

        /// <summary>
        /// This run takes pictures: then nobody's own file is read, wherever it lies and whatever the command line names, and the made-up
        /// person is shown. The one place that decides it; every reader of an own file asks here first.
        /// </summary>
        public static bool Pictured { get; } = Array.Exists(Environment.GetCommandLineArgs(), a => Array.IndexOf(picturing, a) >= 0);

        /// <summary>Default offline profile path outside Git (<c>~/.why-personal/profile.json</c>).</summary>
        public static string DefaultOfflinePath()
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(home)) home = Application.persistentDataPath;
            return Path.Combine(home, ".why-personal", "profile.json");
        }

        const string ProfileWord = "-personalprofile";

        /// <summary>
        /// Where an own file of this name may lie, in the order they are tried (all outside Git or gitignored); none while pictures are
        /// taken. Main thread: Unity names its folders only there.
        /// </summary>
        public static string[] LocalCandidatePaths(string file = "profile.json", string word = ProfileWord)
        {
            if (Pictured) return Array.Empty<string>();
            string[] args = Environment.GetCommandLineArgs();
            int idx = Array.IndexOf(args, word);
            // a file that was named is the only one: another life never opens in its place
            if (idx >= 0 && idx + 1 < args.Length && !string.IsNullOrWhiteSpace(args[idx + 1])) return new[] { args[idx + 1] };
            // nor do the years ahead of whoever lives here stand beside a life that was named
            if (word != ProfileWord && Array.IndexOf(args, ProfileWord) >= 0) return Array.Empty<string>();
            return new[]
            {
                Path.Combine(Path.GetDirectoryName(DefaultOfflinePath()) ?? "", file),
                Path.GetFullPath(Path.Combine(Application.dataPath, "..", "LocalPersonal", file)),
                Path.Combine(Application.persistentDataPath, "why-personal", file),
            };
        }

        /// <summary>The first own profile that can be read, or the made-up one (<paramref name="sample"/>, the text of its file). Any thread.</summary>
        public static PersonalProfile LoadActive(string[] paths, string sample)
        {
            bool unreadable = false;
            foreach (string path in paths)
            {
                if (!File.Exists(path)) continue;
                PersonalProfile own = TryLoadFile(path);
                if (own != null) return own;
                unreadable = true;
            }

            PersonalProfile p = Parse(sample) ?? new PersonalProfile();
            // a single path is one that was named: that nothing lies there is said as plainly as that it cannot be read
            p.Unreadable = unreadable || paths.Length == 1;
            p.NotFound = !p.Unreadable && paths.Length > 0;
            p.IsSample = true;
            p.SourcePath = "Resources/" + SampleResourcePath + " (fictional sample)";
            return p;
        }

        /// <summary>Loads the active offline profile if present (unless <paramref name="forceSample"/> is true), else falls back to the fictional sample.</summary>
        public static PersonalProfile LoadActive(bool forceSample = false, string customPath = null)
        {
            if (!forceSample)
            {
                if (!string.IsNullOrWhiteSpace(customPath) && File.Exists(customPath))
                {
                    PersonalProfile p = TryLoadFile(customPath);
                    if (p != null) return p;
                }
                foreach (string path in LocalCandidatePaths())
                {
                    if (File.Exists(path))
                    {
                        PersonalProfile p = TryLoadFile(path);
                        if (p != null) return p;
                    }
                }
            }

            TextAsset sample = Resources.Load<TextAsset>(SampleResourcePath);
            if (sample != null)
            {
                PersonalProfile p = Parse(sample.text);
                if (p != null)
                {
                    p.IsSample = true;
                    p.NotFound = !forceSample && !Pictured;
                    p.SourcePath = "Resources/" + SampleResourcePath + " (fictional sample)";
                    return p;
                }
            }
            return new PersonalProfile { IsSample = true, SourcePath = "built-in empty" };
        }

        public static PersonalProfile TryLoadFile(string path)
        {
            if (Pictured) return null;
            try
            {
                string json = File.ReadAllText(path);
                PersonalProfile p = Parse(json);
                if (p != null)
                {
                    p.SourcePath = path;
                    // an own file is an own life, whatever it says of itself: its name goes into no log and it is never called made up
                    p.IsSample = false;
                }

                return p;
            }
            catch (Exception e)
            {
                // neither the path nor what stands in the file goes into a log
                Debug.LogWarning("[Why] an own profile could not be read: " + e.GetType().Name);
                return null;
            }
        }

        public static PersonalProfile Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            JObject root;
            // dates stay the words the file has, so that saving writes them as they were
            using (var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None })
            {
                root = JObject.Load(reader);
                while (reader.Read())
                {
                }
            }

            var p = new PersonalProfile
            {
                source = root,
                SchemaVersion = (string)root["schemaVersion"] ?? SchemaVersionCurrent,
                GeneratedAt = Str(root["generatedAt"]),
                IsSample = (bool?)root["isSample"] ?? false,
                PrivacyNote = Str(root["privacyNote"]),
            };

            if (root["identity"] is JObject id)
            {
                p.Identity.DisplayName = Str(id["displayName"]);
                p.Identity.BirthYear = Int(id["birthYear"]);
                p.Identity.BirthMonth = Int(id["birthMonth"]);
                p.Identity.BirthDay = Int(id["birthDay"]);
                p.Identity.Age = Int(id["age"]);
                p.Identity.Location = Str(id["location"]);
                p.Identity.HomeRegion = Str(id["homeRegion"]);
                p.Identity.Bio = Str(id["bio"]);
                p.Identity.HealthNotes = Str(id["healthNotes"]);
                ReadStrings(id["skills"], p.Identity.Skills);
                ReadStrings(id["networkAnchors"], p.Identity.NetworkAnchors);
            }

            if (root["financialState"] is JObject fin)
            {
                p.Financial.Year = Int(fin["year"]);
                p.Financial.AnnualIncome = Dbl(fin["annualIncome"]);
                p.Financial.NetWorth = Dbl(fin["netWorth"]);
                p.Financial.LiquidAssets = Dbl(fin["liquidAssets"]);
                p.Financial.Debt = Dbl(fin["debt"]);
                p.Financial.MonthlyTargetBurn = Dbl(fin["monthlyTargetBurn"]);
                p.Financial.MonthlySocialBudget = Dbl(fin["monthlySocialBudget"]);
                p.Financial.LivingSituation = Str(fin["livingSituation"]);
                p.Financial.PrimaryIndustry = Str(fin["primaryIndustry"]);
                ReadStrings(fin["secondaryIndustries"], p.Financial.SecondaryIndustries);
                p.Financial.IncomePercentile = Flt(fin["incomePercentile"]);
                p.Financial.WealthPercentile = Flt(fin["wealthPercentile"]);
                p.Financial.FinancialAutonomy = Flt(fin["financialAutonomy"]);
                p.Financial.RunwayMonths = Flt(fin["runwayMonths"]);
            }

            if (root["fameProfile"] is JObject fam)
            {
                p.Fame.Handle = Str(fam["handle"]);
                p.Fame.FameTierId = Str(fam["fameTierId"]);
                p.Fame.Followers = Dbl(fam["followers"]);
                p.Fame.Following = Int(fam["following"]);
                p.Fame.Mutuals = Int(fam["mutuals"]);
                p.Fame.SecondDegreeReach = Int(fam["secondDegreeReach"]);
                p.Fame.Communities = Int(fam["communities"]);
                p.Fame.DmThreads = Int(fam["dmThreads"]);
                p.Fame.InteractionEvents = Int(fam["interactionEvents"]);
                p.Fame.CloudOverlapCount = Int(fam["cloudOverlapCount"]);
                p.Fame.FamePercentileInCloud = Flt(fam["famePercentileInCloud"]);
                foreach (JToken b in fam["cloudBridges"] as JArray ?? new JArray())
                {
                    p.Fame.CloudBridges.Add(new CloudBridge
                    {
                        Handle = Str(b["handle"]),
                        Name = Str(b["name"]),
                        Degree = Int(b["degree"]),
                        CloudFollowers = Dbl(b["cloudFollowers"]),
                        SharedNetworkCount = Int(b["sharedNetworkCount"]),
                        Mutual = (bool?)b["mutual"] ?? false,
                        CloudIndex = Int(b["cloudIndex"]) ?? -1,
                    });
                }
                foreach (JToken t in fam["topTies"] as JArray ?? new JArray())
                {
                    p.Fame.TopTies.Add(new SocialTie
                    {
                        Handle = Str(t["handle"]),
                        Name = Str(t["name"]),
                        Followers = Dbl(t["followers"]),
                        TieStrength = Flt(t["tieStrength"]),
                        Verified = (bool?)t["verified"] ?? false,
                        Dms = Int(t["dms"]),
                    });
                }
            }

            if (root["motives"] is JObject mot)
            {
                p.Motives.FearShare = Flt(mot["fearShare"]);
                p.Motives.DesireShare = Flt(mot["desireShare"]);
                p.Motives.Reason = Flt(mot["reason"]);
                p.Motives.Agency = Flt(mot["agency"]);
                p.Motives.Cooperation = Flt(mot["cooperation"]);
                p.Motives.AutonomyDesire = Flt(mot["autonomyDesire"]);
                p.Motives.CoreTension = Str(mot["coreTension"]);
                ReadStrings(mot["dominantFears"], p.Motives.DominantFears);
                ReadStrings(mot["dominantDesires"], p.Motives.DominantDesires);
            }

            foreach (JToken ch in root["timeline"] as JArray ?? new JArray())
            {
                int? year = Int(ch["year"]);
                if (year == null) continue;
                var c = new LifeChapter
                {
                    Year = year.Value,
                    EndYear = Int(ch["endYear"]),
                    Title = Str(ch["title"]),
                    Category = Str(ch["category"]),
                    IndustryId = Str(ch["industryId"]),
                    Location = Str(ch["location"]),
                    Summary = Str(ch["summary"]),
                    EconomicLevel = Flt(ch["economicLevel"]),
                    Happiness = Flt(ch["happiness"]),
                    Agency = Flt(ch["agency"]),
                    FameSignal = Flt(ch["fameSignal"]),
                    JevCausalRole = Str(ch["jevCausalRole"]),
                    JevRoleConfidence = Flt(ch["jevRoleConfidence"]),
                    JevEconomicLeverage = Flt(ch["jevEconomicLeverage"]),
                    JevFulfillment = Flt(ch["jevFulfillment"]),
                };
                ReadStrings(ch["causalEffects"], c.CausalEffects);
                p.Timeline.Add(c);
            }
            p.Timeline.Sort((a, b) => a.Year.CompareTo(b.Year));

            foreach (JToken cal in root["calendarActivity"] as JArray ?? new JArray())
            {
                int? year = Int(cal["year"]);
                if (year == null) continue;
                var cy = new CalendarYear
                {
                    Year = year.Value,
                    EventCount = Int(cal["eventCount"]),
                    TravelIntensity = Flt(cal["travelIntensity"]),
                };
                ReadStrings(cal["topThemes"], cy.TopThemes);
                ReadStrings(cal["topLocations"], cy.TopLocations);
                p.Calendar.Add(cy);
            }
            p.Calendar.Sort((a, b) => a.Year.CompareTo(b.Year));

            foreach (JToken rv in root["projectsAndRivers"] as JArray ?? new JArray())
            {
                p.Rivers.Add(new EconomicRiver
                {
                    Id = Str(rv["id"]),
                    Name = Str(rv["name"]),
                    IndustryId = Str(rv["industryId"]),
                    ChannelId = Str(rv["channelId"]),
                    Stage = Str(rv["stage"]),
                    Why = Str(rv["why"]),
                    MonthlyPotentialLow = Dbl(rv["monthlyPotentialLow"]),
                    MonthlyPotentialHigh = Dbl(rv["monthlyPotentialHigh"]),
                    CapitalRequired = Dbl(rv["capitalRequired"]),
                    TimeToCashMonths = Int(rv["timeToCashMonths"]),
                    AutonomyFit = Flt(rv["autonomyFit"]),
                    JevVerdict = Str(rv["jevVerdict"]),
                    JevConfidence = Flt(rv["jevConfidence"]),
                    JevCashViability = Flt(rv["jevCashViability"]),
                    JevParetoUpside = Flt(rv["jevParetoUpside"]),
                    JevAutonomyFit = Flt(rv["jevAutonomyFit"]),
                    JevCompositeScore = Flt(rv["jevCompositeScore"]),
                });
            }

            if (root["strategicIntelligence2026_2027"] is JObject intel)
            {
                p.Intelligence.Archetype = Str(intel["archetype"]);
                p.Intelligence.ValueCaptureScore = Flt(intel["valueCaptureScore"]);
                p.Intelligence.HappinessScore = Flt(intel["happinessScore"]);
                p.Intelligence.ProsperityScore = Flt(intel["prosperityScore"]);
                p.Intelligence.AutonomyScore = Flt(intel["autonomyScore"]);
                p.Intelligence.FameVsHappinessNote = Str(intel["fameVsHappinessNote"]);
                if (intel["macroContext"] is JObject mc) p.Intelligence.MacroSummary = Macro(mc);
                foreach (JToken dc in intel["decisions"] as JArray ?? new JArray())
                {
                    p.Intelligence.Decisions.Add(new StrategicDecision
                    {
                        Rank = Int(dc["rank"]),
                        Horizon = Str(dc["horizon"]),
                        Title = Str(dc["title"]),
                        Action = Str(dc["action"]),
                        RiverSiphoned = Str(dc["riverSiphoned"]),
                        ExpectedMonthlyImpact = Str(dc["expectedMonthlyImpact"]),
                        Tradeoff = Str(dc["tradeoff"]),
                        AvoidPitfall = Str(dc["avoidPitfall"]),
                        ValueCaptureGain = Flt(dc["valueCaptureGain"]),
                        HappinessGain = Flt(dc["happinessGain"]),
                        AutonomyGain = Flt(dc["autonomyGain"]),
                        JevPriorityScore = Flt(dc["jevPriorityScore"]),
                        JevPriorityConfidence = Flt(dc["jevPriorityConfidence"]),
                        JevHappinessAlignment = Flt(dc["jevHappinessAlignment"]),
                    });
                }
                foreach (JToken sc in intel["scenarioPaths"] as JArray ?? new JArray())
                {
                    p.Intelligence.Scenarios.Add(new ScenarioPath
                    {
                        Id = Str(sc["id"]),
                        Name = Str(sc["name"]),
                        ColorRole = Str(sc["colorRole"]),
                        Summary = Str(sc["summary"]),
                        KeyDriver = Str(sc["keyDriver"]),
                        Probability = Flt(sc["probability"]),
                        EndEconomicLevel = Flt(sc["endEconomicLevel"]),
                        EndHappiness = Flt(sc["endHappiness"]),
                        EndFame = Flt(sc["endFame"]),
                    });
                }
            }

            if (root["jevMeta"] is JObject jm)
            {
                p.Jev.Used = (bool?)jm["used"] ?? false;
                p.Jev.Model = Str(jm["model"]);
                p.Jev.Tokens = Int(jm["tokens"]);
                p.Jev.JudgedAt = Str(jm["judgedAt"]);
            }

            return p;
        }

        /// <summary>The line on the economy of the file's own day, of the parts the file holds.</summary>
        static string Macro(JObject mc)
        {
            var parts = new List<string>();
            double? gdp = Dbl(mc["usNominalGdpSaarBillions"]);
            float? growth = Flt(mc["q3RealGdpGrowthPct"]), mortgage = Flt(mc["mortgage30YrPct"]), tariff = Flt(mc["effectiveTariffPct"]);
            string fed = Str(mc["fedFundsTargetRange"]);
            if (gdp.HasValue) parts.Add($"US GDP ${gdp.Value / 1000.0:0.00}T SAAR" + (growth.HasValue ? $" (Q3 real +{growth.Value:0.0}%)" : ""));
            if (fed.Length > 0) parts.Add("Fed " + fed);
            if (mortgage.HasValue) parts.Add($"30-yr Mortgage {mortgage.Value:0.00}%");
            if (tariff.HasValue) parts.Add($"Tariffs {tariff.Value:0.0}%");
            if (parts.Count == 0) return "";
            // the day of these numbers, where the file says it
            string day = DateTime.TryParseExact(Str(mc["asOf"]), "yyyy-MM-dd", Ci, DateTimeStyles.None, out DateTime asOf)
                ? "As of " + asOf.ToString("d MMMM yyyy", Ci) + " · " : "";
            return day + string.Join(" · ", parts);
        }

        /// <summary>
        /// A profile from what was typed in the scene, and nothing more: name, birth year, income, worth, monthly cost, followers, and one
        /// chapter for each year or span of years the story names, under the first words about it. An empty box stays not told; nothing is
        /// worked out here, and no end of a chapter is written where none is told. Tools/personal/analyze.py (chapters) does the same.
        /// </summary>
        public static PersonalProfile BuildFromNarrative(string displayName, int? birthYear, double? annualIncome, double? netWorth,
            double? monthlyTargetBurn, double? followers, string rawNarrative)
        {
            string cleaned = Regex.Replace(rawNarrative ?? "", @"\s+", " ").Trim();
            cleaned = Regex.Replace(cleaned, @"([.?])\s+([a-z])", ", $2");

            var p = new PersonalProfile
            {
                GeneratedAt = DateTime.UtcNow.ToString("yyyy-MM-dd", Ci),
                IsSample = false,
                SourcePath = "",
                PrivacyNote = "Created locally in-scene. Save offline to ~/.why-personal/profile.json (never committed to Git)."
            };
            p.Identity.DisplayName = (displayName ?? "").Trim();
            birthYear ??= Born(rawNarrative ?? "");
            if (birthYear >= 1900 && birthYear <= ThisYear) p.Identity.BirthYear = birthYear;
            // the whole story: it is shortened only where it is shown
            p.Identity.Bio = cleaned;
            p.Financial.AnnualIncome = annualIncome;
            p.Financial.NetWorth = netWorth;
            p.Financial.MonthlyTargetBurn = monthlyTargetBurn;
            p.Fame.Followers = followers;

            // the years it names; a span of them ("2014-2018", "from 2010 to 2014", "between 1998 and 2002") is one chapter
            var found = new List<Match>();
            foreach (Match m in Regex.Matches(cleaned, @"\b(19\d\d|20[0-2]\d)\b"))
            {
                if (IsYear(cleaned, m)) found.Add(m);
            }

            var named = new List<(int At, int Stop, int Year, int? Until)>();
            for (int i = 0; i < found.Count; i++)
            {
                int at = found[i].Index, stop = at + found[i].Length, year = int.Parse(found[i].Value, Ci);
                int? until = null;
                if (i + 1 < found.Count)
                {
                    Match last = found[i + 1];
                    string between = cleaned.Substring(stop, last.Index - stop);
                    bool span = Regex.IsMatch(between, @"^\s*(?:[-/\u2013\u2014]|to|until|till|through)\s*$", RegexOptions.IgnoreCase) ||
                                Regex.IsMatch(between, @"^\s+and\s+$", RegexOptions.IgnoreCase) &&
                                Regex.IsMatch(cleaned.Substring(0, at), @"\bbetween\s+$", RegexOptions.IgnoreCase);
                    if (span && int.Parse(last.Value, Ci) > year)
                    {
                        until = int.Parse(last.Value, Ci);
                        stop = last.Index + last.Length;
                        i++;
                    }
                }

                named.Add((at, stop, year, until));
            }

            // Where the words about each begin. A story told year by year says what follows its year: there they begin at the year ("... and in
            // 2019 i ...", also with no word between: "in 2010 i opened a shop in 2019 i lost it"). Else the year closes its own words: behind a
            // year of the first kind they begin after the last stop, comma or "and", and where there is none both share one sentence ("in 2010 i
            // opened a shop that closed in 2012"); otherwise at a whole word at most 45 letters before the year.
            const string Leading = "(?:in|since|by|around|from|between|during|until|till)";
            var starts = new int[named.Count];
            bool heads = false;
            for (int i = 0; i < named.Count; i++)
            {
                int from = i > 0 ? named[i - 1].Stop : 0, at = named[i].At;
                string before = cleaned.Substring(from, at - from);
                Match lead = Regex.Match(before, @"(?:^\s*|[.!?,;]\s*|\b(?:and|then|but|so)\s+)((?:" + Leading + @"\s+)?)$", RegexOptions.IgnoreCase);
                if (!lead.Success && heads && Regex.IsMatch(cleaned.Substring(named[i].Stop),
                        @"^\s+(?:i|i'm|i've|we|my|our|he|she|they|it|the|there)\b", RegexOptions.IgnoreCase))
                    lead = Regex.Match(before, @"^[^.!?,;]*\s(" + Leading + @"\s+)$", RegexOptions.IgnoreCase);
                if (lead.Success) starts[i] = from + lead.Groups[1].Index;
                else if (heads)
                {
                    Match last = Regex.Match(before, @"^.*[.!?]\s+");
                    if (!last.Success) last = Regex.Match(before, @"^.*[,;]\s+");
                    if (!last.Success) last = Regex.Match(before, @"^.*\s(?:and|then|but|so)\s+", RegexOptions.IgnoreCase);
                    starts[i] = last.Success ? from + last.Length : starts[i - 1];
                }
                else
                {
                    int start = Math.Max(from, at - 45);
                    if (start > 0 && cleaned[start - 1] != ' ')
                    {
                        int gap = cleaned.IndexOf(' ', start, at - start);
                        if (gap >= 0) start = gap + 1;
                    }

                    int stop = at > start ? cleaned.LastIndexOfAny(new[] { '.', '!', '?' }, at - 1, at - start) : -1;
                    starts[i] = stop >= 0 ? stop + 1 : start;
                }

                heads = lead.Success;
            }

            // a span is a chapter of its own: who worked as a nurse in 2010 and sat on a council from 2010 to 2014 was no nurse until 2014
            var chapters = new Dictionary<(int, int?), LifeChapter>();
            for (int i = 0; i < named.Count; i++)
            {
                (_, _, int year, int? until) = named[i];
                if (year < p.Identity.BirthYear || year > ThisYear) continue;
                // its own words end where those of another year begin
                int end = cleaned.Length;
                for (int k = i + 1; k < named.Count; k++)
                {
                    if (starts[k] <= starts[i] || named[k].Year == year && named[k].Until == until) continue;
                    end = starts[k];
                    break;
                }

                string own = Regex.Replace(cleaned.Substring(starts[i], end - starts[i]).Trim(), @"(?:[\s,;]*\b(?:and|then|but|so))+$", "", RegexOptions.IgnoreCase);
                string snippet = Words(own.TrimEnd(' ', ',', ';'), 180);
                if (!chapters.TryGetValue((year, until), out LifeChapter told))
                {
                    chapters[(year, until)] = told = new LifeChapter { Year = year, Title = Named(snippet), Category = "milestone", Summary = snippet };
                    p.Timeline.Add(told);
                }
                // told of once more later on
                else if (!told.Summary.Contains(snippet)) told.Summary = Words(told.Summary + " " + snippet, 180);
                // an end is written only where one is told, and has come
                if (until <= ThisYear) told.EndYear = until;
            }

            p.Timeline.Sort((a, b) => a.Year != b.Year ? a.Year.CompareTo(b.Year) : a.Last().CompareTo(b.Last()));
            return p;
        }

        /// <summary>The year of one's own birth where the story tells it: right behind "I was born" (or "Born" as its first word), or behind a place
        /// if no "and" lies between and the year closes its words. A child's birth, or what came after one's own, is not taken for it.</summary>
        static int? Born(string story)
        {
            const string Who = @"(?:\bI(?:\s+was|\s+am|'m)\s+|^\W*)born\b", Year = @"(19\d\d|20[01]\d)", Of = @"(?:\d{1,2}(?:st|nd|rd|th)?",
                Month = @"(?:jan|feb|mar|apr|may|jun|jul|aug|sep|oct|nov|dec)[a-z]*\.?";
            Match m = Regex.Match(story, Who + @"\s+(?:(?:in|on|around|about)\s+)?(?:(?:the\s+)?\d{1,2}(?:st|nd|rd|th)?\s+(?:of\s+)?)?(?:" + Month + @"\s+)?" +
                                         Of + @",?\s+)?(?:of\s+)?" + Year + @"\b", RegexOptions.IgnoreCase);
            if (!m.Success)
                m = Regex.Match(story, Who + @"(?:(?!\b(?:and|then|but|so|when)\b)[^.!?;]){0,40}?\b" + Year + @"(?=\s*(?:[.,;!?]|$|and\b))", RegexOptions.IgnoreCase);
            return m.Success ? int.Parse(m.Groups[1].Value, Ci) : null;
        }

        /// <summary>A number of four places that stands for a year, not for money, followers, people or a house in a street.</summary>
        static bool IsYear(string text, Match m)
        {
            string before = text.Substring(0, m.Index).TrimEnd(), after = text.Substring(m.Index + m.Length);
            if (before.EndsWith("$") || before.EndsWith("£") || before.EndsWith("€")) return false;
            if (Regex.IsMatch(after, @"^\s?(?:[$£€](?!\s?\d)|(?:dollars?|euros?|pounds?|bucks|usd|eur|gbp)\b)", RegexOptions.IgnoreCase)) return false;
            // "in 2012 people left" is a year, "had 2000 followers" is not
            if (Regex.IsMatch(before, @"\b(?:in|since|during|until|till|year)$", RegexOptions.IgnoreCase)) return true;
            return !Regex.IsMatch(after, @"^\s+(?:(?i:followers|subscribers|people|(?:a|per)\s+(?:day|week|month|year))\b|(?:[A-Z]\w*\s+){0,2}(?:Street|Road|Avenue|Lane)\b)");
        }

        /// <summary>A chapter's name: its first words without the year they begin with, for that stands before the name; "…" where they go on.</summary>
        static string Named(string own)
        {
            const string Year = @"(?:19\d\d|20[0-2]\d)\b";
            string rest = Regex.Replace(own, @"^(?:(?:in|from|between|during)\s+)?" + Year + @"(?:\s*(?:[-/\u2013\u2014]|to|and|until|till|through)\s*" + Year + @")?[,:]?\s+(?=\S+\s+\S)",
                "", RegexOptions.IgnoreCase);
            if (rest.Length > 0) rest = char.ToUpperInvariant(rest[0]) + rest.Substring(1);
            string name = Words(rest, 43);
            return name.Length < rest.Length ? name + "…" : name;
        }

        /// <summary>The first words of a text, at most so many letters, cut at a word.</summary>
        internal static string Words(string text, int most)
        {
            if (text.Length <= most) return text;
            int cut = text.LastIndexOf(' ', most);
            return text.Substring(0, cut > 0 ? cut : most).TrimEnd(',', ';', ':', '.', ' ');
        }

        /// <summary>Why this may not be saved there; null where it may.</summary>
        static string Refused(PersonalProfile p, string dst)
        {
            if (Pictured) return "nothing is saved while pictures are taken.";
            if (p.IsSample) return "the made-up person is not saved.";
            if (!Path.IsPathRooted(dst)) return "give the whole path of the file.";
            // never into a repository, but for the folder LocalPersonal, which Git leaves out
            for (var folder = new DirectoryInfo(Path.GetDirectoryName(Path.GetFullPath(dst))); folder != null; folder = folder.Parent)
            {
                if (folder.Name == "LocalPersonal") return null;
                string git = Path.Combine(folder.FullName, ".git");
                if (Directory.Exists(git) || File.Exists(git)) return "that folder belongs to a Git repository.";
            }

            return null;
        }

        /// <summary>
        /// Saves a profile strictly to an offline local path (defaults to <c>~/.why-personal/profile.json</c> outside Git). A file that
        /// lies there is kept beside it, as <paramref name="kept"/> says (null: none lay there); where it may not be saved, it throws and
        /// says why. A profile read from a file is written as that file was, also what this app does not know; nothing in the app changes a
        /// loaded one. What is not told is not written.
        /// </summary>
        public static string SaveOffline(PersonalProfile p, string path = null) => SaveOffline(p, path, out _);

        public static string SaveOffline(PersonalProfile p, string path, out string kept)
        {
            kept = null;
            string dst = string.IsNullOrWhiteSpace(path) ? DefaultOfflinePath() : path.Trim();
            string why = Refused(p, dst);
            if (why != null) throw new InvalidOperationException(why);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(dst)));
            if (File.Exists(dst))
            {
                kept = dst + ".before-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", Ci);
                File.Copy(dst, kept, false);
            }
            JObject root;
            if (p.source != null)
            {
                root = (JObject)p.source.DeepClone();
                if (root["schemaVersion"] == null) root.AddFirst(new JProperty("schemaVersion", SchemaVersionCurrent));
                root["isSample"] = false;
            }
            else root = Written(p);

            Prune(root);
            File.WriteAllText(dst, root.ToString(Formatting.Indented) + "\n");
            p.SourcePath = dst;
            return dst;
        }

        /// <summary>The file of a profile that was typed in the scene.</summary>
        static JObject Written(PersonalProfile p) =>
            new JObject
            {
                ["schemaVersion"] = SchemaVersionCurrent,
                ["generatedAt"] = DateTime.UtcNow.ToString("yyyy-MM-dd", Ci),
                ["isSample"] = false,
                ["privacyNote"] = "Private offline personal profile. Stored outside Git; never commit.",
                ["identity"] = new JObject
                {
                    ["displayName"] = p.Identity.DisplayName,
                    ["birthYear"] = p.Identity.BirthYear,
                    ["birthMonth"] = p.Identity.BirthMonth,
                    ["birthDay"] = p.Identity.BirthDay,
                    ["age"] = p.Identity.Age,
                    ["location"] = p.Identity.Location,
                    ["homeRegion"] = p.Identity.HomeRegion,
                    ["bio"] = p.Identity.Bio,
                    ["healthNotes"] = p.Identity.HealthNotes,
                    ["skills"] = new JArray(p.Identity.Skills),
                    ["networkAnchors"] = new JArray(p.Identity.NetworkAnchors),
                },
                ["financialState"] = new JObject
                {
                    ["year"] = p.Financial.Year,
                    ["annualIncome"] = p.Financial.AnnualIncome,
                    ["netWorth"] = p.Financial.NetWorth,
                    ["liquidAssets"] = p.Financial.LiquidAssets,
                    ["debt"] = p.Financial.Debt,
                    ["monthlyTargetBurn"] = p.Financial.MonthlyTargetBurn,
                    ["monthlySocialBudget"] = p.Financial.MonthlySocialBudget,
                    ["livingSituation"] = p.Financial.LivingSituation,
                    ["primaryIndustry"] = p.Financial.PrimaryIndustry,
                    ["incomePercentile"] = p.Financial.IncomePercentile,
                    ["wealthPercentile"] = p.Financial.WealthPercentile,
                    ["financialAutonomy"] = p.Financial.FinancialAutonomy,
                    ["runwayMonths"] = p.Financial.RunwayMonths,
                },
                ["fameProfile"] = new JObject
                {
                    ["handle"] = p.Fame.Handle,
                    ["followers"] = p.Fame.Followers,
                    ["following"] = p.Fame.Following,
                    ["mutuals"] = p.Fame.Mutuals,
                    ["secondDegreeReach"] = p.Fame.SecondDegreeReach,
                    ["fameTierId"] = p.Fame.FameTierId,
                    ["famePercentileInCloud"] = p.Fame.FamePercentileInCloud,
                    ["cloudOverlapCount"] = p.Fame.CloudOverlapCount,
                },
                ["motives"] = new JObject
                {
                    ["fearShare"] = p.Motives.FearShare,
                    ["desireShare"] = p.Motives.DesireShare,
                    ["reason"] = p.Motives.Reason,
                    ["agency"] = p.Motives.Agency,
                    ["cooperation"] = p.Motives.Cooperation,
                    ["autonomyDesire"] = p.Motives.AutonomyDesire,
                    ["coreTension"] = p.Motives.CoreTension,
                },
                ["timeline"] = JArray.FromObject(p.Timeline, new JsonSerializer { ContractResolver = new Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver() }),
                ["projectsAndRivers"] = JArray.FromObject(p.Rivers, new JsonSerializer { ContractResolver = new Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver() }),
                ["strategicIntelligence2026_2027"] = new JObject
                {
                    ["archetype"] = p.Intelligence.Archetype,
                    ["valueCaptureScore"] = p.Intelligence.ValueCaptureScore,
                    ["happinessScore"] = p.Intelligence.HappinessScore,
                    ["prosperityScore"] = p.Intelligence.ProsperityScore,
                    ["autonomyScore"] = p.Intelligence.AutonomyScore,
                    ["fameVsHappinessNote"] = p.Intelligence.FameVsHappinessNote,
                    ["decisions"] = JArray.FromObject(p.Intelligence.Decisions, new JsonSerializer { ContractResolver = new Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver() }),
                    ["scenarioPaths"] = JArray.FromObject(p.Intelligence.Scenarios, new JsonSerializer { ContractResolver = new Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver() }),
                },
            };

        /// <summary>Takes out what says nothing: nulls, empty words, empty lists and groups.</summary>
        static void Prune(JToken token)
        {
            var parts = new List<JToken>(token.Children());
            foreach (JToken part in parts)
            {
                JToken value = part is JProperty property ? property.Value : part;
                Prune(value);
                if (value.Type == JTokenType.Null || value.Type == JTokenType.String && ((string)value).Length == 0 ||
                    value is JContainer all && all.Count == 0) part.Remove();
            }
        }

        static string Str(JToken t) => t != null && t.Type != JTokenType.Null ? (string)t : "";
        static int? Int(JToken t) => t != null && t.Type != JTokenType.Null ? (int?)t : null;
        static float? Flt(JToken t) => t != null && t.Type != JTokenType.Null ? (float?)t : null;
        static double? Dbl(JToken t) => t != null && t.Type != JTokenType.Null ? (double?)t : null;
        static void ReadStrings(JToken arr, List<string> dst)
        {
            if (arr is not JArray a) return;
            foreach (JToken t in a) if (t.Type == JTokenType.String) dst.Add((string)t);
        }
    }
}
