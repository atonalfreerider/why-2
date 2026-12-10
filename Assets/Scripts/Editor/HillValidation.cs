using System;
using UnityEngine;
using Why.Economy;
using Why.Economy.Land;
using Why.Economy.Layers;
using Why.Economy.Model;
using Why.Humans.Smv;

namespace Why.EditorChecks
{
    /// <summary>Integration checks against the loaded economy, executable through Unity's eval command.
    /// Checks accounting identities, deterministic scenarios, scene isolation and geometry without changing the scene.</summary>
    public static class HillValidation
    {
        public static string Run()
        {
            var source=LandService.Current;
            Require(source!=null,"Economy must finish loading first");
            var land=new HillLandscape(source);
            Require(Math.Abs(land.CrestBands()-land.CrestValueWidth)<.01f,"The crest's industry bands must add up to its width (value added conserved)");
            Require(Math.Abs(land.CrestZ-HillLandscape.Z(source.Year))<1e-4f&&land.TailZ<land.CrestZ-100,"The wave's time axis must be the road's");
            Require(Math.Abs((EconomyStage.Land().World(new Vector3(0,0,HillLandscape.Z(1990)))-EconomyStage.OnRoad(1990,0,EconomyStyle.FramingRho)).magnitude)<.05f,"A year on the wave must sit beside the same year on the road");
            Require(land.SliceWidth(1950)<land.SliceWidth(2000)&&land.SliceWidth(2000)<land.CrestWidth+.01f,"The wave must widen as real value added grows");
            for(int y=land.FirstYear;y<=land.Year;y+=7)for(int t=2;t<=4;t++)Require(land.LayerTop(y,t)>land.LayerTop(y,t-1),"Each tier must stand on the layers beneath it");
            Require(land.Hills.Length==LandService.Model.Data.Industries.Count,"Every industry needs a hill");
            Require(land.People.Length==source.Players.Players.Length,"Every group needs a place");
            foreach(var lower in land.Hills)foreach(var upper in land.Hills)
                if(upper.Tier>lower.Tier)Require(upper.Summit.y>lower.Summit.y,"Production hierarchy must rise through all five strata");
            int clouds=0,valley=0;
            for(int i=0;i<land.People.Length;i++)
            {
                Vector3 p=land.People[i];Require(Finite(p.x)&&Finite(p.y)&&Finite(p.z),"Finite player coordinates");
                Require(p.z<=land.CrestZ,"Nobody stands in the future, ahead of the crest");
                if(land.Cloud[i]){clouds++;Require(p.y>land.Ground(p.x,p.z)+15,"Diversified wealth must be visibly above the terrain");}
                else if(land.Hills[land.IndustryOf[i]].Tier==0)
                {
                    // Government-paid groups (public servants, Social Security retirees, the out of work) stand on the
                    // valley floor in front of the hillside, on the terrain's surface, not inside the bedrock.
                    valley++;
                    Require(Mathf.Abs(p.y-land.Ground(p.x,p.z))<.3f&&p.y>HillLandscape.Bedrock+10,"Government-paid households must stand on the valley floor, not inside the bedrock");
                    Require(p.x<=HillLandscape.FootX&&p.z>land.CrestZ-30,"Government-paid households stand between the road and the hillside's foot, near the crest");
                }
                else Require(p.y>=land.Rest(land.IndustryOf[i],p.x,p.z)-.05f,"Households must stand on their own hill's slope, not inside it");
            }
            var a=new PlayerMindProgram(source);var b=new PlayerMindProgram(source);double largest=0;
            for(int year=0;year<30;year++)
            {
                double before=Total(a);a.Step();b.Step();double flow=0;
                for(int i=0;i<a.Players.Length;i++)
                {
                    var state=a.Players[i];Require(state.Assets>=0&&state.Debt>=0,"Nonnegative gross assets and debt");
                    Require(state.Assets==b.Players[i].Assets&&state.Debt==b.Players[i].Debt,"Scenario must be deterministic");
                    flow+=state.Income-state.Taxes-state.Interest-state.Spending;
                }
                double residual=Math.Abs(Total(a)-before-flow);largest=Math.Max(largest,residual);
                Require(residual<1e-6,"Net-worth change must equal external net income less taxes, interest and consumption; allowances net to zero");
            }
            var prudent=new PlayerMindProgram(source);var impulsive=new PlayerMindProgram(source);
            for(int i=0;i<prudent.Players.Length;i++){prudent.Players[i].Reason=1;impulsive.Players[i].Reason=0;}
            prudent.Step();impulsive.Step();
            for(int i=0;i<prudent.Players.Length;i++)Require(prudent.Players[i].Spending<=impulsive.Players[i].Spending+1e-8,"Deliberation must affect the decision program");
            Require(GraphScene.Includes(typeof(HillLandscapeLayer)),"Hills must be active in Economy");
            Require(!GraphScene.Includes(typeof(LandscapeLayer)),"Bowl must remain disabled");
            var market=new CorporateCompetition(source);market.Update(a);
            double receipts=market.OutsideReceipts;foreach(double v in market.FirmReceipts){Require(v>=0,"Nonnegative firm allocation");receipts+=v;}
            Require(Math.Abs(receipts-market.TotalSpending)<1e-6,"Firm allocations plus outside option conserve player spending");
            double desired=0;foreach(var p in a.Players)desired+=p.Spending;
            Require(Math.Abs(desired-market.TotalSpending)<1e-6,"Company competition must not create additional expenditure");
            for(int p=0;p<land.People.Length;p++){var budget=market.Budget(p,a.Players[p]);double total=0;foreach(double v in budget)total+=v;Require(Math.Abs(total-a.Players[p].Spending)<1e-7,"Every player budget is allocated exactly once");}
            foreach(var hill in land.Hills)if(hill.Tier==0)Require(hill.Summit.y<0,"Government lies beneath the landscape");
            string capture=Capture(source,land);
            string social=Social(source);
            var pop=LandService.Population;var sim=pop.Sim;
            double checksum=Samples(sim);
            var geometry=new SmvGeometry(sim,pop.CivIndex){FamilyJunctions=true};
            geometry.BuildLifelines();geometry.BuildParentLinks();
            Require(geometry.LinkCount>0,"Family links must be present");
            Require(Samples(sim)==checksum,"Family rendering must not mutate population samples");
            var historical=LandService.BuildBlocking(1972);
            Require(historical.Land.Towers.Length==0,"No present-day firms in historical years");
            var past=new HillLandscape(historical);
            Require(Math.Abs(past.CrestBands()-past.CrestValueWidth)<.01f&&past.CrestZ<land.CrestZ-60,"A historical crest conserves value added and stands back in time");
            Require(Math.Abs(past.SliceHeight(1960,90)-land.SliceHeight(1960,90))<1e-4f,"A year's cross-section must not depend on the crest shown");
            string companies=Companies(land);
            string models=NewModels(source);
            string snapshot=Snapshot(land,past);
            string result="PASS: "+land.Hills.Length+" hills, "+land.People.Length+" players ("+valley+" government-paid on the valley floor), "+clouds+
                " cloud groups; 30-year deterministic ledger; max residual "+largest.ToString("G4")+
                " $B; mind sensitivity; corporate budget conservation; government foundation; scene isolation; "+geometry.LinkCount+" family links; immutable population; 1972 geometry; wave "+land.FirstYear+"-"+land.Year+" over "+(land.CrestZ-land.TailZ).ToString("F0")+" units; "+companies+"; "+capture+" "+social+" "+models+" "+snapshot;
            Debug.Log("[Why] "+result);return result;
        }
        /// <summary>The decade's mobility (the matrix holds every tracked adult once, rows sum to one), the viewer's reading
        /// (ranks rise with income, a dollar's parts add up, uphill shares stay in range and fall toward the top), the
        /// corporate programs (every tower has its filing, directions sum to one, no negative stream, each firm's history in
        /// order and judged, its last year the crest's) and the regimes (<see cref="Regimes.Problems"/>; the US baseline keeps
        /// the foundation's judgments).</summary>
        static string NewModels(LandSnapshot source)
        {
            var lives=LandService.Model.Lives;var data=LandService.Model.Data;
            var mobility=Mobility.Build(lives,source.Players,source.Year);Require(mobility!=null&&mobility.Lines>1000,"The decade's mobility needs the lives");
            foreach(string p in mobility.Problems())Require(false,"Mobility: "+p);
            Require(mobility.Share(4,4)>.3&&mobility.Share(0,0)>.1,"The top and the bottom fifths must be sticky: many hold their place over a decade");
            var you=YouModel.Build(lives,source.Year);Require(you!=null,"The viewer's reading needs the lives");
            foreach(string p in you.Problems(data,ValueCapture.Get(),mobility))Require(false,"You: "+p);
            var programs=CorporatePrograms.Get();
            if(programs!=null)foreach(string p in programs.Problems(source.Land.Towers.Length))Require(false,"Corporate programs: "+p);
            // other governments: the file parses, every regime has its spending and revenue, shares are shares, every named
            // firm stands on a production hill, and the baseline is the United States drawn with the foundation's own judgments
            Regimes.Provide(data,Resources.Load<TextAsset>(Regimes.Path)?.text);var regimes=Regimes.Get();
            Require(regimes!=null&&regimes.All.Length>=5,"Five regimes must load (Data/economy/regimes.json)");
            foreach(string p in regimes.Problems(data))Require(false,"Regimes: "+p);
            var us=regimes.Baseline;var gov=HillFoundationLayer.History;
            if(gov?.industries!=null)foreach(var kv in gov.industries){var ind=data.IndustryById(kv.Key);if(ind!=null&&ind.TierIndex>0)Require(Math.Abs(us.Regulation[ind.Index]-kv.Value.regulation)<1e-3f,"The US regime keeps the foundation's own regulation judgment of "+ind.Name);}
            return "mobility "+mobility.From+"-"+mobility.Year+": "+mobility.Lines+" adults, bottom fifth stayed "+LandFacts.Percent(mobility.Share(0,0))+
                ", top fifth "+LandFacts.Percent(mobility.Share(4,4))+"; you: median household "+PersonLife.Money(you.MedianIncome)+
                "; corporate programs "+(programs?.Firms.Length??0)+" firms, "+(programs?.HistoryYears??0)+" firm-years of history; "+regimes.All.Length+" regimes.";
        }
        /// <summary>The social layer and the government: the popular people parse into five regions, capital holders
        /// are tied to their companies (Musk: Tesla and SpaceX) and stand at a company rather than in the cloud,
        /// officeholders hold dated offices, the US budget runs 1947-2026 within plausible shares, and the shown year's
        /// seats include its president.</summary>
        static string Social(LandSnapshot source)
        {
            var people=HillSocialLayer.People;Require(people!=null&&people.people.Length>1000,"Popular people must load (Data/social/people.json)");
            Require(people.regions.Length==5,"Five social regions");
            foreach(var p in people.people)Require(p.RegionIndex>=0&&p.RegionIndex<5,"Every popular person needs a region");
            var musk=Array.Find(people.people,p=>p.name=="Elon Musk");
            Require(musk!=null&&Array.IndexOf(musk.firms,"tesla")>=0&&Array.IndexOf(musk.firms,"spacex")>=0,"Elon Musk must be tied to Tesla and SpaceX");
            int anchored=0,clouded=0,seated=0;
            foreach(var kv in HillSocialLayer.Placed){if(kv.Value.place==1)anchored++;else if(kv.Value.place==2)seated++;else clouded++;}
            foreach(var p in people.people)
                if(p.firms.Length>0&&HillSocialLayer.Placed.TryGetValue(p.Index,out var at))Require(at.place==1,p.name+" holds capital: they stand at their company, not in the cloud");
            var gov=HillFoundationLayer.History;Require(gov!=null&&gov.us.Length>=79,"US budget history 1947-2026");
            foreach(var y in gov.us)Require(y.receipts>.05f&&y.receipts<.4f&&y.Outlays>.05f&&y.Outlays<.5f,"Plausible US budget shares in "+y.year);
            bool president=false;foreach(var s in HillFoundationLayer.Seats)if(s.Office.Contains("head of state")||s.Office.StartsWith("President of"))president=true;
            Require(president,"The shown year's government seats its president");
            return "social: "+people.people.Length+" popular people; US cloud "+clouded+", at companies "+anchored+", in office "+seated+"; "+HillFoundationLayer.Seats.Count+" seats; "+gov.us.Length+" budget years; "+gov.civs.Count+" states.";
        }
        /// <summary>The value-capture accounting: the Leontief inverse, every dollar's split, each market's balance, the
        /// owners' surplus fully attributed, wages fully paid, seller pressure raising persuaded capture, and class altitude.</summary>
        static string Capture(LandSnapshot source,HillLandscape land)
        {
            var vc=ValueCapture.Get();Require(vc!=null,"Value capture model must load");
            Require(vc.MaxInverseResidual<1e-8,"Leontief inverse must solve (I - A) L = I");
            for(int i=0;i<vc.N;i++)for(int j=0;j<vc.N;j++)Require(vc.Leontief[i,j]>=-1e-9&&vc.Direct[i,j]>=0,"Input requirements must be nonnegative");
            foreach(var item in vc.ItemParts){double sum=0;foreach(double v in item.Value){Require(v>=-1e-9,"Nonnegative parts of a dollar");sum+=v;}Require(Math.Abs(sum-1)<.005,"Every dollar of "+item.Key+" must split into wages, taxes, upkeep, owners and imports");}
            var baseline=new PlayerMindProgram(source);var led=vc.Account(source,baseline);
            double spent=0,parts=0,received=0,self=0,wagesIn=0;
            foreach(double v in led.Spent)spent+=v;foreach(double v in led.Total)parts+=v;
            for(int p=0;p<led.Received.Length;p++){received+=led.Received[p];self+=led.SelfOwned[p];wagesIn+=led.WagesIn[p];}
            double wages=0;foreach(double v in led.Wages)wages+=v;
            Require(Math.Abs(parts-spent)<spent*.005,"Household spending must equal its wages, taxes, upkeep, owners and imports");
            Require(Math.Abs(received+self+led.Abroad-led.OwnersTotal)<1e-6*Math.Max(1,led.OwnersTotal),"Owners' surplus must be fully attributed to holders, homeowners or abroad");
            Require(Math.Abs(wagesIn-wages)<1e-6*Math.Max(1,wages),"Wages generated must be fully paid to players");
            for(int j=0;j<vc.N;j++)
            {
                double inputs=0;for(int k=0;k<vc.N;k++)inputs+=led.Inputs[j,k];
                Require(Math.Abs(led.Output[j]-led.Sold[j]-inputs)<1e-6*Math.Max(1,led.Output[j]),"Each market's output must equal household sales plus sales to other industries");
            }
            var calm=new PlayerMindProgram(source);var pushed=new PlayerMindProgram(source);pushed.SetPressure(1);
            for(int y=0;y<3;y++){calm.Step();pushed.Step();}
            var lc=vc.Account(source,calm);var lp=vc.Account(source,pushed);double pc=0,pp=0;
            for(int p=0;p<lc.PaidPersuaded.Length;p++){pc+=lc.PaidPersuaded[p];pp+=lp.PaidPersuaded[p];}
            Require(pp>pc,"Seller pressure must raise the owners' surplus captured by persuasion");
            int checkedHills=0;
            for(int h=0;h<land.Hills.Length;h++)
            {
                if(land.Hills[h].Tier==0)continue;float low=float.MaxValue,high=float.MinValue;
                for(int p=0;p<land.People.Length;p++)
                {
                    if(land.Cloud[p]||land.IndustryOf[p]!=h)continue;int rung=HillLandscape.Altitude(source.Players.Players[p]);
                    if(rung<=1)low=Mathf.Min(low,land.People[p].y);if(rung>=4)high=Mathf.Max(high,land.People[p].y);
                }
                if(low<float.MaxValue&&high>float.MinValue){checkedHills++;Require(high>low,"Owners and managers must sit above the valley floor of their own hill");}
            }
            return "capture: Leontief residual "+vc.MaxInverseResidual.ToString("G3")+"; "+vc.ItemParts.Count+" item splits; "+
                (vc.Judged?vc.Judgments.Count+" Jev judgments":"no judgments")+"; owners "+LandFacts.Money(led.OwnersTotal)+" of "+LandFacts.Money(spent)+
                " attributed; persuaded capture "+LandFacts.Money(pc)+" -> "+LandFacts.Money(pp)+" under pressure; altitude on "+checkedHills+" hills.";
        }
        /// <summary>Company lifespans: every stored tower has a life, lives are well formed, successors were alive to buy,
        /// and every life drawn on the crest's year stands on a non-government ridge.</summary>
        static string Companies(HillLandscape land)
        {
            var lives=CompanyLives.Get();Require(lives!=null&&lives.Lives.Length>=60,"Company lifespans must load");
            foreach(var t in land.Source.Land.Towers)Require(lives.OfTower(t.Ticker,t.Name)>=0,"Every stored firm needs a lifeline: "+t.Name);
            int ended=0;
            foreach(var l in lives.Lives)
            {
                Require(LandService.Model.Data.Industries[l.Industry].TierIndex>0,"Companies stand on production ridges, not government: "+l.Name);
                Require(l.Alive||l.Ended>=l.Founded,"A company ends after it is founded: "+l.Name);
                Require(l.ValueAt(Math.Max(l.Founded,1947))>0&&l.ValueAt(2025)>0,"Market values must be positive: "+l.Name);
                if(!l.Alive){ended++;Require(l.Fate!="alive","An ended company needs a fate: "+l.Name);}
                if(l.Successor>=0)Require(lives.Lives[l.Successor].Founded<=l.Ended,"A buyer must exist when it buys: "+l.Name);
            }
            return lives.Lives.Length+" company lifelines ("+ended+" ended, "+lives.Reassigned+" on Jev's hill)";
        }
        /// <summary>The snapshot block (HillLandscape.Snapshot.cs): it stands ahead of the crest with its tiers' bands in order
        /// from the back (raw) to the front (tech) on steps that rise, every industry's footprint lies in its tier's band and
        /// the block, footprints run consumer-facing to business-facing along x with areas in proportion to value added, the
        /// shares are shares, and the engine is the AI cluster from 2025 and none in an earlier year.</summary>
        public static string Snapshot(HillLandscape land,HillLandscape past)
        {
            float x0=land.SnapX0,x1=land.SnapX1,xc=HillLandscape.SnapXc;int n=land.Hills.Length;var data=LandService.Model.Data;
            Require(land.SnapZ0>land.CrestZ+20&&land.SnapZ1>land.SnapZ0+60,"The snapshot stands ahead of the crest and has depth");
            Require(Mathf.Abs(.5f*(x0+x1)-xc)<1e-3f,"The snapshot is centered on its center line");
            for(int k=1;k<=4;k++)
            {
                Require(land.SnapT1[k]>land.SnapT0[k],"Every tier has a band");
                if(k==1)continue;
                Require(land.SnapT0[k]>land.SnapT1[k-1],"Bands run back to front in tier order, a riser apart");
                Require(land.SnapGround(xc,.5f*(land.SnapT0[k]+land.SnapT1[k]))>land.SnapGround(xc,.5f*(land.SnapT0[k-1]+land.SnapT1[k-1])),"Each tier must stand on the layers behind it");
            }
            Require(Mathf.Abs(land.SnapGround(xc,land.SnapZ1)-land.SnapTop)<.01f*land.SnapTop,"The block's front stands at its summit");
            Require(land.SnapGround(xc,land.SnapZ1+3*HillLandscape.SnapFall)<.01f,"The block's front falls away into the future");
            Require(land.SnapGround(x0-3*HillLandscape.SnapSide,land.SnapT1[3])<.01f&&land.SnapGround(x1+3*HillLandscape.SnapSide,land.SnapT1[3])<.01f&&land.SnapGround(xc,land.SnapZ0-3)<.01f,"The block falls away at its sides and back");
            Require(land.ConsumerShare.Length==n&&land.EngineAffinity.Length==n&&land.EngineCore.Length==n,"Every industry needs a consumer share and an engine affinity");
            double minArea=double.MaxValue,maxArea=0;
            for(int k=1;k<=4;k++)
            {
                float lastX=float.MinValue,lastShare=1;var order=new System.Collections.Generic.List<int>();
                for(int i=0;i<n;i++)if(land.Hills[i].Tier==k)order.Add(i);
                order.Sort((a,b)=>land.SnapFootprint(a).x.CompareTo(land.SnapFootprint(b).x));
                foreach(int i in order)
                {
                    string name=data.Industries[i].Name;Vector4 f=land.SnapFootprint(i);
                    Require(Finite(f.x)&&Finite(f.y)&&Finite(f.z)&&Finite(f.w)&&f.y>0&&f.w>0,"A footprint is finite and has an area: "+name);
                    Require(f.x-f.y>=x0-1e-3f&&f.x+f.y<=x1+1e-3f&&f.z-f.w>=land.SnapT0[k]-1e-3f&&f.z+f.w<=land.SnapT1[k]+1e-3f,"A footprint lies in its tier's band: "+name);
                    Require(f.x-f.y>=lastX-1e-3f,"Footprints do not overlap along x: "+name);lastX=f.x+f.y;
                    float share=land.ConsumerShare[i];
                    Require(share>=0&&share<=1&&share<=lastShare+1e-6f,"Footprints run from consumer-facing to business-facing: "+name);lastShare=share;
                    Require(land.EngineAffinity[i]>=0&&land.EngineAffinity[i]<=1,"Affinity is a share: "+name);
                    double area=(2*f.y+.6)*(2*f.w+.6)/Math.Max(1e-6,land.IndustryBand(land.Year,i).y);
                    minArea=Math.Min(minArea,area);maxArea=Math.Max(maxArea,area);
                }
            }
            Require(maxArea<minArea*1.03,"A footprint's area must follow its industry's value added");
            for(int i=0;i<n;i++)if(land.Hills[i].Tier==0)Require(land.SnapFootprint(i)==Vector4.zero,"Government has no footprint");
            int core=0,near=0;
            for(int i=0;i<n;i++)
            {
                if(land.EngineCore[i]){core++;Require(land.EngineAffinity[i]==1&&land.Hills[i].Tier==4,"The engine is made of tech industries");}
                else if(land.EngineAffinity[i]>=.25f&&land.Hills[i].Tier>0)near++;
            }
            if(land.Year>=2025)Require(land.EngineName=="AI development"&&core==3&&near>=2&&land.EngineNote.Length>0,"From 2025 the engine is AI development: chips, software and cloud, with industries that trade closely with it");
            else Require(land.EngineName=="none"&&core==0,"Before the AI build-out there is no engine");
            Require(past.Year<2025&&past.EngineName=="none"&&Array.IndexOf(past.EngineCore,true)<0,"An earlier year has no engine");
            Require(past.SnapTop<land.SnapTop&&Mathf.Abs(past.SnapZ0-past.CrestZ-HillLandscape.SnapGap)<1e-3f,"An earlier year's block is lower and stands ahead of its own crest");
            return "snapshot "+land.Year+": "+(x1-x0).ToString("F0")+" x "+(land.SnapZ1-land.SnapZ0).ToString("F0")+" units, summit "+land.SnapTop.ToString("F0")+"; engine "+land.EngineName+" ("+core+" industries, "+near+" close).";
        }
        static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        static double Total(PlayerMindProgram p){double n=0;foreach(var s in p.Players)n+=s.Wealth;return n;}
        static double Samples(SmvSimulation sim){double n=0;for(int i=0;i<sim.SampleY.Length;i++)n+=sim.SampleY[i]+sim.SampleRho[i];return n;}
        static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
    }
}
