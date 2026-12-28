using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Why.Economy.Model;

namespace Why.Personal
{
    /// <summary>
    /// Standardized offline Personal Life-Story Profile (schema v1.0) for <c>Assets/Scenes/Personal.unity</c>.
    /// <para>
    /// PRIVACY &amp; GIT ISOLATION: Private user profiles are NEVER stored inside <c>Assets/Resources/</c> or tracked in Git.
    /// <see cref="LoadActive"/> checks offline local locations first:
    /// <list type="number">
    /// <item>Command-line <c>-personalprofile PATH</c></item>
    /// <item><c>~/.why-personal/profile.json</c> (outside the repository)</item>
    /// <item><c>&lt;ProjectRoot&gt;/LocalPersonal/profile.json</c> or <c>&lt;AppDir&gt;/LocalPersonal/profile.json</c> (gitignored)</item>
    /// <item>Fallback: fictional tracked <c>Assets/Resources/Data/personal/sample-profile.json</c></item>
    /// </list>
    /// Any individual can generate their own offline JSON via <c>python3 Tools/personal/analyze.py --input &lt;folder&gt;</c>
    /// or narrate/edit their story directly inside the scene's Narrate tab and save locally.
    /// </para>
    /// </summary>
    public sealed class PersonalProfile
    {
        public const string SampleResourcePath = "Data/personal/sample-profile";
        public const string SchemaVersionCurrent = "1.0";
        static readonly CultureInfo Ci = CultureInfo.InvariantCulture;

        public string SchemaVersion = SchemaVersionCurrent;
        public string GeneratedAt = "";
        public bool IsSample;
        public string SourcePath = "";
        public string PrivacyNote = "";

        /// <summary>An own file was there and could not be read, and this is shown in its place.</summary>
        public bool Unreadable;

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
            public string DisplayName = "Personal Profile";
            public int BirthYear = 1990, BirthMonth = 1, BirthDay = 1, Age = 36;
            public string Location = "United States", HomeRegion = "us", Bio = "", HealthNotes = "";
            public readonly List<string> Skills = new List<string>();
            public readonly List<string> NetworkAnchors = new List<string>();
        }

        public sealed class FinancialInfo
        {
            public int Year = 2026;
            public double AnnualIncome, NetWorth, LiquidAssets, Debt, MonthlyTargetBurn = 4500, MonthlySocialBudget = 1000;
            public string LivingSituation = "", PrimaryIndustry = "software";
            public readonly List<string> SecondaryIndustries = new List<string>();
            public float IncomePercentile = .45f, WealthPercentile = .35f, FinancialAutonomy = .25f, RunwayMonths = 3f;
        }

        public sealed class CloudBridge
        {
            public string Handle, Name;
            public int Degree, SharedNetworkCount, CloudIndex = -1;
            public double CloudFollowers;
            public bool Mutual;
        }

        public sealed class SocialTie
        {
            public string Handle, Name;
            public double Followers;
            public float TieStrength;
            public bool Verified;
            public int Dms;
        }

        public sealed class FameInfo
        {
            public string Handle = "", FameTierId = "private";
            public double Followers;
            public int Following, Mutuals, SecondDegreeReach, Communities, DmThreads, InteractionEvents, CloudOverlapCount;
            public float FamePercentileInCloud;
            public readonly List<CloudBridge> CloudBridges = new List<CloudBridge>();
            public readonly List<SocialTie> TopTies = new List<SocialTie>();
        }

        public sealed class MotivesInfo
        {
            public float FearShare = .45f, DesireShare = .55f, Reason = .75f, Agency = .55f, Cooperation = .70f, AutonomyDesire = .85f;
            public string CoreTension = "";
            public readonly List<string> DominantFears = new List<string>();
            public readonly List<string> DominantDesires = new List<string>();
        }

