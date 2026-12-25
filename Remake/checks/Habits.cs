using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FrostMaze.Simulation;
/// <summary>
/// Does one tactic win everywhere? Records how a winning match on one map divided its coins between kinds of towers, wave by
/// wave, and plays that same division on every other map without a look at the wave list. The maze is built well on every map,
/// so what is compared is the tactic alone. A recipe should win at home and be punished away.
/// </summary>
static class Habits
{
    public static readonly string[] Maps={"iron","winter","sun","salt","gloam","keep"};static readonly string[] Roles={"heavy","crowd","slow","air","light"};
    static int Role(TowerDesign t)=>!t.Spec.TargetsGround?3:t.Spec.SlowFraction>0&&t.Cost<180?2:t.Spec.SplashRadius>.8f||t.Spec.ChainTargets>0?1:t.Cost<25?4:0;
    static int Owned(World w,Tower t)=>w.Config.Catalog[t.Design].Cost*(t.Level==1?1:t.Level==2?2:4);
    public sealed class Recipe{public float[,] Share=new float[20,5];public float[] Raised=new float[20];public Recipe[] Own;}
    /// <summary>What the ordinary player, who reads the wave list, ends up owning before each wave; the average of the map's orders.</summary>
    public static Recipe Learn(string map)
    {
        var r=new Recipe();int n=map=="iron"?8:4;var all=new float[n][,];
        Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=2},f=>{var got=new float[20,6];all[f]=got;Balance.Play(map,f,Difficulty.Normal,Balance.Solid,1,c=>c.StartingLives=5000,(w,wave)=>{float sum=Math.Max(1,w.Grid.Towers.Where(t=>t.Spec.Damage>0).Sum(t=>Owned(w,t)));foreach(var t in w.Grid.Towers)if(t.Spec.Damage>0){got[wave,Role(w.Config.Catalog[t.Design])]+=Owned(w,t)/sum;got[wave,5]+=(Owned(w,t)-w.Config.Catalog[t.Design].Cost)/sum;}});});
        for(int i=0;i<20;i++)for(int k=0;k<5;k++)r.Share[i,k]=all.Average(x=>x[i,k]);for(int i=0;i<20;i++)r.Raised[i]=all.Average(x=>x[i,5]);r.Own=all.Select(x=>{var o=new Recipe();for(int i=0;i<20;i++){for(int k=0;k<5;k++)o.Share[i,k]=x[i,k];o.Raised[i]=x[i,5];}return o;}).ToArray();return r;
    }
    /// <summary>One trip by the book: whatever kind is furthest behind its share is bought next, at the best spot going.</summary>
    static void Shop(World w,int next,Recipe book,(List<V2> cells,int walls,Dictionary<V2,float[]> reach,float slow) plan,int rowsWanted,int[] roster)
    {
        var c=w.Config;int filler=roster.OrderBy(d=>c.Catalog[d].Cost).First(),top=next<3?1:next<6?2:3;float keep=.05f*w.Gold;var shut=new HashSet<V2>();int L=w.LaneCount*(c.LowTides.Length>0?2:1);
        bool Put(V2 at,int d){w.Players[0].Position=new V2(at.X+.5f,at.Y+.5f);w.SelectedDesign=d;return w.Build(at.X,at.Y,out _);}
        for(int i=0;i<rowsWanted;i++){var q=plan.cells[i];if(w.Grid.At(q.X+.5f,q.Y+.5f)==null&&w.Gold-keep>=c.Catalog[filler].Cost)Put(q,filler);}
        // Kinds this order does not have are covered by its nearest kin.
        var has=roster.Where(d=>c.Catalog[d].Spec.Damage>0).Select(d=>Role(c.Catalog[d])).ToHashSet();var share=new float[5];
        for(int k=0;k<5;k++){int to=has.Contains(k)?k:(k==3?new[]{4,1,0,2}:k==4?new[]{0,3,1,2}:k==0?new[]{4,1,2,3}:k==1?new[]{0,4,2,3}:new[]{0,4,1,3}).First(has.Contains);share[to]+=book.Share[next,k];}
        for(int guard=0;guard<500;guard++) {
            var own=new float[5];float raised=0;foreach(var t in w.Grid.Towers)if(t.Spec.Damage>0){own[Role(c.Catalog[t.Design])]+=Owned(w,t);raised+=Owned(w,t)-c.Catalog[t.Design].Cost;}
            // Behind on upgrades: those first. Ahead: new towers first.
            float lean=raised<book.Raised[next]*own.Sum()?4:.25f;float wealth=own.Sum()+w.Gold;bool bought=false;
            foreach(int k in Enumerable.Range(0,5).Where(k=>share[k]>.02f).OrderBy(k=>(own[k]-share[k]*wealth)/share[k])) {
                float best=0;V2 spot=default;int design=-1;Tower up=null;var lane=new float[L];foreach(var t in w.Grid.Towers)if(t.Spec.Damage>0&&Role(c.Catalog[t.Design])==k&&plan.reach.TryGetValue(new V2(t.CellX,t.CellY),out var z))for(int l=0;l<L;l++)lane[l]+=Balance.Power(t.Spec)*(Balance.Seen(z,t.Spec,k==3,l)+.5f);
                float mean=lane.Average()+1;float Worth(float[] r,TowerSpec s,int lift){var q=s;if(lift>0){q=s.Copy();q.Damage*=(float)Math.Pow(c.UpgradeDamage,lift);q.Range+=.35f*lift;}float sum=0;for(int l=0;l<L;l++)sum+=(Balance.Seen(r,q,k==3,l)+.5f)/((lane[l]/mean+.1f)*(lane[l]/mean+.1f));return Balance.Power(q)*sum;}
                for(int i=0;i<plan.cells.Count;i++) {
                    if(i>=Math.Max(rowsWanted,6)&&i<plan.walls)continue;var cell=plan.cells[i];if(shut.Contains(cell))continue;var here=w.Grid.At(cell.X+.5f,cell.Y+.5f);var r=plan.reach[cell];
                    if(here==null||here.Design==filler&&here.Level==1)foreach(int d in roster){var t=c.Catalog[d];if(t.Spec.Damage<=0||Role(t)!=k||here!=null&&here.Design==d||t.WoodCost>0||!w.RequirementsMet(d))continue;float price=t.Cost-(here==null?0:w.SaleRefund(here.Id));if(price>w.Gold-keep)continue;float v=Worth(r,t.Spec,0)/Math.Max(3,price);if(v>best){best=v;spot=cell;design=d;up=null;}}
                    if(here!=null&&here.Spec.Damage>0&&Role(c.Catalog[here.Design])==k&&here.Level<top&&w.UpgradeCost(here)<=w.Gold-keep){float v=(Worth(r,here.Spec,1)-Worth(r,here.Spec,0))/w.UpgradeCost(here)*lean;if(v>best){best=v;up=here;design=-1;}}
                }
                if(best<=0)continue;if(up!=null){if(!w.Upgrade(up.Id,w.PathDue(up)?1:0,out _))shut.Add(new V2(up.CellX,up.CellY));}else if(!Put(spot,design))shut.Add(spot);bought=true;break;
            }
            if(!bought)break;
        }
    }
    public static (int lost,int[] leaks) Follow(string map,int f,Recipe book,Difficulty hard,float tough)
    {
        var plan=Balance.Plan(map,Balance.Solid.Rows);var c=Balance.Map(map);c.StartingLives=5000;for(int i=0;i<20;i++)c.Waves[i]=c.Waves[i].Scaled(tough,1);var w=new World(c,new MatchOptions{Difficulty=hard,Factions=new[]{f,0,0,0},AutomaticWaves=false});var leaks=new int[20];
        for(int k=0;k<20&&!w.Finished;k++){float wealth=w.Gold+w.Grid.Towers.Sum(t=>Owned(w,t));Shop(w,k,book,plan,Balance.RowsFor(map,Balance.Solid,c,c.Factions[f].Designs,wealth),c.Factions[f].Designs);int was=w.Lives;w.StartWave();for(int i=0;i<30*400&&w.WaveActive&&!w.Finished;i++)w.Step();if(!w.WaveActive&&!w.Finished)w.Step();leaks[k]=was-w.Lives;}
        return (leaks.Sum(),leaks);
    }
    /// <summary>--habits [map ...] [hard] [x1.2, tougher creeps]: lives each map's winning recipe costs on every map (or only the ones named).</summary>
    public static int Run(string[] a)
    {
        var books=new ConcurrentDictionary<string,Recipe>();float tough=a.Select(x=>x.StartsWith("x")?float.Parse(x.Substring(1),System.Globalization.CultureInfo.InvariantCulture):0).Max();if(tough<=0)tough=1;var hard=a.Contains("hard")?Difficulty.Hard:Difficulty.Normal;var play=a.Skip(1).Where(Maps.Contains).DefaultIfEmpty("").ToArray();if(play[0]=="")play=Maps;var clock=System.Diagnostics.Stopwatch.StartNew();foreach(var m in Maps)books[m]=Learn(m);
        foreach(var m in Maps)Console.WriteLine($"{m,-6} late shares "+string.Join(" ",Enumerable.Range(0,5).Select(k=>$"{Roles[k]} {books[m].Share[6,k]*100:0}>{books[m].Share[13,k]*100:0}>{books[m].Share[19,k]*100:0}"))+$" raised {books[m].Raised[6]*100:0}>{books[m].Raised[19]*100:0}");Console.Out.Flush();
        var jobs=(from to in play from of in Maps from f in Enumerable.Range(0,4) select (to,of,f)).ToArray();var got=new ConcurrentDictionary<(string,string,int),(int lost,int[] leaks)>();
        Parallel.ForEach(jobs,new ParallelOptions{MaxDegreeOfParallelism=3},j=>got[j]=Follow(j.to,j.f,j.of==j.to?books[j.of].Own[j.f]:books[j.of],hard,tough));int lives=Balance.Map("iron").StartingLives;
        Console.WriteLine($"lives lost per order (of {lives}); * = that order still wins");
        foreach(var to in play)foreach(var of in Maps){var g=Enumerable.Range(0,4).Select(f=>got[(to,of,f)]).ToArray();Console.WriteLine($"on {to,-6} with {of,-6}{(to==of?" HOME":"     ")} wins {g.Count(x=>x.lost<lives)}/4  "+string.Join(" ",g.Select(x=>(x.lost+(x.lost<lives?"*":"")).PadLeft(5)))+"  waves "+string.Join(",",Enumerable.Range(0,20).Select(k=>g.Sum(x=>x.leaks[k]))));}
        Console.WriteLine($"{clock.Elapsed.TotalSeconds:0}s");return 0;
    }
}
