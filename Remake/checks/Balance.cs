using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using FrostMaze.Simulation;
using FrostMaze.Tests;

/// <summary>
/// Plays whole campaigns with paid towers on a real maze, once per element, difficulty and player skill, and reports
/// the margin: how much tougher creeps could be before that player loses. Equal margins mean equal elements.
/// </summary>
static class Balance
{
    // Casual: a loose three-row maze, sloppy spots, part of the purse unspent. Solid: a decent maze. Expert: the whole corridor.
    public sealed class Skill{public string Name;public int Rows;public float Spend,Slop;}
    public static readonly Skill Casual=new Skill{Name="casual",Rows=1,Spend=.75f,Slop=.35f},Solid=new Skill{Name="solid",Rows=3,Spend=.95f,Slop=.10f},Expert=new Skill{Name="expert",Rows=6,Spend=1,Slop=0};
    public sealed class Outcome{public bool Won;public int Lives,Wave,Towers;public List<int> Leaks=new List<int>();public float Slowdown;}
    /// <summary>Rough search while tuning: one shopping habit, a narrower range.</summary>
    /// <summary>Always take this boon when it is dealt, or this path; -1 and 0 leave it to the bot.</summary>
    public static int Boons=-1,Paths;
    /// <summary>Orders the bot fights with where lumber can bring more; everyone it can get unless told otherwise.</summary>
    static readonly int Allies=int.TryParse(Environment.GetEnvironmentVariable("ALLIES"),out int allies)?allies:4;
    public static bool Quick;public static RemakeRules.Tuning Trial;
    static int Orders(string map)=>map=="iron"?8:4;
    public static Scenario Map(bool iron)=>Map(iron?"iron":"winter");
    public static Scenario Map(string map)=>RemakeRules.Apply(MapCases.Load(map),Trial);
    static readonly ConcurrentDictionary<(string,int),(List<V2> cells,int walls,Dictionary<V2,float[]> reach,float slow)> plans=new ConcurrentDictionary<(string,int),(List<V2>,int,Dictionary<V2,float[]>,float)>();
    /// <summary>Serpentine rows across the shared corridor, nearest the gate first, each checked to leave every road open.</summary>
    public static (List<V2> cells,int walls,Dictionary<V2,float[]> reach,float slow) Plan(string map,int rows)=>plans.GetOrAdd((map,rows),key=>{
        var c=Map(map);var w=new World(c);var survey=new MazeSurvey(c);var cells=new List<V2>();var ends=new List<int>();rowEnds[key]=ends;int made=0;w.Players[0].Gold=99999;
        w.SelectedDesign=0;int lanesN=c.Lanes.Length*(c.LowTides.Length>0?2:1);
        // Where there is a tide, every road counts twice: once at high water and once at low.
        LaneReport[] Look(){survey.Ebb=false;var high=survey.Measure();if(c.LowTides.Length==0)return high;survey.Ebb=true;return high.Concat(survey.Measure()).ToArray();}var spent=new HashSet<int>();
        // Always work on the quickest road, from the gate outwards, so no lane is left as a shortcut.
        while(made<rows*lanesN&&spent.Count<lanesN) {
            survey.Arrange(cells);var before=Look();int lane=Enumerable.Range(0,lanesN).Where(l=>!spent.Contains(l)).OrderBy(l=>before[l].Seconds).First();
            float base0=before[lane].Seconds;var path=before[lane].Path;List<V2> pick=null;var tried=new HashSet<int>();
            for(int i=path.Count-1;i>=0&&pick==null;i--) {
                int y=(int)path[i].Y,mid=(int)path[i].X;if(y<4||!tried.Add(y)||!w.CanBuild(mid,y,out string _))continue;
                int a=mid,b=mid;while(a>1&&w.CanBuild(a-1,y,out _))a--;while(b<62&&w.CanBuild(b+1,y,out _))b++;if(b-a<4||b-a>(map=="sun"?48:map=="salt"?24:16))continue;
                if(cells.Any(q=>Math.Abs(q.Y-y)<2&&q.X>=a-1&&q.X<=b+1))continue;
                float best=3;foreach(bool left in new[]{true,false}){var row=new List<V2>();for(int x=a;x<=b;x++)if(left?x!=a:x!=b)row.Add(new V2(x,y));survey.Arrange(cells.Concat(row));var after=Look();if(after.Any(l=>l.Sealed)||after[lane].Seconds-base0<best)continue;best=after[lane].Seconds-base0;pick=row;}
            }
            if(pick==null){spent.Add(lane);continue;}cells.AddRange(pick);made++;ends.Add(cells.Count);
        }
        survey.Arrange(cells);var lanes=Look();
        // seconds an average creep (ground, then air) spends within 3..6.5 units of each cell
        var walls=cells.Count;var beside=new List<V2>();var road=lanes.SelectMany(l=>l.Ways).SelectMany(l=>l.Path.Where((_,i)=>i%2==0)).ToArray();
        for(int x=1;x<63;x++)for(int y=1;y<63;y++){var q=new V2(x+.5f,y+.5f);if(cells.Contains(new V2(x,y)))continue;float d=road.Min(z=>V2.Distance(z,q));if(d<1.3f||d>3.2f||!w.CanBuild(x,y,out _))continue;beside.Add(new V2(x,y));}
        cells=new List<V2>(cells);int spare=0;
        // the busiest spots first: most road within a middling range
        foreach(var q in beside.OrderByDescending(q=>road.Count(z=>V2.Distance(z,new V2(q.X+.5f,q.Y+.5f))<4.5f)).ThenBy(q=>q.X*64+q.Y)){if(spare>=60)break;survey.Arrange(cells.Append(q));if(Look().Any(l=>l.Sealed))continue;cells.Add(q);spare++;}
        survey.Arrange(cells);lanes=Look();
        var reach=new Dictionary<V2,float[]>();foreach(var q in cells){int L=lanes.Length;var t=new float[16*L];var at=new V2(q.X+.5f,q.Y+.5f);
            for(int k=0;k<L;k++){foreach(var l in lanes[k].Ways)for(int i=1;i<l.Path.Count;i++){float d=V2.Distance(at,l.Path[i]),s=V2.Distance(l.Path[i],l.Path[i-1])/1.9f/(1-l.Drag[i])/(lanes[k].Other==null?1:2);for(int r=0;r<8;r++)if(d<=3+r*.5f)t[16*k+r]+=s;}}
            for(int k=0;k<L;k++){var lane=c.Lanes[k%c.Lanes.Length];var from=lane.Spawn;foreach(var to in lane.FlightRoute){float len=V2.Distance(from,to);for(float f=0;f<len;f+=.25f){float d=V2.Distance(at,from+(to-from)/len*f);for(int r=0;r<8;r++)if(d<=3+r*.5f)t[16*k+8+r]+=.25f/2.3f;}from=to;}}
            reach[q]=t;}
        return (cells,walls,reach,lanes.Average(l=>l.Slowdown));
    });
    static readonly ConcurrentDictionary<(string,int),List<int>> rowEnds=new ConcurrentDictionary<(string,int),List<int>>();
    /// <summary>How many maze cells somebody this rich would have built: whole rows, for at most a third of it all.</summary>
    public static int RowsFor(string map,Skill skill,Scenario c,int[] roster,float wealth){Plan(map,skill.Rows);int cheapest=roster.Min(d=>c.Catalog[d].Cost);return rowEnds[(map,skill.Rows)].Where(e=>e*cheapest<=.3f*wealth).DefaultIfEmpty(0).Max();}
    static float Crowd(TowerSpec s,float blast)=>1+(Math.Min(2.4f,s.SplashRadius*1.35f)+.65f*Math.Min(5,s.ChainTargets))*blast+.75f*s.Extra;
    public static float Power(TowerSpec s)=>s.Damage/s.Interval*Crowd(s,1);
    /// <summary>The same for somebody who knows this map's creeps.</summary>
    static float Power(TowerSpec s,Scenario c,WaveSpec v){float d=s.Damage*Forecast.Edge(s,v);if(!s.Pierces)d=World.Pierce(d,v);if(v.Shell>0)d*=v.Health/(v.Health+v.Shell/(1f+s.Cracks)*d);return d/s.Interval*Crowd(s,c.BlastShare);}
    public static float Seen(float[] t,TowerSpec s,bool air,int lane){int o=16*lane+(air?8:0);float r=Math.Max(0,Math.Min(6.99f,(s.Range-3)*2));int i=(int)r;float k=r-i;return t[o+i]*(1-k)+t[o+Math.Min(7,i+1)]*k;}
    /// <summary>One shopping trip before wave `next`: maze first when firepower suffices, otherwise the best value weapon, swap or upgrade.</summary>
    static void Shop(World w,int next,string map,Skill skill,(List<V2> cells,int walls,Dictionary<V2,float[]> reach,float slow) plan,int[] roster,Random rng)
    {
        var c=w.Config;
        // Lumber brings further orders in, up to as many as ALLIES says; then every tower on this side is on offer.
        if(c.FactionWoodUnlocks){for(int k=1;k<Allies&&w.Wood>0;k++)w.ChooseFaction((w.Players[w.ActivePlayer].Faction+1)%c.Factions.Length,out _);roster=Enumerable.Range(0,c.Factions.Length).Where(w.FactionUnlocked).SelectMany(q=>c.Factions[q].Designs).ToArray();}
        int filler=roster.OrderBy(d=>c.Catalog[d].Cost).First();float purse(){return w.Gold;}
        bool Put(V2 at,int d){w.Players[w.ActivePlayer].Position=new V2(at.X+.5f,at.Y+.5f);w.SelectedDesign=d;bool ok=w.Build(at.X,at.Y,out string why);if(!ok&&Environment.GetEnvironmentVariable("WHY")!=null)Console.WriteLine($"{at.X},{at.Y} d{d} gold {w.Gold}: {why}");return ok;}
while(w.Offer(w.ActivePlayer) is int[] hand) {
            // An average player: any of the three will do, except those only a maze built around them can use.
            var fine=Enumerable.Range(0,3).Where(i=>(BoonKind)hand[i]!=BoonKind.LoneWolves&&(BoonKind)hand[i]!=BoonKind.EasyComeEasyGo).ToArray();w.ChooseBoon(fine.Length==0?0:Boons>=0&&Array.IndexOf(hand,Boons)>=0?Array.IndexOf(hand,Boons):fine[rng.Next(fine.Length)],out _);
        }
        // What each design is worth to this player at every level, boons included.
        var fit=new Dictionary<(int,int,int),TowerSpec>();TowerSpec Fit(int d,int level,int path){if(!fit.TryGetValue((d,level,path),out var s)){var from=w.Grid.Towers.Find(t=>t.Design==d&&w.TowerOwner(t.Id)==w.ActivePlayer);s=w.Fitted(from??new Tower{Id=-1,Design=d,CellX=-9,CellY=-9,Spec=c.Catalog[d].Spec},level,path);s.Range=c.Catalog[d].Spec.Range+.35f*(level-1)+(path==2&&s.Range>c.Catalog[d].Spec.Range+1.3f?1:0);fit[(d,level,path)]=s;}return s;}
var shut=new HashSet<V2>();var swapped=new HashSet<V2>();int swaps=0;bool once=Environment.GetEnvironmentVariable("FLIP")==null;float reserve=(1-skill.Spend)*purse();float wealth=purse()+w.Grid.Towers.Sum(t=>c.Catalog[t.Design].Cost*(t.Level==1?1:t.Level==2?2:4));
            // Only whole rows slow anyone, so buy as many as a third of everything owned pays for, and finish them.
            int rowsWanted=RowsFor(map,skill,c,roster,wealth);
            for(int guard=0;guard<700;guard++) {
                // How ready are we for what is coming? Weigh the next few waves, nearest first.
                int roads=w.LaneCount,L=roads*(c.LowTides.Length>0?2:1);var gl=new float[L];float needG=0,needA=0;var foe=new WaveSpec();for(int i=next;i<Math.Min(c.Waves.Length,next+5);i++){var v=w.PreviewWave(i);float need=v.Health*v.Count/(1+.35f*(i-next));if(v.Flying&&i>next+2)continue;if(v.Flying)needA=Math.Max(needA,need);else needG=Math.Max(needG,need);if(!v.Flying&&(v.Armour>foe.Armour||v.Shell>0&&foe.Shell==0))foe=v;float chief=v.Chief==null?0:1.3f*v.Chief.Health/(1+.35f*(i-next));needG=Math.Max(needG,chief);for(int l=0;l<L;l++)if(l>=roads==c.LowTide(i))gl[l]=Math.Max(gl[l],Math.Max(v.Flying?0:need,chief));}
                // Everyone can read the wave list, so flyers on it always get a fair share of the purse, however frail they are.
                if(needA>0)needA=Math.Max(needA,.45f*needG);
                // Every lane has to hold on its own: what counts is the damage a creep takes on its road, lane by lane.
                var haveG=new float[L];var haveA=new float[L];for(int l=0;l<L;l++){haveG[l]=1+.05f*needG;haveA[l]=1+.05f*needA;}
                foreach(var t in w.Grid.Towers){var cell=new V2(t.CellX,t.CellY);if(!plan.reach.TryGetValue(cell,out var r)||t.Spec.Damage<=0)continue;for(int l=0;l<L;l++){if(t.Spec.TargetsGround)haveG[l]+=Power(t.Spec,c,foe)*(Seen(r,t.Spec,false,l)+.5f);if(t.Spec.TargetsAir)haveA[l]+=Power(t.Spec)*(t.Spec.TargetsGround?c.MixedAirDamage:1)*(Seen(r,t.Spec,true,l)+.5f);}}
                bool firepowerFirst=Enumerable.Range(0,L).Any(l=>gl[l]/haveG[l]>.7f)||needA/haveA.Take(roads).Min()>.7f;
                V2 hole=default;bool gap=false;for(int i=0;i<rowsWanted&&!gap;i++)if(!shut.Contains(plan.cells[i])&&w.Grid.At(plan.cells[i].X+.5f,plan.cells[i].Y+.5f)==null){hole=plan.cells[i];gap=true;}
                if(gap&&(!firepowerFirst||guard>2*L)&&c.Catalog[filler].Cost<=purse()-reserve){if(!Put(hole,filler))shut.Add(hole);continue;}
                var wg=haveG.Select((h,l)=>gl[l]/(h*h)).ToArray();var wa=haveA.Select((h,l)=>l<roads?needA/(h*h):0).ToArray();
                double best=0;V2 spot=default;int design=-1;Tower up=null;
                bool Lift(Tower t){int path=0;if(w.PathDue(t)){path=Paths>0?Paths:1;if(Paths==0){var r=plan.reach[new V2(t.CellX,t.CellY)];float Of(TowerSpec q){float sum=0;for(int l=0;l<L;l++)sum+=(q.TargetsGround?wg[l]*(Seen(r,q,false,l)+.5f):0)+(q.TargetsAir?wa[l]*(q.TargetsGround&&!q.FullAir?c.MixedAirDamage:1)*(Seen(r,q,true,l)+.5f):0);return Power(q,c,foe)*sum;}path=Of(Fit(t.Design,3,2))>Of(Fit(t.Design,3,1))?2:1;}}return w.Upgrade(t.Id,path,out _);}
                int full=0;for(int i=0;i<plan.walls;i++)if(w.Grid.At(plan.cells[i].X+.5f,plan.cells[i].Y+.5f)!=null)full++;int goal=1;
                for(int ci=0;ci<plan.cells.Count;ci++) {
                    // A planned wall row is only bought in order; free spots beside the road are always on offer.
                    if(ci>=Math.Max(rowsWanted,6)&&ci<plan.walls)continue;
                    var cell=plan.cells[ci];if(shut.Contains(cell))continue;var here=w.Grid.At(cell.X+.5f,cell.Y+.5f);var r=plan.reach[cell];
                    float Worth(TowerSpec q){if(q.Damage<=0)return 0;float sum=0;for(int l=0;l<L;l++)sum+=(q.TargetsGround?wg[l]*(Seen(r,q,false,l)+.5f):0)+(q.TargetsAir?wa[l]*(q.TargetsGround&&!q.FullAir?c.MixedAirDamage:1)*(Seen(r,q,true,l)+.5f):0);return Power(q,c,foe)*sum;}
                    (float,int) Top(int d){float a=Worth(Fit(d,3,1)),b=Worth(Fit(d,3,2));return b>a?(b,2):(a,1);}
                    if(here!=null&&w.TowerOwner(here.Id)!=w.ActivePlayer)continue;float now=here==null?0:Worth(here.Spec);double noise=1-skill.Slop*rng.NextDouble();
                    foreach(int d in roster) {
                        var t=c.Catalog[d];if(t.Spec.Damage<=0||here!=null&&(swapped.Contains(cell)||here.Design==d||c.Catalog[here.Design].WoodCost>0)||t.WoodCost>w.Wood||!w.RequirementsMet(d))continue;
                        float back=here==null?0:w.SaleRefund(here.Id);
                        for(int level=1;level<=(next<3?1:next<6?2:3);level++) { // nobody opens with one costly tower and three empty roads
                            float price=t.Cost*(level==1?1:level==2?2:4)-back;if(price>purse()-reserve)break;
                            float gain=(level==3?Top(d).Item1:Worth(Fit(d,level,0)))-now;if(t.Spec.SlowFraction>0&&level==1&&w.Grid.Towers.Count(q=>q.Spec.SlowFraction>0&&V2.Distance(q.Center,new V2(cell.X+.5f,cell.Y+.5f))<5)==0)for(int l=0;l<L;l++)gain+=.25f*haveG[l]*wg[l]*Math.Min(1,Seen(r,t.Spec,false,l)/3)*t.Spec.SlowFraction*c.SlowShare;
                            double score=gain/Math.Max(3,price)*noise;if(score>best){best=score;spot=cell;design=d;goal=level;up=null;}
                        }
                    }
                    if(here!=null&&next>1&&here.Spec.Damage>0&&here.Level<(next<6?2:3)&&w.UpgradeCost(here)<=purse()-reserve){double score=((here.Level==2?Top(here.Design).Item1:Worth(Fit(here.Design,2,0)))-Worth(Fit(here.Design,here.Level,0)))/w.UpgradeCost(here)*noise;if(score>best){best=score;up=here;design=-1;}}
                }
                if(best<=0)break;if(up!=null){if(!Lift(up))shut.Add(new V2(up.CellX,up.CellY));}else{bool swap=w.Grid.At(spot.X+.5f,spot.Y+.5f)!=null;if(swap){swaps++;if(once)swapped.Add(spot);}if(!Put(spot,design)){shut.Add(spot);continue;}var built=w.Grid.At(spot.X+.5f,spot.Y+.5f);for(int l=1;l<goal&&built!=null;l++)Lift(built);}
            }
            if(Environment.GetEnvironmentVariable("WHY")!=null)Console.WriteLine($"trip: {swaps} swaps, {w.Grid.Towers.Count} towers, {w.Gold} left");
            if(w.Wood>0&&roster.Length==7)foreach(int d in roster.Take(6))if(!w.Grid.Towers.Any(t=>t.Design==d)){var cell=plan.cells.FirstOrDefault(q=>w.Grid.At(q.X+.5f,q.Y+.5f) is Tower t&&t.Design==filler&&w.Grid.Towers.Count(z=>z.Design==filler)>1);if(cell.X>0)Put(cell,d);}
    }
    public static Outcome Play(string map,int faction,Difficulty difficulty,Skill skill,float health=1,Action<Scenario> tweak=null,Action<World,int> shopped=null,int players=1,int holding=-1)
    {
        var plan=Plan(map,skill.Rows);var c=Map(map);tweak?.Invoke(c);for(int i=0;i<c.Waves.Length;i++)c.Waves[i]=c.Waves[i].Scaled(health,1);
        var w=new World(c,new MatchOptions{Difficulty=difficulty,PlayerCount=players,Factions=Enumerable.Range(0,4).Select(i=>(faction+i)%c.Factions.Length).ToArray(),AutomaticWaves=false});if(holding>=0)w.Players[0].Boons=1<<holding;var rng=new Random(7);var o=new Outcome{Slowdown=plan.slow};
        while(!w.Finished) {
            int next=w.WaveIndex+1;if(next>=c.Waves.Length)break;for(int p=0;p<players;p++){w.SelectPlayer(p);Shop(w,next,map,skill,plan,c.Factions[w.Players[p].Faction].Designs,rng);}w.SelectPlayer(0);if(Environment.GetEnvironmentVariable("SHOP")!=null)Console.WriteLine($"order {faction} {difficulty} w{next+1} gold {w.Gold} rows {plan.cells.Take(plan.walls).Count(q=>w.Grid.At(q.X+.5f,q.Y+.5f)!=null)}/{plan.walls} "+string.Join(" ",w.Grid.Towers.GroupBy(z=>c.Catalog[z.Design].Name+z.Level).Select(z=>z.Key+"x"+z.Count())));
            shopped?.Invoke(w,next);int leaked=w.Leaked;w.StartWave();for(int i=0;i<30*1200&&w.WaveActive&&!w.Finished;i++)w.Step();if(!w.WaveActive&&!w.Finished)w.Step();o.Leaks.Add(w.Leaked-leaked);
        }
        o.Won=w.Won;o.Lives=w.Lives;o.Wave=w.WaveIndex+1;o.Towers=w.Grid.Towers.Count;return o;
    }
    /// <summary>--counsel iron|winter|sun faction casual|solid: what the advisor says before each wave of one simulated match.</summary>
    public static int Counsel(string[] a)
    {
        string map=a[1];int f=int.Parse(a[2]);var skill=a[3]=="solid"?Solid:Casual;var plan=Plan(map,skill.Rows);var c=Map(map);c.StartingLives=9999;var w=new World(c,new MatchOptions{Factions=new[]{f,0,0,0},AutomaticWaves=false});var rng=new Random(7);var survey=new MazeSurvey(c);var names=Enumerable.Range(1,w.LaneCount).Select(i=>"R"+i).ToArray();
        for(int k=0;k<20;k++) {
            void Ask(string when){survey.Arrange(w.Grid.Towers.Select(t=>new V2(t.CellX,t.CellY)));var clock=System.Diagnostics.Stopwatch.StartNew();var q=new Advisor(w,names).Study(survey.Measure());Console.WriteLine($"w{k+1} {when} {w.Gold}g {string.Join("/",q.Next.Hold.Select(z=>z.ToString("0.0")))} {clock.ElapsedMilliseconds}ms");foreach(var t in q.Tips.Take(2))Console.WriteLine($"     {(t.Urgent?"!":" ")} {t.Title} | {t.Text}");}
            Ask("before shopping");Shop(w,k,map,skill,plan,c.Factions[f].Designs,rng);Ask("after shopping ");int was=w.Leaked;w.StartWave();for(int i=0;i<30*300&&w.WaveActive;i++)w.Step();w.Step();Console.WriteLine($"     -> leaked {w.Leaked-was}");
        }
        return 0;
    }
    /// <summary>--advice iron|winter|sun: sets every forecast beside what the wave then did, so the words the player reads mean something.</summary>
    public static int Advice(string[] a)
    {
        string map=a[1];int n=Orders(map);var jobs=from f in Enumerable.Range(0,n) from s in new[]{Casual,Solid} from h in a.Length>3?new[]{float.Parse(a[3],System.Globalization.CultureInfo.InvariantCulture)}:new[]{.8f,1.3f} select (f,s,h);var rows=new ConcurrentBag<(float x,float leak,bool air,bool boss,string text)>();
        Parallel.ForEach(jobs,new ParallelOptions{MaxDegreeOfParallelism=2},j=>{
            var plan=Plan(map,j.s.Rows);var c=Map(map);for(int i=0;i<20;i++)c.Waves[i]=c.Waves[i].Scaled(j.h,1);c.StartingLives=9999;var w=new World(c,new MatchOptions{Factions=new[]{j.f,0,0,0},AutomaticWaves=false});var rng=new Random(7);
            for(int k=0;k<20&&!w.Finished;k++){Shop(w,k,map,j.s,plan,c.Factions[j.f].Designs,rng);var survey=new MazeSurvey(c);survey.Arrange(w.Grid.Towers.Select(t=>new V2(t.CellX,t.CellY)));survey.Ebb=w.Grid.Ebb;var v=w.PreviewWave(k);var q=Forecast.Of(c,Forecast.Guns(w),survey.Measure(),v,k,w.ChiefLane(k));int was=w.Leaked;w.StartWave();for(int i=0;i<30*300&&w.WaveActive;i++)w.Step();w.Step();float got=w.Leaked-was;rows.Add((q.Worst,got/(v.Count*w.LaneCount),v.Flying,v.Chief!=null,$"w{k+1} f{j.f} {j.s.Name} x{j.h} hold {string.Join("/",q.Hold.Select(z=>z.ToString("0.00")))} boss {q.Boss:0.00} leaked {got}"));}
        });
        foreach(var g in rows.GroupBy(r=>(r.air,r.boss)).OrderBy(g=>g.Key))foreach(var b in g.GroupBy(r=>r.x<.4f?0:r.x<.6f?.4f:r.x<.8f?.6f:r.x<1?.8f:r.x<1.25f?1:r.x<1.6f?1.25f:r.x<2.2f?1.6f:r.x<3?2.2f:3).OrderBy(b=>b.Key))Console.WriteLine($"air {g.Key.air} boss {g.Key.boss} hold>={b.Key:0.00}: {b.Count(),3} waves, leaked any {b.Count(r=>r.leak>0)*100/b.Count()}%, over a tenth {b.Count(r=>r.leak>.1f)*100/b.Count()}%");
        if(a.Length>2)foreach(var r in rows.OrderBy(r=>r.text))Console.WriteLine(r.text);return 0;
    }
    /// <summary>For each wave, the health multiplier (against the listed wave) this player's defence can absorb with at most two leaks.</summary>
    public static float[] Capacity(string map,int f,Skill skill,Action<Scenario> tweak=null)
    {
        // Two shopping habits, best result per wave: people settle on what works, so one odd purchase must not decide the tuning.
        var a=Capacity(map,f,skill,7,tweak);if(Quick)return a;var b=Capacity(map,f,new Skill{Name=skill.Name,Rows=skill.Rows,Spend=skill.Spend,Slop=skill.Slop+.18f},19,tweak);return a.Zip(b,Math.Max).ToArray();
    }
    static float[] Capacity(string map,int f,Skill skill,int seed,Action<Scenario> tweak)
    {
        var plan=Plan(map,skill.Rows);var c=Map(map);c.FreeRevision=false;tweak?.Invoke(c);var w=new World(c,new MatchOptions{Factions=new[]{f,0,0,0},AutomaticWaves=false});var rng=new Random(seed);var result=new float[c.Waves.Length+4];
        for(int n=0;n<c.Waves.Length;n++) {
            Shop(w,n,map,skill,plan,c.Factions[f].Designs,rng);
            if(Environment.GetEnvironmentVariable("SHOP")!=null)Console.WriteLine($"r{skill.Rows} w{n+1} gold {w.Gold} wood {w.Wood} towers {w.Grid.Towers.Count} fill {plan.cells.Take(plan.walls).Count(q=>w.Grid.At(q.X+.5f,q.Y+.5f)!=null)} "+string.Join(" ",w.Grid.Towers.GroupBy(z=>c.Catalog[z.Design].Name+z.Level).Select(z=>z.Key+"x"+z.Count())));
            bool Holds(float m,bool boss=false) {
                var arena=Map(map);var v=c.Waves[n];arena.Economy=false;arena.Waves=new[]{Alone(v,m,boss)};
                var t=new World(arena,new MatchOptions{AutomaticWaves=false});int spare=boss?9:2;foreach(var q in w.Grid.Towers)t.Grid.Build(q.CellX,q.CellY,q.Spec.Copy());int ticks=0;t.StartWave();for(int i=0;i<30*400&&t.WaveActive&&t.Leaked<=spare;i++){t.Step();ticks++;}if(Environment.GetEnvironmentVariable("HOLD")!=null)Console.WriteLine($"H r{skill.Rows} w{n+1} x{m:0.00} time {ticks/30} leaked {t.Leaked} alive {t.Enemies.Count} towers {w.Grid.Towers.Count}->{t.Grid.Towers.Count} drag {(t.Enemies.Count>0?t.Enemies.Average(z=>z.MazeDrag):0):0.00}");return t.Leaked<=spare&&!t.WaveActive;
            }
            float Edge(bool boss){float lo=Quick?.25f:.05f,hi=Quick?10:80;for(int i=0;i<(Quick?5:8);i++){float mid=(float)Math.Sqrt(lo*hi);if(Holds(mid,boss))lo=mid;else hi=mid;}return (float)Math.Sqrt(lo*hi);}
            result[n]=Edge(false);if(c.Waves[n].Chief!=null)result[c.Waves.Length+n/5]=Edge(true);
            w.Players[0].Gold+=w.KillGold(n)*c.Waves[n].Count*w.LaneCount+w.ClearGold(n)+(c.Waves[n].Chief?.KillGold??0);w.Players[0].Wood+=c.Waves[n].WoodReward;
        }
        return result;
    }
    /// <summary>The wave without its boss, or a boss with nothing but one harmless walker per road.</summary>
    static WaveSpec Alone(WaveSpec v,float m,bool boss=false){var c=v.Scaled(m,1);if(boss){c.Count=1;c.Health=1;c.Flying=false;c.Trait=Trait.None;c.Escort=null;c.Brood=null;}else c.Chief=null;return c;}
    static float Mean(IEnumerable<float> v)=>(float)Math.Exp(v.Average(x=>Math.Log(x)));
    /// <summary>--tune iron|winter|sun: level the elements, then fit each wave to a margin that tightens as the match goes on.</summary>
    public static int Tune(string[] a)
    {
        string map=a[1];int n=Orders(map),threads=map=="winter"?1:2;Quick=true;var t=RemakeRules.For(map);Trial=t;var air=Map(map).Waves.Select(w=>w.Flying).ToArray();string F(IEnumerable<float> v)=>string.Join(",",v.Select(x=>x.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)+"f"));
        float[][] All(Skill s){var r=new float[n][];Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=threads},f=>r[f]=Capacity(map,f,s));return r;}
        int rounds=a.Length>2?int.Parse(a[2]):4;
        for(int round=0;round<rounds;round++) {
            var r=All(Solid);var wave=Enumerable.Range(0,24).Select(i=>Mean(r.Select(x=>x[i]))).ToArray();
            var g=r.Select(x=>Mean(Enumerable.Range(0,20).Where(i=>!air[i]).Select(i=>x[i]/wave[i]))).ToArray();var s=r.Select(x=>Mean(Enumerable.Range(0,20).Where(i=>air[i]).Select(i=>x[i]/wave[i]))).ToArray();
            Console.WriteLine($"round {round} ground spread {F(g)} air spread {F(s)}\n  waves {F(wave)}");
            t.Climb??=Enumerable.Repeat(.13f,n).ToArray();
            // Strength in the first six waves against the last ten bends the element's price curve; the rest of the gap moves its damage.
            float Part(float[] x,int a,int b)=>Mean(Enumerable.Range(a,b-a).Where(i=>!air[i]).Select(i=>x[i]/wave[i]));
            Console.WriteLine($"  early {F(r.Select(x=>Part(x,0,6)))} late {F(r.Select(x=>Part(x,10,20)))}");
            for(int f=0;f<n;f++){float bend=(float)Math.Log(Part(r[f],10,20)/Part(r[f],0,6));t.Climb[f]=Math.Clamp(t.Climb[f]-.16f*bend/(1+.35f*round),-.3f,.5f);g[f]*=(float)Math.Exp(-.35f*bend);}
            for(int f=0;f<n;f++){t.Ground[f]*=(float)Math.Pow(g[f],-.5/(1+.35*round));t.Air[f]=Math.Clamp(t.Air[f]*(float)Math.Pow(s[f],-.5/(1+.35*round)),.3f,4f);}
            for(int i=0;i<20;i++)t.Health[i]*=(float)Math.Pow(wave[i]/(1.7f-.4f*i/19),1/(1+.25*round));
            for(int b=0;b<4;b++)t.Boss[b]*=(float)Math.Pow(wave[20+b]/(1.7f-.4f*(b*5+4)/19),1/(1+.25*round));
            Console.WriteLine($"  Boss=new[]{{{F(t.Boss.Select(x=>(float)Math.Round(x)))}}},\n  Health=new[]{{{F(t.Health.Select(x=>(float)Math.Round(x)))}}},\n  Ground=new[]{{{F(t.Ground)}}},Air=new[]{{{F(t.Air)}}},Climb=new[]{{{F(t.Climb)}}}");Console.Out.Flush();
        }
        var casual=All(Casual);var expert=All(Expert);Console.WriteLine("casual waves "+F(Enumerable.Range(0,24).Select(i=>Mean(casual.Select(x=>x[i])))));Console.WriteLine("expert waves "+F(Enumerable.Range(0,24).Select(i=>Mean(expert.Select(x=>x[i])))));return 0;
    }
    /// <summary>--capacity iron|winter|sun casual|solid|expert: one line of wave capacities per element, for the tuning notes.</summary>
    public static int Survey(string[] a)
    {
        string map=a[1];var skill=new[]{Casual,Solid,Expert}.First(s=>s.Name==a[2]);int n=Orders(map);var r=new float[n][];Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=3},f=>r[f]=Capacity(map,f,skill));
        for(int f=0;f<n;f++)Console.WriteLine($"{a[1]} {a[2]} {f} "+string.Join(" ",r[f].Select(x=>x.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture))));return 0;
    }
    /// <summary>--rows iron|winter|sun faction: what a longer maze is worth when every coin is spent well.</summary>
    public static int Rows(string[] a)
    {
        string map=a[1];int f=int.Parse(a[2]);var rows=new[]{0,1,3,6};var r=new string[rows.Length];
        Parallel.For(0,rows.Length,new ParallelOptions{MaxDegreeOfParallelism=4},i=>{var s=new Skill{Name="r",Rows=rows[i],Spend=1,Slop=0};var x=Capacity(map,f,s);var p=Plan(map,rows[i]);r[i]=$"{a[1]} {f} rows {rows[i]} cells {p.walls} slow {p.slow*100:0}% mean {Mean(x):0.00} : "+string.Join(" ",x.Select(v=>v.ToString("0.0")));});
        foreach(var x in r)Console.WriteLine(x);return 0;
    }
    /// <summary>How tough a wave (against the listed one) the coins earned by then can hold, behind this many maze rows.</summary>
    public static float Holds(string map,int f,int wave,int rows)
    {
        var plan=Plan(map,rows);var c=Map(map);var w=new World(c,new MatchOptions{Factions=new[]{f,0,0,0},AutomaticWaves=false});for(int j=0;j<wave;j++)w.Players[0].Gold+=w.KillGold(j)*c.Waves[j].Count*w.LaneCount+w.ClearGold(j);
        Shop(w,wave,map,new Skill{Name="r",Rows=rows,Spend=1,Slop=0},plan,c.Factions[f].Designs,new Random(7));float lo=.05f,hi=20;
        for(int q=0;q<6;q++){float m=(float)Math.Sqrt(lo*hi);var arena=Map(map);var v=c.Waves[wave];arena.Economy=false;arena.Waves=new[]{Alone(v,m)};var t=new World(arena,new MatchOptions{AutomaticWaves=false});foreach(var z in w.Grid.Towers)t.Grid.Build(z.CellX,z.CellY,z.Spec.Copy());t.StartWave();for(int s=0;s<30*400&&t.WaveActive&&t.Leaked<3;s++)t.Step();if(t.Leaked<3&&!t.WaveActive)lo=m;else hi=m;}
        return (float)Math.Sqrt(lo*hi);
    }
    /// <summary>--worth iron|winter|sun wave: one shopping trip with everything earned so far, then how tough a wave each maze depth holds.</summary>
    public static int Worth(string[] a)
    {
        string map=a[1];int n=int.Parse(a[2])-1;var rows=new[]{0,1,3,6};int nf=Orders(map);var got=new float[rows.Length,nf];var info=new string[rows.Length];
        Parallel.For(0,rows.Length*nf,new ParallelOptions{MaxDegreeOfParallelism=4},k=>{int i=k/nf,f=k%nf;var plan=Plan(map,rows[i]);var c=Map(map);var w=new World(c,new MatchOptions{Factions=new[]{f,0,0,0},AutomaticWaves=false});
            for(int j=0;j<n;j++)w.Players[0].Gold+=w.KillGold(j)*c.Waves[j].Count*w.LaneCount+w.ClearGold(j);int gold=w.Gold;Shop(w,n,map,new Skill{Name="r",Rows=rows[i],Spend=1,Slop=0},plan,c.Factions[f].Designs,new Random(7));
            float lo=.05f,hi=80;string note="";for(int q=0;q<8;q++){float m=(float)Math.Sqrt(lo*hi);var arena=Map(map);var v=c.Waves[n];arena.Economy=false;arena.Waves=new[]{Alone(v,m)};var t=new World(arena,new MatchOptions{AutomaticWaves=false});foreach(var z in w.Grid.Towers)t.Grid.Build(z.CellX,z.CellY,z.Spec.Copy());int had=t.Grid.Towers.Count,ticks=0;t.StartWave();for(int s=0;s<30*400&&t.WaveActive&&t.Leaked<3;s++){t.Step();ticks++;}if(t.Leaked<3&&!t.WaveActive)lo=m;else{hi=m;note=$"broke at x{m:0.0}: {ticks/30}s, {had-t.Grid.Towers.Count} towers lost";}}note+=$" left {w.Gold} "+string.Join(" ",w.Grid.Towers.GroupBy(z=>c.Catalog[z.Design].Name+z.Level).Select(z=>z.Key+"x"+z.Count()));
            got[i,f]=(float)Math.Sqrt(lo*hi);if(f==0)info[i]=$"gold {gold} walls {plan.walls} slow {plan.slow*100:0}% {note}";});
        for(int i=0;i<rows.Length;i++){var v=Enumerable.Range(0,nf).Select(f=>got[i,f]).ToArray();Console.WriteLine($"{a[1]} wave {n+1} rows {rows[i]} holds {Mean(v):0.00}  ({string.Join(" ",v.Select(x=>x.ToString("0.0")))})  {info[i]}");}return 0;
    }
    /// <summary>--roster iron|winter|sun: every tower as it stands after tuning.</summary>
    public static int Roster(string[] a)
    {
        string map=a[1];var c=Map(map);for(int f=0;f<c.Factions.Length;f++)foreach(int d in c.Factions[f].Designs){var t=c.Catalog[d];var s=t.Spec;Console.WriteLine($"{f} {t.Name,-18} {t.Cost,4}g dmg {s.Damage,7:0.0} every {s.Interval:0.00} range {s.Range:0.0} splash {s.SplashRadius:0.0} chain {s.ChainTargets} slow {s.SlowFraction:0.00} {(s.TargetsGround?"ground ":"")}{(s.TargetsAir?"air":"")}  dps/g {s.Damage/s.Interval/t.Cost:0.00}");}return 0;
    }
    /// <summary>--layout iron|winter|sun rows: draws the test player's maze with the roads through it.</summary>
    public static int Layout(string[] a)
    {
        string map=a[1];var p=Plan(map,int.Parse(a[2]));var c=Map(map);var w=new World(c);var survey=new MazeSurvey(c);var g=new char[64,64];
        for(int x=0;x<64;x++)for(int y=0;y<64;y++)g[x,y]=w.CanBuild(x,y,out _)?'.':' ';var before=survey.Measure();survey.Arrange(p.cells);var lanes=survey.Measure();
        for(int l=0;l<lanes.Length;l++)foreach(var q in lanes[l].Path)g[Math.Clamp((int)q.X,0,63),Math.Clamp((int)q.Y,0,63)]=(char)('a'+l);for(int i=0;i<p.cells.Count;i++)g[(int)p.cells[i].X,(int)p.cells[i].Y]=i<p.walls?'#':'o';
        for(int y=63;y>=0;y--){var row="";for(int x=0;x<64;x++)row+=g[x,y];Console.WriteLine($"{y,2} {row}");}
        Console.WriteLine("seconds "+string.Join(" ",before.Select((b,i)=>$"{b.Seconds:0.0}->{lanes[i].Seconds:0.0} slowed {lanes[i].Slowdown*100:0}%")));return 0;
    }
    public static float Margin(string map,int f,Difficulty d,Skill s,Action<Scenario> tweak=null)
    {
        float lo=.15f,hi=6;for(int i=0;i<7;i++){float mid=(float)Math.Sqrt(lo*hi);if(Play(map,f,d,s,mid,tweak).Won)lo=mid;else hi=mid;}return (float)Math.Sqrt(lo*hi);
    }
    public static readonly (Difficulty,Skill)[] Match={(Difficulty.Relaxed,Casual),(Difficulty.Normal,Solid),(Difficulty.Hard,Expert)};
    /// <summary>--chief iron|winter|sun order wave: how a boss fares against a finished maze, second by second.</summary>
    public static int Chief(string[] a)
    {
        string map=a[1];int f=int.Parse(a[2]),at=int.Parse(a[3])-1;var skill=Casual;var plan=Plan(map,skill.Rows);var c=Map(map);c.StartingLives=5000;var w=new World(c,new MatchOptions{Difficulty=Difficulty.Relaxed,Factions=new[]{f,0,0,0},AutomaticWaves=false});var rng=new Random(7);
        while(w.WaveIndex<at){Shop(w,w.WaveIndex+1,map,skill,plan,c.Factions[f].Designs,rng);w.StartWave();for(int i=0;i<30*400&&w.WaveActive;i++){w.Step();if(w.WaveIndex==at&&i%60==0){var e=w.Enemies.FirstOrDefault(q=>q.Spec.Boss);if(e!=null)Console.WriteLine($"{i/30,3}s at {e.Position.X:0.0},{e.Position.Y:0.0} lane {e.Lane} health {e.Health:0} shield {e.Shield:0} near {w.Grid.Towers.Count(t=>V2.Distance(t.Center,e.Position)<=t.Spec.Range&&t.Spec.TargetsGround&&t.Spec.Damage>0)} stunned {w.Grid.Towers.Count(t=>t.Stunned>0)} others {w.Enemies.Count-1} leaked {w.Leaked}");}}}
        return 0;
    }
    /// <summary>--stuck iron|winter|sun order difficulty: who is still on the road when a wave runs past four minutes, and why.</summary>
    public static int Stuck(string[] a)
    {
        string map=a[1];int f=int.Parse(a[2]);var (d,skill)=Match[int.Parse(a[3])];var plan=Plan(map,skill.Rows);var c=Map(map);var w=new World(c,new MatchOptions{Difficulty=d,Factions=new[]{f,0,0,0},AutomaticWaves=false});var rng=new Random(7);
        while(!w.Finished&&w.WaveIndex<19){Shop(w,w.WaveIndex+1,map,skill,plan,c.Factions[f].Designs,rng);w.StartWave();int i=0;for(;i<30*240&&w.WaveActive&&!w.Finished;i++)w.Step();if(w.Finished){Console.WriteLine($"lost on wave {w.WaveIndex+1}");return 0;}if(!w.WaveActive)continue;
            Console.WriteLine($"wave {w.WaveIndex+1} still going, pending {w.Pending}");for(int k=0;k<6;k++){foreach(var e in w.Enemies)Console.WriteLine($"  +{k*2}s #{e.Id} {e.Spec.Name} {e.Spec.Trait} at {e.Position.X:0.00},{e.Position.Y:0.00} lane {e.Lane} check {e.Checkpoint} left {e.Remaining:0.0} health {e.Health:0}/{e.Spec.Health:0} drag {e.MazeDrag:0.00} slow {e.SlowFraction:0.00} radius {e.Spec.Radius} vel {e.Velocity.X:0.000},{e.Velocity.Y:0.000} aim {e.IntendedDirection.X:0.00},{e.IntendedDirection.Y:0.00} dest {e.Destination.X:0.00},{e.Destination.Y:0.00} slip {e.Slip} seen {e.Watched} detour {e.DetourTicks} blocked {e.Blocked} near {w.Grid.Towers.Count(t=>V2.Distance(t.Center,e.Position)<=t.Spec.Range&&t.Spec.TargetsGround&&t.Spec.Damage>0)}");for(int q=0;q<(k==0?7:53);q++)w.Step();}return 1;}
        Console.WriteLine($"finished at wave {w.WaveIndex+1}, lives {w.Lives}");return 0;
    }
    /// <summary>--refine iron|winter|sun rounds: play whole matches with lives to spare and nudge whatever lets too much, or too little, through.</summary>
    public static int Refine(string[] a)
    {
        string map=a[1];int n=Orders(map),rounds=int.Parse(a[2]);var t=RemakeRules.For(map);Trial=t;string F(IEnumerable<float> v)=>string.Join(",",v.Select(x=>x.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)+"f"));
        for(int round=0;round<rounds;round++) {
            var leaks=new int[3,n][];Parallel.For(0,3*n,new ParallelOptions{MaxDegreeOfParallelism=3},j=>{var (d,s)=Match[j/n];leaks[j/n,j%n]=Play(map,j%n,d,s,1,c=>c.StartingLives=5000).Leaks.ToArray();});
            float step=1/(1+.25f*round);bool Boss(int[] l,int w)=>w%5==4&&l[w]>=10;int Plain(int[] l,int w)=>l[w]-(Boss(l,w)?10:0);
            float Sum(int m,int f){float x=0;for(int w=0;w<20;w++)x+=Math.Min(12,Plain(leaks[m,f],w))+(Boss(leaks[m,f],w)?10:0);return x;}
            for(int m=0;m<3;m++)Console.WriteLine($"round {round} {Match[m].Item1,-8} "+string.Join(" ",Enumerable.Range(0,n).Select(f=>Sum(m,f).ToString().PadLeft(3)))+"  bosses "+string.Join(" ",Enumerable.Range(0,4).Select(b=>Enumerable.Range(0,n).Count(f=>Boss(leaks[m,f],b*5+4))))+"  waves "+string.Join(",",Enumerable.Range(0,20).Select(w=>Enumerable.Range(0,n).Sum(f=>Plain(leaks[m,f],w)))));
            for(int w=0;w<20;w++){float x=0;for(int f=0;f<n;f++)x+=.8f*Math.Min(8,Plain(leaks[0,f],w))+Math.Min(8,Plain(leaks[1,f],w))+.5f*Math.Min(8,Plain(leaks[2,f],w));x/=n;t.Health[w]*=(float)Math.Exp(step*(x<.25f?.05f:x<.9f?0:-Math.Min(.22f,.07f*x)));}
            for(int b=0;b<4;b++){float x=0;for(int f=0;f<n;f++)for(int m=0;m<3;m++)if(Boss(leaks[m,f],b*5+4))x+=m==0?1.2f:m==1?1:.6f;x/=n;t.Boss[b]*=(float)Math.Exp(step*(x<.2f?.08f:x<.45f?0:-Math.Min(.28f,.16f*x)));}
            var all=Enumerable.Range(0,n).Select(f=>8+Sum(0,f)*.8f+Sum(1,f)+Sum(2,f)*.5f).ToArray();float mid=(float)Math.Exp(all.Average(x=>Math.Log(x)));for(int f=0;f<n;f++){float k=(float)Math.Pow(all[f]/mid,.10*step);t.Ground[f]*=k;t.Air[f]*=k;}
            Console.WriteLine($"  Boss=new[]{{{F(t.Boss.Select(x=>(float)Math.Round(x)))}}},Health=new[]{{{F(t.Health.Select(x=>(float)Math.Round(x)))}}},\n  Ground=new[]{{{F(t.Ground)}}},Air=new[]{{{F(t.Air)}}}");Console.Out.Flush();
        }
        return 0;
    }
    /// <summary>--power map [hands|paths|teams]: how much tougher creeps could be before a solid player loses, with each boon held from the start, with every tower on one path, and with two to four builders sharing the purse.</summary>
    public static int Power(string[] a)
    {
        string map=a[1];int n=Orders(map);var what=a.Length>2?a[2]:"";var jobs=new List<(string name,int boon,int path,int players)>{("plain",-1,0,1)};
        if(what!="paths"&&what!="teams")for(int b=0;b<Boon.All.Length;b++)jobs.Add((((BoonKind)b).ToString(),b,0,1));if(what!="hands"&&what!="teams"){jobs.Add(("first path",-1,1,1));jobs.Add(("second path",-1,2,1));}if(what!="hands"&&what!="paths")for(int k=2;k<=4;k++)jobs.Add((k+" players",-1,0,k));
        var got=new ConcurrentDictionary<(int,int),float>();
        foreach(int path in jobs.Select(j=>j.path).Distinct()){Paths=path;Parallel.ForEach(jobs.SelectMany((j,i)=>Enumerable.Range(0,n).Select(f=>(i,f,j))).Where(q=>q.j.path==path),new ParallelOptions{MaxDegreeOfParallelism=3},q=>{
            float lo=.5f,hi=3;for(int i=0;i<5;i++){float mid=(float)Math.Sqrt(lo*hi);if(Play(map,q.f,Difficulty.Normal,Solid,mid,q.j.players>1?null:c=>c.Boons=false,null,q.j.players,q.j.boon).Won)lo=mid;else hi=mid;}got[(q.i,q.f)]=(float)Math.Sqrt(lo*hi);});}
        for(int i=0;i<jobs.Count;i++)Console.WriteLine($"{map,-6} {jobs[i].name,-19} {Math.Exp(Enumerable.Range(0,n).Average(f=>Math.Log(got[(i,f)]/got[(0,f)]))):0.00}   "+string.Join(" ",Enumerable.Range(0,n).Select(f=>got[(i,f)].ToString("0.00"))));return 0;
    }
    public static int Run(string[] a)
    {
        var only=a.Length>1?a[1]:"";bool margins=a.Contains("margin");var jobs=new List<(string map,int f,int m)>();
        foreach(string map in new[]{"winter","iron","sun","salt","gloam","keep"})if(only==""||only=="margin"||only==map)for(int f=0;f<Orders(map);f++)for(int m=0;m<3;m++)jobs.Add((map,f,m));
        var rows=new ConcurrentDictionary<(string,int,int),string>();var watch=System.Diagnostics.Stopwatch.StartNew();
        Parallel.ForEach(jobs,new ParallelOptions{MaxDegreeOfParallelism=3},j=>{var (d,s)=Match[j.m];var o=Play(j.map,j.f,d,s);string t=$"{(o.Won?"won ":"LOST")} wave {o.Wave,2} lives {o.Lives,2} towers {o.Towers,3} slow {o.Slowdown*100:0}% leaks {string.Join(",",o.Leaks)}";if(margins)t=$"margin {Margin(j.map,j.f,d,s):0.00}  "+t;rows[(j.map,j.f,j.m)]=t;});
        foreach(var j in jobs)Console.WriteLine($"{j.map,-6} {j.f} {Match[j.m].Item1,-8} {rows[(j.map,j.f,j.m)]}");Console.WriteLine($"{watch.Elapsed.TotalSeconds:0}s");return 0;
    }
}