        public sealed class LifeChapter
        {
            public int Year, EndYear;
            public string Title = "", Category = "milestone", IndustryId = "software", Location = "", Summary = "";
            public float EconomicLevel = .45f, Happiness = .55f, Agency = .50f, FameSignal = .15f;
            public readonly List<string> CausalEffects = new List<string>();
            public string JevCausalRole = "pivot";
            public float JevRoleConfidence, JevEconomicLeverage = 2f, JevFulfillment = 2f;
        }

        public sealed class CalendarYear
        {
            public int Year, EventCount;
            public float TravelIntensity;
            public readonly List<string> TopThemes = new List<string>();
            public readonly List<string> TopLocations = new List<string>();
        }

        public sealed class EconomicRiver
        {
            public string Id = "", Name = "", IndustryId = "software", ChannelId = "operating_business", Stage = "", Why = "";
            public double MonthlyPotentialLow, MonthlyPotentialHigh, CapitalRequired;
            public int TimeToCashMonths = 3;
            public float AutonomyFit = .75f;
            public string JevVerdict = "build_as_option";
            public float JevConfidence, JevCashViability = 2f, JevParetoUpside = 2f, JevAutonomyFit = 2f, JevCompositeScore = 2f;
        }

        public sealed class StrategicDecision
        {
            public int Rank = 1;
            public string Horizon = "", Title = "", Action = "", RiverSiphoned = "", ExpectedMonthlyImpact = "", Tradeoff = "", AvoidPitfall = "";
            public float ValueCaptureGain, HappinessGain, AutonomyGain, JevPriorityScore = 2.5f, JevPriorityConfidence, JevHappinessAlignment = 2.5f;
        }

        public sealed class ScenarioPath
        {
            public string Id = "", Name = "", ColorRole = "gold", Summary = "", KeyDriver = "";
            public float Probability = .33f, EndEconomicLevel = .6f, EndHappiness = .7f, EndFame = .4f;
        }

        public sealed class StrategicIntelligence
        {
            public string Archetype = "aspiring_striver", FameVsHappinessNote = "", MacroSummary = "";
            public float ValueCaptureScore = 60, HappinessScore = 65, ProsperityScore = 62, AutonomyScore = 55;
            public readonly List<StrategicDecision> Decisions = new List<StrategicDecision>();
            public readonly List<ScenarioPath> Scenarios = new List<ScenarioPath>();
        }

        public sealed class JevMetadata
        {
            public bool Used;
            public string Model = "", JudgedAt = "";
            public int Tokens;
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

