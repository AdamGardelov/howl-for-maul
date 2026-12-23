using System;
using System.Collections.Generic;
namespace FrostMaze.Simulation
{
    public enum Grade{Weak,Shaky,Holds}
    public enum Need{Sealed,Guns,Air,AirSoon,Maze,Slow,Splash,Direct,Idle,Fine}
    /// <summary>One thing worth doing now. Design and Spot say what and where, when a tower is the answer.</summary>
    public sealed class Tip{public Need Need;public string Title,Text;public int Design=-1,Lane=-1;public V2 Spot;public bool Urgent;}
    /// <summary>
    /// Reads the defence against the wave list and says, most pressing first, what it lacks. It only ever talks about
    /// towers this player can build, and names a number and a price.
    /// </summary>
    public sealed class Advisor
    {
        // From --advice: above this next to nothing leaked in simulated matches on either map; under Thin, often a lot.
        public const float Safe=1.05f,Thin=.6f;
        readonly Scenario config;readonly Forecast.Gun[] guns;readonly WaveSpec[] waves;readonly int[] chiefs;readonly int gold,wood,first;readonly List<int> roster=new List<int>();readonly string[] names;readonly float worth;
        public int Wave=>first;public Forecast Next;public readonly List<Tip> Tips=new List<Tip>();public Grade[] Roads;
        /// <summary>Copies everything it needs, so Study can run beside the match.</summary>
        public Advisor(World w,string[] lanes)
        {
            config=w.Config;names=lanes;first=w.WaveIndex+1;var g=new List<Forecast.Gun>(Forecast.Guns(w));int owed=0;
            foreach(var t in w.Grid.Towers)if(config.Catalog.Length>0)worth+=config.Catalog[t.Design].Cost*(t.Level==1?1:t.Level==2?2:4);
            foreach(var p in w.Players)foreach(var o in World.Orders(p)){var d=config.Catalog[o.Design];if(p==w.Players[w.ActivePlayer])owed+=d.Cost;if(d.Spec.Damage>0)g.Add(new Forecast.Gun{At=new V2(o.X+.5f,o.Y+.5f),Spec=d.Spec});}
            guns=g.ToArray();gold=Math.Max(0,(int)w.Gold-owed);wood=w.Wood;var list=new List<WaveSpec>();var c=new List<int>();
            for(int i=first;i<Math.Min(w.WaveTotal,first+5);i++){list.Add(w.PreviewWave(i));c.Add(w.ChiefLane(i));}waves=list.ToArray();chiefs=c.ToArray();
            for(int d=0;d<config.Catalog.Length;d++)if(w.DesignAvailable(d)&&w.RequirementsMet(d)&&config.Catalog[d].WoodCost<=wood)roster.Add(d);
        }
        static string Many(string s)
        {
            if(s.StartsWith("The "))s=s.Substring(4);
            if(s.EndsWith("y")&&"aeiou".IndexOf(s[s.Length-2])<0)return s.Substring(0,s.Length-1)+"ies";
            if(s.EndsWith("ch")||s.EndsWith("sh")||s.EndsWith("ss")||s.EndsWith("x")||s.EndsWith("Lens"))return s+"es";
            return s.EndsWith("s")?s:s+"s";
        }
        string Road(int l)=>"the "+names[l].ToLowerInvariant()+" road";
        static bool Hits(TowerSpec s,WaveSpec v)=>s.Damage>0&&(v.Flying?s.TargetsAir:s.TargetsGround);
        static bool Crowded(TowerSpec s)=>s.SplashRadius>=.8f||s.ChainTargets>0;
        public Advisor Study(LaneReport[] roads)
        {
            if(waves.Length==0){Next=null;return this;}
            int shut=0,door=-1;for(int l=0;l<roads.Length;l++)if(roads[l].Sealed){shut++;if(door<0)door=l;}
            if(shut>0)Tips.Add(new Tip{Need=Need.Sealed,Lane=door,Urgent=true,Spot=roads[door].Path[roads[door].Path.Count-1],Title=shut==1?char.ToUpperInvariant(Road(door)[0])+Road(door).Substring(1)+" is sealed":shut+" roads are sealed",Text="Creeps smash towers when there is no way through. Sell or move one to open a gap."});
            var v=waves[0];Next=Forecast.Of(config,guns,roads,v,first,chiefs[0]);Roads=new Grade[roads.Length];for(int l=0;l<roads.Length;l++){float h=Next.BossLane==l?Math.Min(Next.Hold[l],Next.Boss):Next.Hold[l];Roads[l]=h>=Safe?Grade.Holds:h>=Thin?Grade.Shaky:Grade.Weak;}
            int bad=Next.Boss<Next.Hold[Next.Weakest]?Next.BossLane:Next.Weakest;float worst=Next.Worst;
            if(worst<Safe&&!(roads[bad].Sealed&&!v.Flying)) {
                bool boss=Next.Boss<Next.Hold[Next.Weakest];bool any=false;foreach(var g in guns)any|=Hits(g.Spec,v);
                var t=Fix(roads,v,bad,boss?chiefs[0]:-1);t.Lane=bad;t.Need=v.Flying&&!boss?Need.Air:Need.Guns;t.Urgent=worst<Thin;
                t.Title=v.Flying&&!any?"Nothing you own can hit flyers":guns.Length==0?"No towers that shoot yet":(worst<Thin?"Too weak on ":"A close call on ")+Road(bad);
                t.Text=(boss?v.Chief.Name+" is the danger here. ":v.Flying?v.Name+" fly straight over the maze. ":v.Name+" come next. ")+t.Text;if(guns.Length==0&&!v.Flying){t.Title=first==0?"Your first towers":"No tower of yours can shoot";t.Text=v.Name+" come down "+(roads.Length==2?"both":"all "+(roads.Length==3?"three":roads.Length==4?"four":roads.Length.ToString()))+" roads at once. Put guns where one can reach several roads, and spend nearly all your gold: it earns nothing by waiting.";}Tips.Add(t);
            }
            // Flyers further off: there is still time to save for them.
            if(!v.Flying)for(int i=1;i<Math.Min(waves.Length,4);i++)if(waves[i].Flying) {
                var f=Forecast.Of(config,guns,roads,waves[i],first+i,chiefs[i]);if(f.Hold[f.Weakest]>=.5f)break;int l=f.Weakest;bool any=false;foreach(var g in guns)any|=Hits(g.Spec,waves[i]);
                var t=Fix(roads,waves[i],l,-1);t.Need=Need.AirSoon;t.Lane=l;t.Title="Flyers in "+(i+1)+" waves";t.Text=(any?"What you have barely scratches them. ":"Nothing you own can hit them. ")+t.Text;Tips.Add(t);break;
            }
            var walk=Array.Find(waves,q=>!q.Flying);
            if(walk!=null) {
                int straight=-1;for(int l=0;l<roads.Length;l++)if(!roads[l].Sealed&&roads[l].Slowdown<.08f&&Next.Hold[l]<1.7f&&(straight<0||roads[l].Slowdown<roads[straight].Slowdown))straight=l;
                if(straight>=0&&guns.Length>=4)Tips.Add(new Tip{Need=Need.Maze,Lane=straight,Design=Cheapest(),Spot=Best(roads[straight].Path,4),Title="Hardly a turn on "+Road(straight),Text="Every turn slows walkers, up to 55%. Rows of your cheapest tower that force a zigzag give every gun more time."});
                if(first>=3&&walk.Trait!=Trait.Unslowed&&config.SlowShare>.5f&&!Array.Exists(guns,g=>g.Spec.SlowFraction>0)) {
                    int d=Pick(t=>t.Spec.SlowFraction>0);if(d>=0){int l=Next.Weakest;Tips.Add(new Tip{Need=Need.Slow,Lane=l,Design=d,Spot=Best(roads[l].Path,config.Catalog[d].Spec.Range),Title="Nothing slows them",Text="One "+config.Catalog[d].Name+" by a bend slows walkers "+(int)Math.Round(config.Catalog[d].Spec.SlowFraction*100)+"%, so every tower near it fires longer."});}
                }
                var crowd=Array.Find(waves,q=>!q.Flying&&q.Count>=18&&q.Trait!=Trait.Hide&&config.BlastShare>.6f);
                if(crowd!=null&&!Array.Exists(guns,g=>Crowded(g.Spec)&&Hits(g.Spec,crowd))) {
                    int d=Pick(t=>Crowded(t.Spec)&&Hits(t.Spec,crowd));if(d>=0){int l=Next.Weakest;bool chain=config.Catalog[d].Spec.ChainTargets>0;Tips.Add(new Tip{Need=Need.Splash,Lane=l,Design=d,Spot=Best(roads[l].Path,config.Catalog[d].Spec.Range),Title="Nothing for crowds",Text=crowd.Count+" "+crowd.Name+" per road are coming, packed tight. "+config.Catalog[d].Name+(chain?" jumps from creep to creep.":" hits everything in its blast.")});}
                }
                if(v.Trait==Trait.Hide||config.BlastShare<.6f&&!v.Flying){float direct=0,blast=0;foreach(var g in guns)if(Hits(g.Spec,v)){float p=g.Spec.Damage/g.Spec.Interval;if(Crowded(g.Spec))blast+=p;else direct+=p;}
                    if(blast>1.5f*direct&&worst<1.4f){int d=Pick(t=>!Crowded(t.Spec)&&Hits(t.Spec,v));if(d>=0)Tips.Add(new Tip{Need=Need.Direct,Lane=bad,Design=d,Spot=Best(roads[bad].Path,config.Catalog[d].Spec.Range),Title="Too much depends on blasts",Text=v.Name+" shrug off half of splash and chains. "+Many(config.Catalog[d].Name)+" hit them in full."});}}
            }
            if(Tips.Count==0){int cheap=Cheapest();bool idle=cheap>=0&&gold>=Math.Max(60,.35f*worth);Tips.Add(idle?new Tip{Need=Need.Idle,Title="Ready, with gold to spare",Text="Gold earns nothing by waiting. Upgrade a tower at a busy bend, or save for something bigger."}:new Tip{Need=Need.Fine,Title="Ready for wave "+(first+1),Text=""});}
            Tips.Sort((a,b)=>Rank(a)-Rank(b));for(int i=Tips.Count-1;i>0;i--)if(Tips[i].Design>=0&&Tips.FindIndex(q=>q.Design==Tips[i].Design)<i)Tips.RemoveAt(i);return this;
        }
        static int Rank(Tip t)=>(t.Urgent?0:20)+(int)t.Need;
        int Cheapest(){int k=-1;foreach(int d in roster)if(k<0||config.Catalog[d].Cost<config.Catalog[k].Cost)k=d;return k;}
        int Pick(Predicate<TowerDesign> want){int k=-1;foreach(int d in roster)if(want(config.Catalog[d])&&(k<0||config.Catalog[d].Cost<config.Catalog[k].Cost))k=d;return k;}
        /// <summary>The point on a road that keeps a creep in reach longest, a little beside it.</summary>
        static V2 Best(List<V2> path,float range)
        {
            if(path.Count==0)return default;V2 best=path[path.Count/2];int top=-1;for(int i=Math.Min(24,path.Count/3);i<path.Count-8;i+=6){int n=0;for(int k=0;k<path.Count;k+=3)if(V2.Distance(path[k],path[i])<=range-.8f)n++;if(n>top){top=n;best=path[i];}}return best;
        }
        /// <summary>The cheapest way to make one road hold: which tower, how many, and what that costs.</summary>
        Tip Fix(LaneReport[] roads,WaveSpec v,int lane,int boss)
        {
            float Hold(Forecast.Gun[] g){var f=Forecast.Of(config,g,roads,v,0,boss>=0?boss:lane);return boss>=0?f.Boss:f.Hold[lane];}
            float now=Hold(guns);int pick=-1,number=0,price=int.MaxValue;float least=float.MaxValue;V2 spot=default;var path=v.Flying?Forecast.Flight(config.Lanes[lane]):roads[lane].Path;var more=new Forecast.Gun[guns.Length+3];guns.CopyTo(more,0);
            foreach(int d in roster) {
                var t=config.Catalog[d];if(!Hits(t.Spec,v))continue;var at=Best(path,t.Spec.Range);var aside=at+new V2(1.2f,0);for(int k=0;k<3;k++)more[guns.Length+k]=new Forecast.Gun{At=aside,Spec=t.Spec};
                float gain=(Hold(more)-now)/3;if(gain<=0)continue;int n=(int)Math.Ceiling((Safe*1.05f-now)/gain),cost=n*t.Cost;/* a dozen big towers is a plan, fifty small ones is not */float bother=cost*(1+.08f*Math.Max(0,n-6));if(bother<least){least=bother;price=cost;number=n;pick=d;spot=at;}
            }
            if(pick<0)return new Tip{Text="None of your towers can reach them yet."};var p=config.Catalog[pick];int afford=gold/Math.Max(1,p.Cost);
            if(number>10)return new Tip{Design=pick,Spot=spot,Text="A few towers will not be enough. Add "+Many(p.Name)+(v.Flying?" under their flight line, and upgrade the ones you have.":" at the busiest bend, upgrade what stands there, and make the road longer.")};
            string text="About "+number+" "+(number==1?p.Name:Many(p.Name))+" there ("+price+" gold) would hold them"+(afford>=number?".":afford>0?". You can buy "+afford+" now.":", or upgrades worth as much.");
            if(!v.Flying&&price>2*gold+60&&roads[lane].Slowdown<.35f)text+=" A longer zigzag helps every tower at once.";
            return new Tip{Design=pick,Spot=spot,Text=text};
        }
    }
}
