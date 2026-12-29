using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Why.Economy.Draw;
using Why.Economy.Emphasis;
using Why.Economy.Land;
using Why.Economy.Model;

namespace Why.Economy.Layers
{
    /// <summary>Hills, crowns, portfolio clouds, household glyphs and directed money rivers.
    /// Uses the existing census, income-output accounts and social seasons without changing the original scene.</summary>
    [GraphScenes(EconomyLayouts.HillsScene)]
    public sealed class HillLandscapeLayer : GraphLayer
    {
        public override int Order => 55;
        public override IEnumerable<string> RequiredTexts => new[] { "Data/economy/hill-owners" };
        public static HillLandscape Current { get; private set; }
        /// <summary>Where the separate 3D decision program stands: beside the road, ahead of the present.</summary>
        public static readonly Vector3 MindOrigin = new Vector3(-70, 4, 40);
        public static SocialSeasonResult Shown { get; private set; }
        public static int HoverIndustry { get; private set; } = -1;
        public static int HoverPlayer { get; private set; } = -1;
        public static OwnerRecord HoverOwner { get; private set; }
        public static OwnerRecord[] OwnerEvidence { get; private set; }=Array.Empty<OwnerRecord>();
        public sealed class OwnerRecord { public string name, company, industry, note, source; public int asOfYear; }
        sealed class OwnerFile { public OwnerRecord[] owners; }
        readonly List<(MeshRenderer renderer, LandGroup group)> renderers = new List<(MeshRenderer, LandGroup)>();
        readonly List<(TextMeshPro text, LandGroup group)> labels = new List<(TextMeshPro, LandGroup)>();
        readonly List<(Vector3 at, OwnerRecord owner)> crowns = new List<(Vector3, OwnerRecord)>();
        readonly List<Mesh> meshes = new List<Mesh>();
        OwnerRecord[] owners = Array.Empty<OwnerRecord>();
        LandSnapshot snapshot;
        GameObject content;
        int selected = -2, roundVersion = -1;
        /// <summary>How far a flow's pulse brightens a line (1 = the shader's fourfold): a sheen, under the bloom (a pulse four
        /// times as bright would bloom the hues of the roots, the clouds, the ties and the mind's drives to white).</summary>
        const float Pulse=.2f;
        /// <summary>The gold pool's name, shown beside the white cloud of attention (Tick), not by its group's rule, its font
        /// material drawn after the hills and its plate's material.</summary>
        TextMeshPro capital; Material capitalText, capitalPlate;
        /// <summary>Where the heading ends, which upright the name of the top 1% stands under.</summary>
        UI.HudBlocks heading;
        /// <summary>Where the pool's name stands (world) and how large its plate is, while it is shown: the attention view's
        /// words keep clear of it.</summary>
        internal static bool CapitalShown(out Vector3 at, out Vector2 size)
        {
            TextMeshPro t = Current != null && instance ? instance.capital : null;
            bool shown = t && t.gameObject.activeInHierarchy;
            at = shown ? t.transform.position : default;
            size = shown ? Vector2.Scale(instance.capitalSize, t.transform.lossyScale) : default;
            return shown;
        }
        static HillLandscapeLayer instance; Vector2 capitalSize;
        float lastClick=-10;int lastPlayer=-1;
        /// <summary>The layers view names this many industries at first sight, the largest; the one whose summit the pointer
        /// comes within <see cref="NearPx"/> of (px at 1080 lines) is named too. The class view names the valley floor.</summary>
        const int NamedHills=8; const float NearPx=70;
        const string NamedView="landscape", ClassView="people", SupplyView="roots";
        readonly List<int> bySize=new List<int>(); readonly List<HillLabel> hillNames=new List<HillLabel>(NamedHills+1);
        string namedIn; int nearHill=-1, extraHill=-1;
        Vector2 pressed;
        SocialSeasonResult userSeason;
        /// <summary>The season the roads show: the one a betrayal here ran, else the view's.</summary>
        SocialSeasonResult Season => userSeason ?? (LandView.ShowBetrayal ? LandService.Betrayal(false) ?? snapshot.Society : snapshot.Society);
        int hoverTie=-1;
        LandFrame frame;
        static readonly Color Gold = new Color(1, .73f, .22f), Blue = new Color(.36f, .72f, 1),
            Rose = new Color(1, .36f, .52f), Ice = new Color(.6f, .86f, 1), Steel = new Color(.36f, .44f, .52f);
        /// <summary>The emphasis key of each group the layer draws, by LandGroup (EmphasisTable's hills rows: its alpha in every
        /// view, the mind view's and the encounters' rules included; -1 for a group it does not draw), and the highlight id of
        /// its meshes.</summary>
        static readonly int[] Keys=GroupKeys();
        static int[] GroupKeys()
        {
            var k=new int[(int)LandGroup.Count];for(int g=0;g<k.Length;g++)k[g]=-1;
            k[(int)LandGroup.Roots]=EconomyEmphasis.Key("hills.roots");
            k[(int)LandGroup.Towers]=EconomyEmphasis.Key("hills.towers");k[(int)LandGroup.Crown]=EconomyEmphasis.Key("hills.crown");
            k[(int)LandGroup.Dots]=EconomyEmphasis.Key("hills.family");k[(int)LandGroup.CapitalFlows]=EconomyEmphasis.Key("hills.investment");
            k[(int)LandGroup.Pools]=EconomyEmphasis.Key("hills.pool");k[(int)LandGroup.Mirages]=EconomyEmphasis.Key("hills.mind");
            k[(int)LandGroup.Ties]=EconomyEmphasis.Key("hills.ties");
            return k;
        }
        static float Id(LandGroup g)=>EconomyEmphasis.Id(Keys[(int)g]);