        /// <summary>
        /// Where an own file of this name may lie, in the order they are tried (all outside Git or gitignored); none while pictures are
        /// taken. Main thread: Unity names its folders only there.
        /// </summary>
        public static string[] LocalCandidatePaths(string file = "profile.json", string word = "-personalprofile")
        {
            if (Pictured) return Array.Empty<string>();
            var paths = new List<string>();
            string[] args = Environment.GetCommandLineArgs();
            int idx = Array.IndexOf(args, word);
            if (idx >= 0 && idx + 1 < args.Length && !string.IsNullOrWhiteSpace(args[idx + 1])) paths.Add(args[idx + 1]);
            paths.Add(Path.Combine(Path.GetDirectoryName(DefaultOfflinePath()) ?? "", file));
            paths.Add(Path.GetFullPath(Path.Combine(Application.dataPath, "..", "LocalPersonal", file)));
            paths.Add(Path.Combine(Application.persistentDataPath, "why-personal", file));
            return paths.ToArray();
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
            p.Unreadable = unreadable;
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
            JObject root = JObject.Parse(json);
            var p = new PersonalProfile
            {
                SchemaVersion = Str(root["schemaVersion"], SchemaVersionCurrent),
                GeneratedAt = Str(root["generatedAt"], ""),
                IsSample = (bool?)root["isSample"] ?? false,
                PrivacyNote = Str(root["privacyNote"], ""),
            };

            if (root["identity"] is JObject id)
            {
                p.Identity.DisplayName = Str(id["displayName"], "Personal Profile");
                p.Identity.BirthYear = Int(id["birthYear"], 1990);
                p.Identity.BirthMonth = Int(id["birthMonth"], 1);
                p.Identity.BirthDay = Int(id["birthDay"], 1);
                p.Identity.Age = Int(id["age"], Math.Max(18, 2026 - p.Identity.BirthYear));
                p.Identity.Location = Str(id["location"], "United States");
                p.Identity.HomeRegion = Str(id["homeRegion"], "us");
                p.Identity.Bio = Str(id["bio"], "");
                p.Identity.HealthNotes = Str(id["healthNotes"], "");
                ReadStrings(id["skills"], p.Identity.Skills);
                ReadStrings(id["networkAnchors"], p.Identity.NetworkAnchors);
            }

            if (root["financialState"] is JObject fin)
            {
                p.Financial.Year = Int(fin["year"], 2026);
                p.Financial.AnnualIncome = Dbl(fin["annualIncome"], 0);
                p.Financial.NetWorth = Dbl(fin["netWorth"], 0);
                p.Financial.LiquidAssets = Dbl(fin["liquidAssets"], 0);
                p.Financial.Debt = Dbl(fin["debt"], 0);
                p.Financial.MonthlyTargetBurn = Dbl(fin["monthlyTargetBurn"], 4500);
                p.Financial.MonthlySocialBudget = Dbl(fin["monthlySocialBudget"], 1000);
                p.Financial.LivingSituation = Str(fin["livingSituation"], "");
                p.Financial.PrimaryIndustry = Str(fin["primaryIndustry"], "software");
                ReadStrings(fin["secondaryIndustries"], p.Financial.SecondaryIndustries);
                p.Financial.IncomePercentile = Flt(fin["incomePercentile"], .45f);
                p.Financial.WealthPercentile = Flt(fin["wealthPercentile"], .35f);
                p.Financial.FinancialAutonomy = Flt(fin["financialAutonomy"], .25f);
                p.Financial.RunwayMonths = Flt(fin["runwayMonths"], 1f);
            }

            if (root["fameProfile"] is JObject fam)
            {
                p.Fame.Handle = Str(fam["handle"], "");
                p.Fame.FameTierId = Str(fam["fameTierId"], "private");
                p.Fame.Followers = Dbl(fam["followers"], 0);
                p.Fame.Following = Int(fam["following"], 0);
                p.Fame.Mutuals = Int(fam["mutuals"], 0);
                p.Fame.SecondDegreeReach = Int(fam["secondDegreeReach"], 0);
                p.Fame.Communities = Int(fam["communities"], 0);
                p.Fame.DmThreads = Int(fam["dmThreads"], 0);
                p.Fame.InteractionEvents = Int(fam["interactionEvents"], 0);
                p.Fame.CloudOverlapCount = Int(fam["cloudOverlapCount"], 0);
                p.Fame.FamePercentileInCloud = Flt(fam["famePercentileInCloud"], 0f);
                foreach (JToken b in fam["cloudBridges"] as JArray ?? new JArray())
                {
                    p.Fame.CloudBridges.Add(new CloudBridge
                    {
                        Handle = Str(b["handle"], ""),
                        Name = Str(b["name"], ""),
                        Degree = Int(b["degree"], 2),
                        CloudFollowers = Dbl(b["cloudFollowers"], 0),
                        SharedNetworkCount = Int(b["sharedNetworkCount"], 1),
                        Mutual = (bool?)b["mutual"] ?? false,
                        CloudIndex = Int(b["cloudIndex"], -1),
                    });
                }
                foreach (JToken t in fam["topTies"] as JArray ?? new JArray())
                {
                    p.Fame.TopTies.Add(new SocialTie
                    {
                        Handle = Str(t["handle"], ""),
                        Name = Str(t["name"], ""),
                        Followers = Dbl(t["followers"], 0),
                        TieStrength = Flt(t["tieStrength"], 0f),
                        Verified = (bool?)t["verified"] ?? false,
                        Dms = Int(t["dms"], 0),
                    });
                }
            }

            if (root["motives"] is JObject mot)
            {
                p.Motives.FearShare = Flt(mot["fearShare"], .45f);
                p.Motives.DesireShare = Flt(mot["desireShare"], .55f);
                p.Motives.Reason = Flt(mot["reason"], .75f);
                p.Motives.Agency = Flt(mot["agency"], .55f);
                p.Motives.Cooperation = Flt(mot["cooperation"], .70f);
                p.Motives.AutonomyDesire = Flt(mot["autonomyDesire"], .85f);
                p.Motives.CoreTension = Str(mot["coreTension"], "");
                ReadStrings(mot["dominantFears"], p.Motives.DominantFears);
                ReadStrings(mot["dominantDesires"], p.Motives.DominantDesires);
            }

            foreach (JToken ch in root["timeline"] as JArray ?? new JArray())
            {
                var c = new LifeChapter
                {
                    Year = Int(ch["year"], 2015),
                    EndYear = Int(ch["endYear"], Int(ch["year"], 2015)),
                    Title = Str(ch["title"], "Chapter"),
                    Category = Str(ch["category"], "milestone"),
                    IndustryId = Str(ch["industryId"], "software"),
                    Location = Str(ch["location"], ""),
                    Summary = Str(ch["summary"], ""),
                    EconomicLevel = Flt(ch["economicLevel"], .45f),
                    Happiness = Flt(ch["happiness"], .55f),
                    Agency = Flt(ch["agency"], .50f),
                    FameSignal = Flt(ch["fameSignal"], .15f),
                    JevCausalRole = Str(ch["jevCausalRole"], "pivot"),
                    JevRoleConfidence = Flt(ch["jevRoleConfidence"], 0f),
                    JevEconomicLeverage = Flt(ch["jevEconomicLeverage"], 2f),
                    JevFulfillment = Flt(ch["jevFulfillment"], 2f),
                };
                ReadStrings(ch["causalEffects"], c.CausalEffects);
                p.Timeline.Add(c);
            }
            p.Timeline.Sort((a, b) => a.Year.CompareTo(b.Year));

            foreach (JToken cal in root["calendarActivity"] as JArray ?? new JArray())
            {
                var cy = new CalendarYear
                {
                    Year = Int(cal["year"], 2020),
                    EventCount = Int(cal["eventCount"], 0),
                    TravelIntensity = Flt(cal["travelIntensity"], 0f),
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
                    Id = Str(rv["id"], ""),
                    Name = Str(rv["name"], ""),
                    IndustryId = Str(rv["industryId"], "software"),
                    ChannelId = Str(rv["channelId"], "operating_business"),
                    Stage = Str(rv["stage"], ""),
                    Why = Str(rv["why"], ""),
                    MonthlyPotentialLow = Dbl(rv["monthlyPotentialLow"], 0),
                    MonthlyPotentialHigh = Dbl(rv["monthlyPotentialHigh"], 0),
                    CapitalRequired = Dbl(rv["capitalRequired"], 0),
                    TimeToCashMonths = Int(rv["timeToCashMonths"], 3),
                    AutonomyFit = Flt(rv["autonomyFit"], .7f),
                    JevVerdict = Str(rv["jevVerdict"], "build_as_option"),
                    JevConfidence = Flt(rv["jevConfidence"], 0f),
                    JevCashViability = Flt(rv["jevCashViability"], 2f),
                    JevParetoUpside = Flt(rv["jevParetoUpside"], 2f),
                    JevAutonomyFit = Flt(rv["jevAutonomyFit"], 2f),
                    JevCompositeScore = Flt(rv["jevCompositeScore"], 2f),
                });
            }

            if (root["strategicIntelligence2026_2027"] is JObject intel)
            {
                p.Intelligence.Archetype = Str(intel["archetype"], "aspiring_striver");
                p.Intelligence.ValueCaptureScore = Flt(intel["valueCaptureScore"], 60f);
                p.Intelligence.HappinessScore = Flt(intel["happinessScore"], 65f);
                p.Intelligence.ProsperityScore = Flt(intel["prosperityScore"], 62f);
                p.Intelligence.AutonomyScore = Flt(intel["autonomyScore"], 55f);
                p.Intelligence.FameVsHappinessNote = Str(intel["fameVsHappinessNote"], "");
                if (intel["macroContext"] is JObject mc)
                {
                    p.Intelligence.MacroSummary =
                        $"Late-Nov 2026 Frontier · US GDP ${Dbl(mc["usNominalGdpSaarBillions"], 33010) / 1000.0:0.00}T SAAR " +
                        $"(Q3 real +{Flt(mc["q3RealGdpGrowthPct"], 4.3f):0.0}%) · Fed {Str(mc["fedFundsTargetRange"], "3.75%-4.00%")} · " +
                        $"30-yr Mortgage {Flt(mc["mortgage30YrPct"], 7.28f):0.00}% · Tariffs {Flt(mc["effectiveTariffPct"], 8.83f):0.0}%";
                }
                foreach (JToken dc in intel["decisions"] as JArray ?? new JArray())
                {
                    p.Intelligence.Decisions.Add(new StrategicDecision
                    {
                        Rank = Int(dc["rank"], p.Intelligence.Decisions.Count + 1),
                        Horizon = Str(dc["horizon"], ""),
                        Title = Str(dc["title"], ""),
                        Action = Str(dc["action"], ""),
                        RiverSiphoned = Str(dc["riverSiphoned"], ""),
                        ExpectedMonthlyImpact = Str(dc["expectedMonthlyImpact"], ""),
                        Tradeoff = Str(dc["tradeoff"], ""),
                        AvoidPitfall = Str(dc["avoidPitfall"], ""),
                        ValueCaptureGain = Flt(dc["valueCaptureGain"], .5f),
                        HappinessGain = Flt(dc["happinessGain"], .5f),
                        AutonomyGain = Flt(dc["autonomyGain"], .5f),
                        JevPriorityScore = Flt(dc["jevPriorityScore"], 2.5f),
                        JevPriorityConfidence = Flt(dc["jevPriorityConfidence"], 0f),
                        JevHappinessAlignment = Flt(dc["jevHappinessAlignment"], 2.5f),
                    });
                }
                foreach (JToken sc in intel["scenarioPaths"] as JArray ?? new JArray())
                {
                    p.Intelligence.Scenarios.Add(new ScenarioPath
                    {
                        Id = Str(sc["id"], ""),
                        Name = Str(sc["name"], ""),
                        ColorRole = Str(sc["colorRole"], "gold"),
                        Summary = Str(sc["summary"], ""),
                        KeyDriver = Str(sc["keyDriver"], ""),
                        Probability = Flt(sc["probability"], .33f),
                        EndEconomicLevel = Flt(sc["endEconomicLevel"], .6f),
                        EndHappiness = Flt(sc["endHappiness"], .7f),
                        EndFame = Flt(sc["endFame"], .4f),
                    });
                }
            }