        public override void Prepare(GraphContext ctx)
        {
            snapshot = ctx.Shared<LandSnapshot>(LandService.SharedKey);
            var file = JsonConvert.DeserializeObject<OwnerFile>(ctx.Text("Data/economy/hill-owners") ?? "{}");
            owners = file?.owners ?? Array.Empty<OwnerRecord>();OwnerEvidence=owners;
        }
        public override void Upload(GraphContext ctx)
        {
            frame = EconomyStage.Land(); frame.Place(transform);
            Rebuild(snapshot);
            LandService.Changed += Rebuild;
        }
        void Rebuild(LandSnapshot next)
        {
            if(next!=snapshot)userSeason=null;
            HillRebuilds.Use();
            Clear(); snapshot = next;
            if (next?.Players?.Players == null) return;
            Current = new HillLandscape(next);
            content = new GameObject("Hill landscape"); content.transform.SetParent(transform, false);
            Terrain(); Owners(); Inhabitants(); Money(); Sizes();
            // the ties (seen in the society views) are drawn by Tick in the next free frame (HillRebuilds): with them the
            // swap's frame was the longest of the landscape's; until then Shown is still the last season (readers check its year)
            roundVersion=-1;
            selected = EconomyState.SelectedPlayer;
            LandService.ReportReady(nameof(HillLandscapeLayer), next.Version);
            Debug.Log("[Why] Hills " + next.Year + ": " + Current.Hills.Length + " industries; " +
                Current.People.Length + " players; crest " + Current.Year + " at z " + Current.CrestZ.ToString("F1", LandFacts.Ci) +
                ", value width " + Current.CrestValueWidth.ToString("F1", LandFacts.Ci) + " (bands " + Current.CrestBands().ToString("F1", LandFacts.Ci) + "); named ownership rings " + crowns.Count + "; group portfolios and psychological motives are model assumptions.");
        }
        void Terrain()
        {
            // The wave's terrain (strata, ridges along time, the crest's cut face) is drawn by HillWaveLayer; this layer
            // lays the measured input-output purchases over it.
            SupplyRoads();
        }
        /// <summary>The widest purchases of one industry from another, as roads over the land from the buyer's summit to the
        /// seller's (the light runs with the money). Where two industries buy from each other, the second road lies a little
        /// way back along the ridges.</summary>
        CutPiece supplies; readonly Bands supplyRoads=new Bands(); readonly Cut supplyCut=new Cut{Fill=.6f};
        /// <summary>The industries those roads join, the most money first: the supply chains view names them.</summary>
        readonly List<int> joined=new List<int>();
        const int SupplyMost=20, SupplyNamed=10, SupplyPriced=3;
        /// <summary>The purchases drawn and undrawn, the largest first, the road the pointer is on and its words.</summary>
        readonly List<(int buyer,int seller,double value)> purchases=new List<(int,int,double)>();
        readonly List<HillLabel> roadWords=new List<HillLabel>(1);
        readonly object roadNames=new object();
        int roadUnder=-1, roadNamed=-1;
        /// <summary>How many of the purchases are roads, how much of the money between industries they carry (of 100) and the
        /// year of the accounts.</summary>
        public static (int roads,int of100,int year) Supplies { get; private set; }
        void SupplyRoads()
        {
            var data=LandService.Model.Data;var io=data.Circuit?.Io;
            supplyRoads.Clear();joined.Clear();
            var bought=purchases;bought.Clear();
            if(io!=null)foreach(var edge in io.Flows())
            {
                var seller=data.IndustryById(edge.from);var buyer=data.IndustryById(edge.to);
                if(seller!=null&&buyer!=null&&seller.Index!=buyer.Index&&edge.value>0)bought.Add((buyer.Index,seller.Index,edge.value));
            }
            foreach(var (buyer,seller,value) in bought)
            {
                Vector3 back=Vector3.back*(buyer>seller?3:0);
                Vector3 from=Port(Current.Hills[buyer].Summit+back),to=Port(Current.Hills[seller].Summit+back);
                // the pieces take their colours as linear light: the palette's own would come out pale
                supplyRoads.Add(Bands.Pair(buyer,seller),0,from,to,value,HillPresets.Amber.linear);
            }
            var look=Bands.Look.Usual;look.Most=SupplyMost;look.Widest=3.4f;look.Narrowest=.8f;look.Points=false;look.Rise=3;look.Arch=.22f;
            supplyCut.Clear();supplyRoads.Fill(supplyCut,Current,look);
            Supplies=(supplyRoads.Count,Mathf.RoundToInt(100*supplyRoads.Drawn),io?.Year??0);
            bought.Sort((a,b)=>b.value.CompareTo(a.value));
            var money=new double[data.Industries.Count];
            for(int k=0;k<supplyRoads.Count&&k<bought.Count;k++){money[bought[k].buyer]+=bought[k].value;money[bought[k].seller]+=bought[k].value;}
            for(int i=0;i<money.Length;i++)if(money[i]>0)joined.Add(i);
            joined.Sort((a,b)=>money[b].CompareTo(money[a]));
            if(joined.Count>SupplyNamed)joined.RemoveRange(SupplyNamed,joined.Count-SupplyNamed);
            if(supplies==null)supplies=new CutPiece(content.transform,"Supply roads",null,Cut.Ground());
            supplyCut.Into(supplies.Mesh,2000);
        }
        /// <summary>Where a road of purchases starts or ends: on the land over a hill's summit (government's summits lie in
        /// the bedrock, so theirs is the land above them).</summary>
        static Vector3 Port(Vector3 summit)=>new Vector3(summit.x,Current.Ground(summit.x,summit.z)+.5f,summit.z);
        /// <summary>The industries above the bedrock, the largest first.</summary>
        void Sizes()
        {
            foreach(var h in Current.Hills)if(h.Tier>0)bySize.Add(h.Industry);
            bySize.Sort((a,b)=>snapshot.Land.Sectors[b].ValueAdded.CompareTo(snapshot.Land.Sectors[a].ValueAdded));
        }
        /// <summary>The names on the land, through the label system so that none lies on another; set only when the view
        /// changes or the pointer comes to a hill that has no name yet (moving past named ones leaves them where they stand).
        /// The layers view names the largest industries, the supply chains view those its roads join.</summary>
        void NameHills(string view)
        {
            var list=view==SupplyView?joined:bySize;
            int named=view==SupplyView?joined.Count:Math.Min(NamedHills,bySize.Count);
            int extra=(view==NamedView||view==SupplyView)&&nearHill>=0&&!(list.IndexOf(nearHill)>=0&&list.IndexOf(nearHill)<named)?nearHill:-1;
            string now=view==NamedView?NamedView:view==ClassView?ClassView:view==SupplyView?SupplyView:null;
            if(now==namedIn&&extra==extraHill)return;
            namedIn=now;extraHill=extra;
            if(now==null){HillLabels.Clear(this);return;}
            hillNames.Clear();
            if(now==ClassView)
                // government's hills lie in the bedrock: those it pays stand on the valley floor in front of the hillside
                hillNames.Add(new HillLabel
                {
                    Text="VALLEY FLOOR · paid by government: public servants,\nSocial Security retirees, the safety net",
                    At=new Vector3(HillLandscape.FootX-7,2.2f,Current.CrestZ-7),OnTop=true,
                    PixelOffset=new Vector2(-230,0),Fallbacks=new[]{Vector2.zero},   // left of the retirees' road where there is room
                    Plate=EconomyStyle.Roles.Encoded(EconomyStyle.Roles.InkBacking),
                });
            else
            {
                for(int k=0;k<named;k++)hillNames.Add(HillName(list[k],k));
                if(extra>=0)hillNames.Add(HillName(extra,-1));
                // the widest roads say what they carry without being asked
                if(now==SupplyView)for(int k=0;k<SupplyPriced&&k<purchases.Count;k++)
                    if(supplyRoads.Told(Bands.Pair(purchases[k].buyer,purchases[k].seller),out Vector3 at,out double value))
                        hillNames.Add(new HillLabel{Text=LandFacts.Money(value)+" a year",At=at,Role=LabelRole.Title,SizePx=15,Rank=3000,OnTop=true,
                            Plate=EconomyStyle.Roles.Encoded(EconomyStyle.Roles.InkBacking)});
            }
            HillLabels.Set(this,hillNames);
        }
        /// <summary>The road of purchases under the pointer says who buys what from whom.</summary>
        void NameRoad()
        {
            if(roadUnder==roadNamed)return;
            roadNamed=roadUnder;
            if(roadUnder<0||!supplyRoads.Told(roadUnder,out Vector3 at,out double value)){HillLabels.Clear(roadNames);return;}
            var industries=LandService.Model.Data.Industries;
            roadWords.Clear();
            roadWords.Add(new HillLabel{Text="<b>"+industries[roadUnder/4096].Name+"</b> buys "+LandFacts.Money(value)+" a year\nfrom <b>"+industries[roadUnder%4096].Name+
                "</b> ("+Supplies.year+")",At=at,Role=LabelRole.Title,SizePx=15,Rank=4000,OnTop=true,Undimmed=true,PixelOffset=new Vector2(0,26),
                Plate=EconomyStyle.Roles.Encoded(EconomyStyle.Roles.InkBacking)});
            HillLabels.Set(roadNames,roadWords);
        }
        /// <summary>One industry's name over its summit; the pointed one (rank -1) goes before all others.</summary>
        HillLabel HillName(int industry,int rank)=>new HillLabel
        {
            // the government's hills lie in the bedrock: named over the land above them, so it is said
            Text=LandService.Model.Data.Industries[industry].Name+(namedIn==SupplyView&&Current.Hills[industry].Tier==0?"\n(in the bedrock)":""),
            At=(namedIn==SupplyView?Port(Current.Hills[industry].Summit):Current.Hills[industry].Summit)+Vector3.up*1.2f,
            // of the same part as the moments' names over their plates, so that the hills' names stand first and do not jump
            // when a plate is pointed at
            Part=namedIn==NamedView?"moments.names":null,Role=LabelRole.Name,Rank=rank<0?2000:1000-rank,OnTop=true,
            Plate=EconomyStyle.Roles.Encoded(EconomyStyle.Roles.InkBacking),PixelOffset=new Vector2(0,14),
            // a name stays by its hill: in the layers view two small steps and no more
            Fallbacks=namedIn==NamedView?new[]{new Vector2(0,26),new Vector2(0,38)}:new[]{new Vector2(0,36),new Vector2(0,58),new Vector2(0,80)},
        };
        void Owners()
        {
            // Hilltop halos are drawn by HillCaptureLayer, sized by the owners' surplus households' spending generates.
            var architecture=new LineMeshBuilder();var glow=new LineMeshBuilder();
            int seat=0;
            foreach(OwnerRecord owner in owners)
            {
                if(snapshot.Year<owner.asOfYear)continue;
                var industry=LandService.Model.Data.IndustryById(owner.industry);if(industry==null)continue;
                Vector3 at=Current.Hills[industry.Index].Surface((seat++%2==0?0:Mathf.PI),.30f)+Vector3.up*.15f;
                crowns.Add((at,owner));
                // The crown is an atmospheric ring of concentrated claims, never a literal royal object (in its gold, below
                // the bloom: bloom is left to what is hovered or selected).
                for(int band=0;band<3;band++)
                {
                    var ring=new Vector3[49];
                    for(int j=0;j<ring.Length;j++){float a=j*Mathf.PI/24;ring[j]=at+new Vector3(Mathf.Cos(a)*(.9f+band*.18f),.4f+band*.12f,Mathf.Sin(a)*(.9f+band*.18f));}
                    glow.AddPolyline(ring,WithAlpha(Gold,.9f-band*.25f),2.2f-band*.5f,0,Id(LandGroup.Crown));
                }
                Label(owner.name+" · voting control of "+owner.company,at+Vector3.up*1.6f,LandGroup.Crown,.20f,Gold);
            }
            Lines(architecture,LandGroup.Towers);
            Lines(glow,LandGroup.Crown,true);
        }
        void GroundFlow(LineMeshBuilder builder,Vector3 a,Vector3 b,Color color,float width)
        {
            var points=new LinePoint[65];
            for(int k=0;k<points.Length;k++)
            {
                float t=k/64f;Vector3 p=Vector3.Lerp(a,b,t);
                p.x+=Mathf.Sin(t*Mathf.PI*2)*.5f*Mathf.Sin(t*Mathf.PI);
                p.y+=Mathf.Sin(t*Mathf.PI)*.45f;points[k]=new LinePoint(p,color,width);
            }
            builder.AddFlowPath(points,0,.3f);Arrow(builder,points[59].Data,points[61].Data,color);
        }
        void Inhabitants()
        {
            var people = new LineMeshBuilder(); var clouds = new LineMeshBuilder(); var kin = new LineMeshBuilder();
            var cloudFill = new SurfaceMeshBuilder();
            var players = snapshot.Players.Players;
            double[][] mix = null;   // the all-sector ownership mix, for the cloud's players (computed once)
            for (int i = 0; i < players.Length; i++)
            {
                Player p = players[i]; Vector3 at = Current.People[i];
                Color color = Current.Cloud[i] || p.Group == Group.Owners ? Gold : Blue;
                Ring(people, at, .17f + .025f * Mathf.Sqrt(p.Adults.Length), color,1.4f);
                people.AddSegment(at,at+Vector3.up*.65f,color,1.5f,0,0);
                Ring(people,at+Vector3.up*.78f,.12f,color,1.3f,true);
                for(int a=0;a<p.Adults.Length;a++)
                {
                    float phase=a*2.399963f,rad=.06f*Mathf.Sqrt(a+1);
                    Vector3 dot=at+new Vector3(Mathf.Cos(phase)*rad,.05f,Mathf.Sin(phase)*rad);
                    people.AddSegment(dot,dot+Vector3.up*.07f,WithAlpha(color,.75f),1.2f,0,0);
                }
                // Small satellites are individual representative lifelines, each standing for 100,000 people.
                for (int c = 0; c < p.Children.Length; c++)
                {
                    float a = c * 2.399963f; float r = .06f * Mathf.Sqrt(c + 1);
                    Vector3 child = at + new Vector3(Mathf.Cos(a)*r,.01f,Mathf.Sin(a)*r);
                    kin.AddSegment(at,child,WithAlpha(Blue,.45f),.65f,0,0);
                    Ring(kin,child,.035f,Blue,.8f);
                }
                if (Current.Cloud[i])
                {
                    for (int c = 0; c < 4; c++)
                    {
                        Vector3 center=at+new Vector3((c-1.5f)*.9f,-.10f,Mathf.Sin(c)*.6f);
                        var inner=new Vector3[49];var edge=new Vector3[49];
                        for(int j=0;j<=48;j++){float a=j*Mathf.PI/24;inner[j]=center;edge[j]=center+new Vector3(Mathf.Cos(a)*1.3f,0,Mathf.Sin(a)*.9f);}
                        cloudFill.AddBand(inner,edge,new[]{(Color32)WithAlpha(Gold,.22f)},new[]{(Color32)WithAlpha(Gold,0)},Id(LandGroup.Crown));
                        if(c==1)clouds.AddPolyline(edge,WithAlpha(Gold,.32f),1.2f,0,Id(LandGroup.Crown));
                    }
                    // All-sector ownership mix: the proxy comes from distributional capital-income weights.
                    mix ??= CapitalSources.Mix(LandService.Model.Data, snapshot.Year);
                    for (int h = 0; h < Current.Hills.Length; h++)
                        if (mix[3][h] > .07) Flow(clouds,Id(LandGroup.Crown),Current.Hills[h].Summit,at,WithAlpha(Gold,.08f),.8f,2);
                }
            }
            Lines(clouds,LandGroup.Crown,true);
            Surface(cloudFill,LandGroup.Crown);
            FamilyFlows();
        }
        void FamilyFlows()
        {
            var links = new LineMeshBuilder(); var sim = LandService.Population?.Sim;
            if (sim == null) return;
            var lives = LandService.Model.Lives;
            // only a selected player's family is drawn: with none selected the population need not be walked
            if (EconomyState.SelectedPlayer >= 0) foreach (var child in sim.People)
            {
                if (!lives.TryGet(child.Index,snapshot.Year,out PersonYear r)) continue;
                int target = snapshot.Players.PlayerOfPerson[child.Index];
                if (target < 0) continue;
                int parent = child.Mother >= 0 ? child.Mother : child.Father;
                if (parent < 0) continue;
                int source = snapshot.Players.PlayerOfPerson[parent];
                if (r.FamilyDependent && r.SupportParent >= 0) source=snapshot.Players.PlayerOfPerson[r.SupportParent];
                if (EconomyState.SelectedPlayer < 0 || source != EconomyState.SelectedPlayer && target != EconomyState.SelectedPlayer) continue;
                if (source >= 0 && source != target && r.FamilyDependent)
                    Flow(links,Id(LandGroup.Dots),Current.People[source],Current.People[target],WithAlpha(Blue,.22f),.7f,.35f);
                if (r.Inherited > 0)
                {
                    // The lives record aggregates spouse and parent estates: don't invent a specific donor.
                    Vector3 a = Current.People[target]+Vector3.up*2;
                    Flow(links,Id(LandGroup.Dots),a,Current.People[target],WithAlpha(Gold,.8f),1.2f,.4f);
                }
            }
            Lines(links,LandGroup.Dots,true);
        }
        void Money()
        {
            // Investment: the owners' pool in the clouds sends part of its surplus back down to the hills as new capital.
            // Household rivers (HillActivityLayer) and the split of value at each market (HillCaptureLayer) are drawn there.
            var flows = new LineMeshBuilder(); var pools = new LineMeshBuilder();
            Vector3 cloud = Current.CloudCenter;
            foreach (IndustryHill hill in Current.Hills)
            {
                double investment = snapshot.Money.InvestmentBySector[hill.Industry];
                if (investment <= 0 || hill.Tier == 0) continue;
                Vector3 halo = Current.Halo(hill.Industry);
                var points = new LinePoint[25];
                for (int k = 0; k < points.Length; k++)
                {
                    float t = k / 24f; Vector3 p = Vector3.Lerp(cloud, halo, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 6;
                    points[k] = new LinePoint(p, WithAlpha(Gold, .5f), .8f + (float)Math.Sqrt(investment) * .06f);
                }
                flows.AddFlowPath(points, Id(LandGroup.CapitalFlows), .4f);
            }
            Ring(pools, cloud, 6, WithAlpha(Gold, .35f), 1.4f, id: Id(LandGroup.Pools));
            Label("INVESTMENT\nowners' saving sent back down as new capital", cloud + Vector3.up * 5, LandGroup.CapitalFlows, .25f, Gold);
            // The gold pool is named wherever the white cloud of attention floats beside it, so the most-followed are never
            // read as the 1% (Tick shows it and keeps it legible from any distance).
            capital = Label("<b>CAPITAL</b> · the top 1%\n<size=70%>their claims on every hill</size>", cloud + Vector3.up * 8, LandGroup.Crown, .6f, Gold, false);
            // drawn after the hills (queue 3252), so the gold lines converging on the pool do not draw over its name, on a dark
            // plate, so the attention cloud's stars behind it (the overview's pose) do not show between its letters (.9, the
            // rule for plates over bloomed marks: at .75 a quarter of the stars still crossed "the top 1%")
            if (capital.fontSharedMaterial != null) { capitalText = new Material(capital.fontSharedMaterial) { renderQueue = 3252 }; capital.fontSharedMaterial = capitalText; }
            CapitalPlate();
            Lines(flows,LandGroup.CapitalFlows,true); Lines(pools,LandGroup.Pools);
        }
        /// <summary>A dark plate behind the pool's name, the label system's margin (.35 em sideways, .12 em above and below)
        /// around its text: drawn after the hills and before its raised text (queue 3251), shown and scaled with the name.</summary>
        void CapitalPlate()
        {
            // TextMeshPro sets 2.4 local units per em at its font size 24
            Vector2 half = (capital.GetPreferredValues(capital.text) + new Vector2(.7f, .24f) * 2.4f) * .5f;
            instance = this; capitalSize = half * 2;
            var b = new SurfaceMeshBuilder();
            b.AddBand(new[] { new Vector3(-half.x, -half.y, 0), new Vector3(half.x, -half.y, 0) }, new[] { new Vector3(-half.x, half.y, 0), new Vector3(half.x, half.y, 0) },
                new[] { (Color32)WithAlpha(GraphStyle.Background, .9f) }, 0, 1);
            Mesh mesh = b.ToMesh("Capital plate"); meshes.Add(mesh);
            capitalPlate = GraphMaterials.Raw(GraphMaterials.Surface(Color.white, 1, 3251)); capitalPlate.SetFloat("_EdgeSoft", 0);
            AddMesh("Capital plate", mesh, capitalPlate).transform.SetParent(capital.transform, false);
        }
        /// <summary>The ties between the groups of the hills, those between the same two hills as one road; where one group
        /// betrays another, those two have a road of their own, wider and higher than the rest, with a white stone at each
        /// end, and the others are muted so that it is found at a glance.</summary>
        const int CheatRoad=-2;
        /// <summary>The chosen meeting as the roads were last cut: its road stands pale, so that a click is seen.</summary>
        int markedTie=-1;
        CutPiece ties; readonly Bands tieRoads=new Bands(), cheatRoad=new Bands(); readonly Cut tieCut=new Cut();
        /// <summary>For each road of ties the meeting that weighs most in it: what a click on the road chooses.</summary>
        readonly Dictionary<int,int> tieOf=new Dictionary<int,int>();
        /// <summary>How much of all the meetings between hills the roads carry, of 100, and in how many roads.</summary>
        public static (int roads,int of100) Ties { get; private set; }
        readonly List<HillLabel> tieNames=new List<HillLabel>(1); (int,int) namedTie=(-1,0); string tieView;
        readonly List<HillLabel> cheatNames=new List<HillLabel>(2); Vector3 cheats,cheated; int cheatFrom=-1,cheatTo=-1; int namedCheat=-1;
        void Social()
        {
            var season = Season;
            Shown=season;
            if (season == null) return;
            int round = Mathf.Clamp(LandView.Round,0,season.Rounds);
            var cheat=season.Incident;
            tieRoads.Clear();cheatRoad.Clear();tieOf.Clear();
            markedTie=EconomyState.SelectedTie;
            int marked=markedTie>=0&&markedTie<season.PairA.Length?Bands.Pair(Current.IndustryOf[season.PairA[markedTie]],Current.IndustryOf[season.PairB[markedTie]],false):-1;
            // each road joins the two groups that meet most between its two hills, so that it begins and ends at a stone
            for (int pass=0;pass<2;pass++)
            for (int e=0;e<season.PairA.Length;e++)
            {
                int a=season.PairA[e],b=season.PairB[e];
                float c=(season.CoopAB[round][e]+season.CoopBA[round][e])*.5f;
                if (cheat is Incident pair && (a==pair.From&&b==pair.To || a==pair.To&&b==pair.From))
                {
                    if(pass==0)continue;
                    // rose as long as either of the two cheats
                    float least=Mathf.Min(season.CoopAB[round][e],season.CoopBA[round][e]);
                    cheatRoad.Add(CheatRoad,0,Current.People[pair.From],Current.People[pair.To],1,Color.Lerp(Rose,Blue,least*least).linear);
                    tieOf[CheatRoad]=e;
                    continue;
                }
                if (EconomyState.SelectedPlayer >= 0 && a != EconomyState.SelectedPlayer && b != EconomyState.SelectedPlayer) continue;
                if (season.Exposure[round][e] < .08f) continue;
                int from=Current.IndustryOf[a],to=Current.IndustryOf[b];if(from==to)continue;
                int road=Bands.Pair(from,to,false);
                if(pass==0)
                {
                    if(!tieOf.TryGetValue(road,out int most)||season.Exposure[round][e]>season.Exposure[round][most])tieOf[road]=e;
                    continue;
                }
                int top=tieOf[road];a=season.PairA[top];b=season.PairB[top];
                if(Current.IndustryOf[a]>Current.IndustryOf[b]){int swap=a;a=b;b=swap;}
                Color colour=Color.Lerp(Rose,Blue,c).linear;
                // beside a betrayal the roads that still cooperate step back, so that the cheated pair is found first and
                // a road that turns rose is still seen
                if(road==marked)colour=Color.Lerp(colour,HillPresets.White.linear,.55f);
                else if(cheat.HasValue)colour*=Mathf.Lerp(.6f,.25f,Mathf.InverseLerp(.3f,.7f,c));
                tieRoads.Add(road,0,Current.People[a],Current.People[b],season.Exposure[round][e],colour);
            }
            var look=Bands.Look.Usual;look.Most=24;look.Widest=3.2f;look.Points=false;look.Rise=2;look.Arch=.16f;
            look.Light=cheat.HasValue?.15f:.5f;
            tieCut.Clear();tieCut.Fill=cheat.HasValue?.2f:.4f;tieRoads.Fill(tieCut,Current,look);
            Ties=(tieRoads.Count,Mathf.RoundToInt(100*tieRoads.Drawn));
            cheatFrom=cheat?.From??-1;cheatTo=cheat?.To??-1;
            if(cheat.HasValue)
            {
                look.Widest=5;look.Rise=24;look.Arch=.3f;look.Light=1;
                tieCut.Fill=.85f;cheatRoad.Fill(tieCut,Current,look);
                cheats=Current.People[cheatFrom]+Vector3.up*3;cheated=Current.People[cheatTo]+Vector3.up*3;
                Color white=HillPresets.White.linear;
                tieCut.Stone(cheats,3.2f,white);tieCut.Stone(cheated,3.2f,white);
            }
            if(ties==null)ties=new CutPiece(content.transform,"Ties",null,Cut.Ground());
            tieCut.Into(ties.Mesh,2000);
            roundVersion=LandView.RoundVersion;
        }
        /// <summary>The two of a betrayal by name, at their stones; set only when the pair or the view changes.</summary>
        void NameCheat(bool show,CameraRig rig)
        {
            show&=cheatFrom>=0;
            int of=show?cheatFrom*4096+cheatTo:-1;
            if(of==namedCheat)return;
            namedCheat=of;
            if(!show){HillLabels.Clear(cheatNames);return;}
            cheatNames.Clear();
            // the two stand close: their names go to either side, so that neither covers the road between them
            var view=rig.Cam;
            bool first=view.WorldToScreenPoint(frame.World(cheats)).x<=view.WorldToScreenPoint(frame.World(cheated)).x;
            cheatNames.Add(Named("Cheats its partner",cheatFrom,cheats,first?-1:1,1));
            cheatNames.Add(Named("Trusted it",cheatTo,cheated,first?1:-1,0));
            HillLabels.Set(cheatNames,cheatNames);
            HillLabel Named(string what,int player,Vector3 at,int side,int rank)
            {
                return new HillLabel
                {
                    Text="<b>"+what+"</b> in the simulation\n"+Who(player),At=at,Role=LabelRole.Name,Rank=3000+rank,OnTop=true,Part="hills.ties",
                    Plate=EconomyStyle.Roles.Encoded(EconomyStyle.Roles.InkBacking),PixelOffset=new Vector2(side*190,0),Edge=20,
                    // a long name near the edge steps back toward its stone; the last three turn it inward, for a narrow
                    // screen whose edge the stone stands near
                    Fallbacks=new[]{new Vector2(side*190,56),new Vector2(side*190,-56),new Vector2(side*160,0),new Vector2(0,side*70),new Vector2(-side*190,0),new Vector2(-side*190,56),new Vector2(-side*190,-56)},
                };
            }
        }
        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (Current == null || snapshot == null) return;
            // the mind shows nothing of the land: its marks for a newly chosen group wait until the land is seen again
            if (selected != EconomyState.SelectedPlayer && LandView.PresetId != "mind") { Rebuild(snapshot); return; }
            if ((roundVersion != LandView.RoundVersion || markedTie != EconomyState.SelectedTie) && HillRebuilds.Take()) Social();
            int incident=EconomyState.TakeIncident();
            if(incident>=0&&incident<snapshot.Society.PairA.Length)
            {
                userSeason=SocialSeason.Run(LandService.Model.Data,snapshot.Land,snapshot.Players,EconomyState.Social,snapshot.Year,
                    new Incident{Round=Mathf.Min(snapshot.Society.Rounds,LandView.Round+1),From=snapshot.Society.PairA[incident],To=snapshot.Society.PairB[incident]});
                Social();
                if(LandView.Round>=snapshot.Society.Rounds)LandView.Replay();else LandView.Play(true);
            }
            bool mind=LandView.PresetId=="mind", social=LandView.PresetId=="society"||LandView.PresetId=="betrayal";
            foreach (var entry in renderers) EconomyEmphasis.Apply(entry.renderer,Keys[(int)entry.group]);
            ties?.Follow(Keys[(int)LandGroup.Ties]);supplies?.Follow(Keys[(int)LandGroup.Roots]);
            string view=LandView.PresetId;
            foreach (var entry in labels)
            {
                // a word stands only where the part it names is drawn
                bool show=!mind && !social && (entry.group==LandGroup.Crown ? view=="capture" : view=="rivers")
                    && EconomyEmphasis.Get(Keys[(int)entry.group])>.05f;
                entry.text.gameObject.SetActive(show);
                if (show) entry.text.transform.rotation=rig.Cam.transform.rotation;
            }
            // The top 1% are named where their stones are seen, in the class view, at about 11 px capitals from any distance.
            if (capital)
            {
                bool show=view==ClassView;
                capital.gameObject.SetActive(show);
                if (show)
                {
                    capital.transform.localPosition=Current.CloudCenter+Vector3.up*8;
                    capital.transform.rotation=rig.Cam.transform.rotation;
                    capital.transform.localScale=Vector3.one*Mathf.Max(.45f,Vector3.Distance(rig.Cam.transform.position,capital.transform.position)*.005f);
                    // upright the stones are near each other: over them the name lay under one, so it stands at their right,
                    // where the "What if?" button is not
                    if (ScreenLayout.IsPortrait) capital.transform.position += rig.Cam.transform.right * (HillLandscape.CloudReach + capitalSize.x * .55f * capital.transform.lossyScale.x);
                    // and the clouds stand high: it steps down from under the heading (which the tour puts aside)
                    if (ScreenLayout.IsPortrait && !GraphRoot.Instance.TourActive)
                    {
                        heading ??= new UI.HudBlocks(GraphRoot.Instance);
                        Vector3 at = capital.transform.position;
                        float pixels = rig.PixelsPerUnit(at), half = (capital.preferredHeight + .24f * 2.4f) * .5f * capital.transform.lossyScale.y * pixels;
                        float over = heading.HeadingFoot + 12 - (Screen.height - rig.Cam.WorldToScreenPoint(at).y - half);
                        if (over > 0 && pixels > 0) capital.transform.position -= rig.Cam.transform.up * (over / pixels);
                        // the narrow land of early years stands further right: there it steps in from the screen's side
                        float past = rig.Cam.WorldToScreenPoint(at).x + capitalSize.x * .5f * capital.transform.lossyScale.x * pixels - rig.Cam.pixelWidth * (1 - 20f / 1080);
                        if (past > 0 && pixels > 0) capital.transform.position -= rig.Cam.transform.right * (past / pixels);
                    }
                }
            }
            Pick(rig.Cam,mind);
            NameRoad();
            NameHills(view);
            NameCheat(social,rig);
            NameTie(social,view);
        }
        /// <summary>The road clicked says which two groups it joins and how often they cooperate; Escape lets it go, and so
        /// does leaving the view it was clicked in.</summary>
        void NameTie(bool social,string view)
        {
            var season=Season;
            int tie=EconomyState.SelectedTie;
            if(tie>=0&&tieView!=null&&view!=tieView||tie>=0&&social&&UnityEngine.InputSystem.Keyboard.current is { } keys&&keys.escapeKey.wasPressedThisFrame&&!Why.UI.HudKit.TypingInField())
            {
                EconomyState.SetSelection(EconomyState.SelectedPlayer,EconomyState.SelectedTower,-1);
                tie=-1;
            }
            tieView=social?view:null;
            bool show=social&&tie>=0&&season!=null&&tie<season.PairA.Length;
            (int,int) of=show?(tie,LandView.RoundVersion):(-1,0);
            if(of==namedTie)return;
            namedTie=of;
            if(!show){HillLabels.Clear(tieNames);return;}
            int a=season.PairA[tie],b=season.PairB[tie],round=Mathf.Clamp(LandView.Round,0,season.Rounds);
            float often=(season.CoopAB[round][tie]+season.CoopBA[round][tie])*.5f;
            Vector3 from=Current.People[a],to=Current.People[b];
            tieNames.Clear();
            tieNames.Add(new HillLabel
            {
                Text=Who(a).Replace("\n"," · ")+"\n"+Who(b).Replace("\n"," · ")+"\n<b>cooperate in "+Mathf.RoundToInt(100*often)+" of 100 meetings</b> (simulated)",
                At=(from+to)*.5f+Vector3.up*(2+.16f*Vector3.Distance(from,to)),Role=LabelRole.Name,Rank=3002,OnTop=true,Part="hills.ties",
                Plate=EconomyStyle.Roles.Encoded(EconomyStyle.Roles.InkBacking),
                Fallbacks=new[]{new Vector2(0,56),new Vector2(0,-56),new Vector2(220,0),new Vector2(-220,0)},
            });
            HillLabels.Set(tieNames,tieNames);
        }
        /// <summary>A group of households as a plate names it: its kind, its party where one holds it, and the industry that
        /// pays it.</summary>
        string Who(int player)
        {
            Player p=snapshot.Players.Players[player];
            var data=LandService.Model.Data;
            int party=SocialSeason.Majority(p);
            return data.GroupsFile.Groups[(int)p.Group].Name+(party==0?", Democrats":party==1?", Republicans":"")+(p.Anchor>=0?"\n"+data.Industries[p.Anchor].Name:"");
        }
        void Pick(Camera camera,bool mind)
        {
            HoverIndustry=HoverPlayer=hoverTie=nearHill=roadUnder=-1; HoverOwner=null;
            // the families' view and the ladder of who moved hide the hills: nothing of them answers there
            if(!PointerInput.Available||mind||LandView.PresetId is "section" or "mobility"||UI.HillExplorer.Depth>=3||EventSystem.current&&EventSystem.current.IsPointerOverGameObject())return;
            Vector2 pointer=PointerInput.Position; float best=18*camera.pixelHeight/1080f;
            var moving=HillActivityLayer.Positions;
            for(int i=0;i<(moving?.Length??Current.People.Length);i++)
            {
                Vector3 screen=camera.WorldToScreenPoint(frame.World((moving!=null?moving[i]:Current.People[i])+Vector3.up*.8f));
                float d=Vector2.Distance(pointer,screen);
                if(screen.z>0&&d<best){best=d;HoverPlayer=moving!=null?i/HillActivityLayer.Subgroups:i;}
            }
            if(HoverPlayer<0)foreach(var crown in crowns)
            {
                Vector3 screen=camera.WorldToScreenPoint(frame.World(crown.at+Vector3.up*.2f));
                if(screen.z>0&&Vector2.Distance(pointer,screen)<24)HoverOwner=crown.owner;
            }
            if(HoverPlayer<0&&HoverOwner==null)for(int i=0;i<Current.Hills.Length;i++)
            {
                Vector3 screen=camera.WorldToScreenPoint(frame.World(Current.Hills[i].Summit));
                float d=Vector2.Distance(pointer,screen);
                if(screen.z>0&&d<35){HoverIndustry=i;break;}
            }
            if(HoverPlayer<0&&(LandView.PresetId=="society"||LandView.PresetId=="betrayal"))
            {
                float reach=14*camera.pixelHeight/1080f;
                int road=cheatFrom>=0?cheatRoad.Nearest(camera,frame,pointer,reach):-1;
                if(road==-1)road=tieRoads.Nearest(camera,frame,pointer,reach);
                if(road!=-1&&tieOf.TryGetValue(road,out int tie))hoverTie=tie;
            }
            if(LandView.PresetId==SupplyView)roadUnder=supplyRoads.Nearest(camera,frame,pointer,10*camera.pixelHeight/1080f);
            if(LandView.PresetId==NamedView||LandView.PresetId==SupplyView)
            {
                float within=NearPx*camera.pixelHeight/1080f;
                for(int i=0;i<bySize.Count;i++)
                {
                    Vector3 screen=camera.WorldToScreenPoint(frame.World(Current.Hills[bySize[i]].Summit));
                    float d=Vector2.Distance(pointer,screen);
                    if(screen.z>0&&d<within){within=d;nearHill=bySize[i];}
                }
            }
            if(PointerInput.PressedThisFrame)pressed=pointer;
            // a person of the attention cloud pointed at is not the group under them: a click there chooses nothing
            if(LandView.PresetId=="social"&&HillSocialLayer.HoverPerson>=0){HoverPlayer=-1;hoverTie=-1;}
            else if(PointerInput.ReleasedThisFrame&&Vector2.Distance(pressed,pointer)<5&&HoverPlayer>=0)
                {
                EconomyState.SetSelection(HoverPlayer,-1,-1);
                if(lastPlayer==HoverPlayer&&GraphTime.Now-lastClick<.35f)UI.HillExplorer.Instance?.EnterGroup(HoverPlayer);
                lastPlayer=HoverPlayer;lastClick=GraphTime.Now;
            }
            else if(PointerInput.ReleasedThisFrame&&Vector2.Distance(pressed,pointer)<5&&hoverTie>=0)
                EconomyState.SetSelection(EconomyState.SelectedPlayer,-1,hoverTie);
            else if(PointerInput.ReleasedThisFrame&&Vector2.Distance(pressed,pointer)<5&&HillWaveLayer.HoverCompany<0)
            {
                int firm=-1;float closest=22;
                for(int f=0;f<snapshot.Land.Towers.Length;f++){Vector3 screen=camera.WorldToScreenPoint(frame.World(HillActivityLayer.CompanyHalo(f)));float d=Vector2.Distance(pointer,screen);if(screen.z>0&&d<closest){closest=d;firm=f;}}
                if(firm>=0)UI.HillExplorer.Instance?.EnterCompany(firm);
                else if(HoverIndustry>=0)UI.HillExplorer.Instance?.EnterSector(HoverIndustry);
            }
        }
        MeshRenderer Lines(LineMeshBuilder b,LandGroup group,bool flow=false,bool track=true)
        {
            Mesh mesh=b.ToMesh("Hills "+group); meshes.Add(mesh);
            Material material=GraphMaterials.Raw(GraphMaterials.Line(Color.white,1,3205,false,0,flow?Pulse:0));
            if(flow){material.SetFloat("_FlowFreq",2);material.SetFloat("_FlowSpeed",.5f);}
            var r=AddMesh("Hills "+group,mesh,material); r.transform.SetParent(content.transform,false);
            if(track)renderers.Add((r,group)); return r;
        }
        void Surface(SurfaceMeshBuilder b,LandGroup group)
        {
            Mesh mesh=b.ToMesh("Hill surfaces");meshes.Add(mesh);
            var r=AddMesh("Hill surfaces",mesh,GraphMaterials.Raw(GraphMaterials.Surface(Color.white,1,3195)));
            r.transform.SetParent(content.transform,false);renderers.Add((r,group));
        }
        TextMeshPro Label(string title,Vector3 at,LandGroup group,float size,Color color,bool track=true)
        {
            var go=new GameObject(title);go.transform.SetParent(content.transform,false);go.transform.localPosition=at;
            var text=go.AddComponent<TextMeshPro>();text.text=title;text.fontSize=24; text.alignment=TextAlignmentOptions.Center;
            text.color=color;text.textWrappingMode=TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta=new Vector2(22,4);go.transform.localScale=Vector3.one*size;if(track)labels.Add((text,group));
            return text;
        }
        static Color WithAlpha(Color c,float a){c.a=a;return c;}
        public static string PlayerTitle(Player p)
        {
            string name=p.Group.ToString();
            var groups=LandService.Model?.Data.GroupsFile?.Groups;
            if(groups!=null&&(int)p.Group<groups.Count)name=groups[(int)p.Group].Name;
            string sector=p.Anchor>=0?LandService.Model.Data.Industries[p.Anchor].Name:"diversified / household income";
            return name+" / "+sector;
        }
        static void Ring(LineMeshBuilder b,Vector3 center,float radius,Color color,float width,bool vertical=false,float id=0)
        {
            var points=new Vector3[33];for(int i=0;i<=32;i++)
            {float a=i*Mathf.PI/16;points[i]=center+(vertical?new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,0):new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));}
            b.AddPolyline(points,color,width,0,id);
        }
        static void Flow(LineMeshBuilder b,float id,Vector3 a,Vector3 z,Color color,float width,float lift)
        {
            var pts=new LinePoint[21];for(int i=0;i<pts.Length;i++)
            {float t=i/20f;pts[i]=new LinePoint(Vector3.Lerp(a,z,t)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*lift),color,width);}
            b.AddFlowPath(pts,id,2); Arrow(b,pts[17].Data,pts[19].Data,color,id);
        }
        static void Arrow(LineMeshBuilder b,Vector3 a,Vector3 z,Color color,float id=0)
        {
            Vector3 d=(z-a).normalized,side=Vector3.Cross(d,Vector3.up).normalized;
            if(side.sqrMagnitude<.01f)side=Vector3.right;
            b.AddPolyline(new[]{z-d*.10f+side*.045f,z,z-d*.10f-side*.045f},color,1,0,id);
        }
        void Clear()
        {
            foreach(var e in renderers)if(e.renderer)Destroy(e.renderer.sharedMaterial);
            if(ties!=null)Destroy(ties.Mesh);ties=null;tieOf.Clear();
            if(supplies!=null)Destroy(supplies.Mesh);supplies=null;
            if(capitalText)Destroy(capitalText);
            if(capitalPlate)Destroy(capitalPlate);
            foreach(var mesh in meshes)if(mesh)Destroy(mesh);
            if(content)Destroy(content);
            meshes.Clear();renderers.Clear();labels.Clear();crowns.Clear();bySize.Clear();HillLabels.Clear(this);HillLabels.Clear(roadNames);namedIn=null;nearHill=extraHill=roadUnder=roadNamed=-1;HillLabels.Clear(cheatNames);namedCheat=cheatFrom=cheatTo=-1;HillLabels.Clear(tieNames);namedTie=(-1,0);capital=null;capitalText=null;capitalPlate=null;
        }
        void OnDestroy(){LandService.Changed-=Rebuild;Clear();Current=null;Shown=null;HoverIndustry=HoverPlayer=-1;HoverOwner=null;}
    }
}