            if (root["jevMeta"] is JObject jm)
            {
                p.Jev.Used = (bool?)jm["used"] ?? false;
                p.Jev.Model = Str(jm["model"], "");
                p.Jev.Tokens = Int(jm["tokens"], 0);
                p.Jev.JudgedAt = Str(jm["judgedAt"], "");
            }

            return p;
        }

        /// <summary>Builds a live standardized profile directly from user-narrated text &amp; core sliders inside the scene (offline).</summary>
        public static PersonalProfile BuildFromNarrative(string displayName, int birthYear, double annualIncome, double netWorth,
            double monthlyTargetBurn, double followers, string rawNarrative)
        {
            string cleaned = Regex.Replace(rawNarrative ?? "", @"\s+", " ").Trim();
            cleaned = Regex.Replace(cleaned, @"([.?])\s+([a-z])", ", $2");
            int age = Math.Max(18, 2026 - birthYear);

            var p = new PersonalProfile
            {
                GeneratedAt = DateTime.UtcNow.ToString("yyyy-MM-dd", Ci),
                IsSample = false,
                SourcePath = "",
                PrivacyNote = "Created locally in-scene. Save offline to ~/.why-personal/profile.json (never committed to Git)."
            };
            p.Identity.DisplayName = string.IsNullOrWhiteSpace(displayName) ? "My Life Story" : displayName.Trim();
            p.Identity.BirthYear = Math.Clamp(birthYear, 1935, 2008);
            p.Identity.Age = age;
            p.Identity.Location = "User-narrated";
            p.Identity.Bio = cleaned.Length > 340 ? cleaned.Substring(0, 340) + "..." : cleaned;

            p.Financial.AnnualIncome = Math.Max(0, annualIncome);
            p.Financial.NetWorth = netWorth;
            p.Financial.MonthlyTargetBurn = Math.Max(1000, monthlyTargetBurn);
            p.Financial.IncomePercentile = Mathf.Clamp01((float)(Math.Log10(1 + Math.Max(0, annualIncome) / 10000.0) / 2.2));
            p.Financial.WealthPercentile = Mathf.Clamp01((float)(Math.Log10(1 + Math.Max(0, netWorth) / 10000.0) / 3.0));
            p.Financial.RunwayMonths = (float)(Math.Max(0, netWorth) / Math.Max(1000, monthlyTargetBurn));
            p.Financial.FinancialAutonomy = Mathf.Clamp01(p.Financial.RunwayMonths / 36f);

            p.Fame.Followers = Math.Max(0, followers);
            p.Fame.FameTierId = followers >= 20_000_000 ? "global_icon"
                : followers >= 500_000 ? "major_figure"
                : followers >= 25_000 ? "niche_creator"
                : followers >= 1_000 ? "domain_specialist" : "private";
            p.Fame.FamePercentileInCloud = Mathf.Clamp01((float)(Math.Log10(1 + followers) / 9.0));

            // Extract dated chapters from the narrative (tolerant of unpunctuated speech)
            var matches = Regex.Matches(cleaned, @"\b(19[5-9]\d|20[0-2]\d)\b");
            var seenYears = new HashSet<int>();
            foreach (Match m in matches)
            {
                int yr = int.Parse(m.Value, Ci);
                if (yr < p.Identity.BirthYear + 12 || yr > 2026 || !seenYears.Add(yr)) continue;
                int start = Math.Max(0, m.Index - 45);
                int len = Math.Min(cleaned.Length - start, 180);
                string snippet = cleaned.Substring(start, len).Trim();
                bool setback = Regex.IsMatch(snippet, @"lost|fail|debt|quit|killed|ran out|pain|bankrupt", RegexOptions.IgnoreCase);
                bool breakthrough = Regex.IsMatch(snippet, @"raised|sold|deal|launch|built|award|graduat|happy|freedom|startup|ai", RegexOptions.IgnoreCase);
                p.Timeline.Add(new LifeChapter
                {
                    Year = yr,
                    EndYear = yr,
                    Title = (breakthrough ? "Breakthrough" : setback ? "Setback / Pivot" : "Chapter") + " (" + yr + ")",
                    Category = breakthrough ? "venture" : setback ? "setback" : "milestone",
                    EconomicLevel = Mathf.Clamp01(p.Financial.IncomePercentile + (breakthrough ? .12f : setback ? -.12f : 0f)),
                    Happiness = breakthrough ? .78f : setback ? .35f : .58f,
                    Agency = breakthrough ? .74f : setback ? .38f : .55f,
                    FameSignal = Mathf.Clamp01(p.Fame.FamePercentileInCloud),
                    Summary = snippet,
                    JevCausalRole = breakthrough ? "breakthrough" : setback ? "trap_or_drag" : "pivot",
                });
            }
            if (p.Timeline.Count == 0)
            {
                p.Timeline.Add(new LifeChapter
                {
                    Year = 2026, EndYear = 2026, Title = "Present Frontier (2026)", Category = "milestone",
                    EconomicLevel = p.Financial.IncomePercentile, Happiness = .60f, Agency = .55f,
                    Summary = string.IsNullOrEmpty(cleaned) ? "Enter years like 2016, 2020, 2026 in your story to plot milestones." : cleaned
                });
            }
            p.Timeline.Sort((a, b) => a.Year.CompareTo(b.Year));

            // Generate baseline 2026-2027 intelligence from ActorPredictor Jev priors
            ActorPredictor.Priors priors = ActorPredictor.LoadPriors();
            var fameTier = priors?.FameTier(p.Fame.FameTierId);
            p.Intelligence.ValueCaptureScore = Mathf.Clamp(30 + 60 * p.Financial.IncomePercentile, 15, 95);
            p.Intelligence.AutonomyScore = Mathf.Clamp(25 + 65 * p.Financial.FinancialAutonomy, 15, 95);
            p.Intelligence.HappinessScore = Mathf.Clamp(35 + 35 * p.Financial.FinancialAutonomy + 30 * ((fameTier?.Happiness.Score ?? 2.3f) / 4f), 20, 95);
            p.Intelligence.ProsperityScore = 0.5f * p.Intelligence.ValueCaptureScore + 0.5f * p.Intelligence.HappinessScore;
            p.Intelligence.MacroSummary = "Late-Nov 2026 Frontier · US GDP $33.01T SAAR (+4.3% Q3) · Fed 3.75%-4.00% · 30-yr Mortgage 7.28%";
            p.Intelligence.FameVsHappinessNote = fameTier != null
                ? $"Visibility tier: {fameTier.Name} (Jev mobility {fameTier.MobilityBoost.Score:0.0}/4, happiness {fameTier.Happiness.Score:0.0}/4, autonomy {fameTier.Autonomy.Score:0.0}/4)."
                : "Position inside a high-margin digital or AI economic river to build portable runway.";

            p.Rivers.Add(new EconomicRiver
            {
                Id = "direct_ai_offer", Name = "High-Signal AI / Specialized Consulting River", IndustryId = "software",
                ChannelId = "operating_business", Stage = "immediate", MonthlyPotentialLow = monthlyTargetBurn * 1.1,
                MonthlyPotentialHigh = monthlyTargetBurn * 2.6, TimeToCashMonths = 2, AutonomyFit = .82f,
                JevVerdict = "prioritize_now", JevCashViability = 3.2f, JevParetoUpside = 2.6f, JevAutonomyFit = 3.1f, JevCompositeScore = 2.95f,
                Why = "Fastest path to portable cashflow above monthly burn in the late-2026 US AI productivity wave."
            });
            p.Rivers.Add(new EconomicRiver
            {
                Id = "scalable_ip", Name = "Scalable Digital Product / Software Equity River", IndustryId = "software",
                ChannelId = "business_equity", Stage = "compounding", MonthlyPotentialLow = monthlyTargetBurn * 0.5,
                MonthlyPotentialHigh = monthlyTargetBurn * 5.0, TimeToCashMonths = 9, AutonomyFit = .92f,
                JevVerdict = "build_as_option", JevCashViability = 2.0f, JevParetoUpside = 3.4f, JevAutonomyFit = 3.5f, JevCompositeScore = 2.78f,
                Why = "Converts cash surplus and domain expertise into non-linear Pareto upside without trading hours forever."
            });
            p.Rivers.Add(new EconomicRiver
            {
                Id = "organic_distribution", Name = "Domain-Specialist Organic Audience & Network", IndustryId = "internet",
                ChannelId = "niche_audience", Stage = "leverage", MonthlyPotentialLow = monthlyTargetBurn * 0.3,
                MonthlyPotentialHigh = monthlyTargetBurn * 1.8, TimeToCashMonths = 4, AutonomyFit = .88f,
                JevVerdict = "build_as_option", JevCashViability = 2.1f, JevParetoUpside = 2.5f, JevAutonomyFit = 3.3f, JevCompositeScore = 2.48f,
                Why = "Leverages the Jev peak-happiness visibility band (domain specialist) for warm inbound deal flow."
            });

            p.Intelligence.Decisions.Add(new StrategicDecision
            {
                Rank = 1, Horizon = "Now (Q4 2026)", Title = "Establish portable cashflow exceeding monthly target burn",
                Action = $"Focus on 1-2 direct-revenue offers in AI, specialized consulting, or digital IP to cover ${monthlyTargetBurn:N0}/mo before scaling side projects.",
                RiverSiphoned = "2026 US AI & digital value-capture wave",
                ExpectedMonthlyImpact = $"${monthlyTargetBurn * 1.2:N0}+/mo",
                JevPriorityScore = 3.7f, JevHappinessAlignment = 3.4f,
            });
            p.Intelligence.Decisions.Add(new StrategicDecision
            {
                Rank = 2, Horizon = "2027", Title = "Convert surplus cashflow into scalable equity & geographic autonomy",
                Action = "Cap uncompensated side projects, automate delivery, and compound surplus above burn into scalable software IP or liquid index assets.",
                RiverSiphoned = "Scalable digital equity & global cost-of-living arbitrage",
                ExpectedMonthlyImpact = "2-5x Pareto equity optionality",
                JevPriorityScore = 3.3f, JevHappinessAlignment = 3.5f,
            });
            p.Intelligence.Scenarios.Add(new ScenarioPath { Id = "climb", Name = "Focused River Siphoning (Recommended)", Probability = .50f, EndEconomicLevel = Mathf.Clamp01(p.Financial.IncomePercentile + .28f), EndHappiness = .86f, EndFame = Mathf.Clamp01(p.Fame.FamePercentileInCloud + .15f), ColorRole = "gold", Summary = "Focused monetization builds runway and autonomy." });
            p.Intelligence.Scenarios.Add(new ScenarioPath { Id = "steady", Name = "Incremental Compounding", Probability = .30f, EndEconomicLevel = Mathf.Clamp01(p.Financial.IncomePercentile + .12f), EndHappiness = .70f, EndFame = p.Fame.FamePercentileInCloud, ColorRole = "cyan", Summary = "Gradual climb with lower variance." });
            p.Intelligence.Scenarios.Add(new ScenarioPath { Id = "drift", Name = "Status Quo Drift", Probability = .20f, EndEconomicLevel = Math.Max(.1f, p.Financial.IncomePercentile - .05f), EndHappiness = .42f, EndFame = p.Fame.FamePercentileInCloud, ColorRole = "rose", Summary = "Unfocused execution leaves autonomy constrained." });
            return p;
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
        /// lies there is kept beside it; where it may not be saved, it throws and says why.
        /// </summary>
        public static string SaveOffline(PersonalProfile p, string path = null)
        {
            string dst = string.IsNullOrWhiteSpace(path) ? DefaultOfflinePath() : path.Trim();
            string why = Refused(p, dst);
            if (why != null) throw new InvalidOperationException(why);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(dst)));
            if (File.Exists(dst)) File.Copy(dst, dst + ".before-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", Ci), false);
            var root = new JObject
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
            File.WriteAllText(dst, root.ToString(Formatting.Indented) + "\n");
            p.SourcePath = dst;
            return dst;
        }

        static string Str(JToken t, string def) => t != null && t.Type != JTokenType.Null ? (string)t : def;
        static int Int(JToken t, int def) => t != null && t.Type != JTokenType.Null ? (int)t : def;
        static float Flt(JToken t, float def) => t != null && t.Type != JTokenType.Null ? (float)t : def;
        static double Dbl(JToken t, double def) => t != null && t.Type != JTokenType.Null ? (double)t : def;
        static void ReadStrings(JToken arr, List<string> dst)
        {
            if (arr is not JArray a) return;
            foreach (JToken t in a) if (t.Type == JTokenType.String) dst.Add((string)t);
        }
    }
}
