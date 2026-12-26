using System;
using System.Collections.Generic;
using System.Linq;
using FrostMaze.Simulation;
using FrostMaze.Simulation.Online;
namespace FrostMaze.Tests
{
    /// <summary>Rules new to the remake: winding mazes slow walkers, and forgiving construction.</summary>
    public static class MazeCases
    {
        static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
        static Scenario Hall()
        {
            return new Scenario{Width=24,Height=40,StartingLives=99,Spawn=new V2(12,38.5f),GroundRoute=new[]{new V2(12,1.5f)},FlightRoute=new[]{new V2(12,1.5f)},Waves=new[]{new WaveSpec{Count=1,Health=1e6f}}};
        }
        // rows of wall across the hall, each with one opening, every `pitch` units
        static World Wall(int rows,bool alternate,int pitch=2)
        {
            var w=new World(Hall());w.TowersFire=false;
            for(int r=0;r<rows;r++)for(int x=0;x<24;x++) {
                bool open=alternate?(r%2==0?x>=22:x<2):x==11||x==12;
                if(!open)w.Grid.Build(x,8+r*pitch,new TowerSpec());
            }
            return w;
        }
        static (int ticks,float slowest,float travelled) Run(World w,bool air)
        {
            w.Spawn(new WaveSpec{Health=1e6f,Flying=air},w.Config.Spawn);var e=w.Enemies[0];int t=0;float drag=0,far=0;var last=e.Position;
            while(w.Enemies.Count>0&&t++<20000){w.Step();drag=Math.Max(drag,e.MazeDrag);far+=V2.Distance(last,e.Position);last=e.Position;}
            Check(t<20000,"creep never arrived");return(t,drag,far);
        }
        public static void WindingSlowsWalkers()
        {
            var open=Run(new World(Hall()),false);var gates=Run(Wall(8,false),false);var maze=Run(Wall(8,true),false);
            Check(open.slowest==0,"open road slowed a creep");Check(gates.slowest<.05f,"a straight corridor counted as a maze: "+gates.slowest);
            Check(maze.slowest>.25f&&maze.slowest<=World.MaximumDrag,"serpentine drag "+maze.slowest);
            float pace=maze.travelled/maze.ticks,free=open.travelled/open.ticks;Check(pace<free*.9f,"maze pace "+pace+" vs "+free);
        }
        public static void MoreTurnsSlowMore()
        {
            float before=0;foreach(int rows in new[]{1,2,4,8}) {
                var survey=new MazeSurvey(Hall());survey.Arrange(Wall(rows,true).Grid.Towers.Select(t=>new V2(t.CellX,t.CellY)));var lane=survey.Measure()[0];
                Check(!lane.Sealed&&lane.Slowdown>before,"adding turns did not slow further at "+rows+" rows: "+lane.Slowdown+" after "+before);before=lane.Slowdown;
            }
        }
        public static void FlyersIgnoreMazes()
        {
            var a=Run(new World(Hall()),true);var b=Run(Wall(8,true),true);Check(a.ticks==b.ticks&&b.slowest==0,"flyer noticed the maze");
        }
        public static void MixedTowersAreWeakAgainstFlyers()
        {
            float Hurt(bool air,bool ground,bool flying)
            {
                var c=Hall();c.MixedAirDamage=.5f;var w=new World(c);w.Grid.Build(12,30,new TowerSpec{Damage=10,Interval=.5f,Range=5,TargetsAir=air,TargetsGround=ground});
                w.Spawn(new WaveSpec{Health=1e6f,Flying=flying},new V2(12.5f,32));var e=w.Enemies[0];float before=e.Health;for(int i=0;i<6;i++)w.Step();return before-e.Health;
            }
            Check(Hurt(true,true,false)>0&&Math.Abs(Hurt(true,true,true)*2-Hurt(true,true,false))<.5f,"mixed tower: walker "+Hurt(true,true,false)+", flyer "+Hurt(true,true,true));
            Check(Math.Abs(Hurt(true,false,true)-Hurt(true,true,false))<.5f&&Hurt(true,false,false)==0,"dedicated anti-air lost its edge");
        }
        /// <summary>The heart of a maul: the same coins behind a finished maze must hold far more than on an open road.</summary>
        public static void MazesPayForThemselves()
        {
            foreach(var (iron,faction) in new[]{(false,1),(true,4)}) {
                // One wave alone is a rough measure, so three are averaged.
                float Mean(int rows)=>(float)Math.Exp(new[]{8,12,16}.AsParallel().Average(w=>Math.Log(Balance.Holds(iron?"iron":"winter",faction,w,rows))));float open=Mean(0),maze=Mean(3);
                Check(maze>open*1.5f,(iron?"Ironfold":"Rimewatch")+": three rows hold x"+maze.ToString("0.00")+", open road x"+open.ToString("0.00"));
            }
        }
        public static void SurveyMatchesCreeps()
        {
            var w=Wall(6,true);var survey=new MazeSurvey(w.Config);survey.Arrange(w.Grid.Towers.Select(t=>new V2(t.CellX,t.CellY)));var lane=survey.Measure()[0];var real=Run(w,false);
            Check(Math.Abs(lane.Seconds-real.ticks/30f)<real.ticks/30f*.08f,"forecast "+lane.Seconds+"s, creep took "+real.ticks/30f+"s");
            for(int x=22;x<24;x++)w.Grid.Build(x,8,new TowerSpec());survey.Arrange(w.Grid.Towers.Select(t=>new V2(t.CellX,t.CellY)));Check(survey.Measure()[0].Sealed,"sealed road not reported");
        }
        public static void GapsAreExact()
        {
            // Half-cell gaps let creeps through; touching corners and flush walls do not.
            foreach(var (offset,passes) in new[]{(0f,false),(.5f,true),(1f,true)}) {
                var s=new MazeSurvey(Hall());var cells=new List<V2>();for(int x=0;x<11;x++)cells.Add(new V2(x,20));for(float x=11+offset;x+1<=24;x++)cells.Add(new V2(x,20));
                if(offset==.5f)cells.Add(new V2(23,20));// seal the far end behind the shifted run
                s.Arrange(cells);var lane=s.Measure()[0];bool through=!lane.Sealed;Check(through==passes||offset==0&&!through,"gap "+offset+" passes="+through);
            }
            var d=new MazeSurvey(Hall());var stairs=new List<V2>();for(int x=0;x<24;x++)stairs.Add(new V2(x,15+x%2));d.Arrange(stairs);Check(d.Measure()[0].Sealed,"creeps squeezed between diagonal towers");
        }
        static World Paid(bool iron=true){var c=MapCases.Load(iron);c.BuilderEnabled=true;c.FreeRevision=true;return new World(c);}
        static List<V2> Free(World w,int n)
        {
            var list=new List<V2>();var p=w.BuilderPosition;for(int y=(int)p.Y-6;y<p.Y+7&&list.Count<n;y++)for(int x=(int)p.X-6;x<p.X+7&&list.Count<n;x++)if(w.CanBuild(x,y,out _))list.Add(new V2(x,y));
            Check(list.Count==n,"no room");return list;
        }
        static void Settle(World w){for(int i=0;i<2000&&w.QueuedBuilds>0;i++)w.Step();Check(w.QueuedBuilds==0,"queue stuck");}
        public static void SwapInPlace()
        {
            var w=Paid();var at=Free(w,1)[0];int gold=w.Gold;w.OrderBuild(at.X,at.Y,out _);Settle(w);w.SelectedDesign=1;
            Check(w.CanBuild(at.X,at.Y,out string why)&&why.StartsWith("Replaces"),"swap refused: "+why);Check(!w.CanBuild(at.X+.5f,at.Y,out _),"half overlap accepted");
            w.OrderBuild(at.X,at.Y,out _);Settle(w);Check(w.Grid.Towers.Count==1&&w.Grid.Towers[0].Design==1&&w.Gold==gold-w.Config.Catalog[1].Cost,"swap mischarged");
            Check(!w.CanBuild(at.X,at.Y,out _),"same design rebuilt on itself");
        }
        public static void FreshTowersRefundFully()
        {
            var w=Paid();var at=Free(w,1)[0];int gold=w.Gold;w.OrderBuild(at.X,at.Y,out _);Settle(w);w.Upgrade(w.Grid.Towers[0].Id,out _);
            Check(w.Sell(at.X+.5f,at.Y+.5f)&&w.Gold==gold,"fresh tower lost value");
            w.OrderBuild(at.X,at.Y,out _);Settle(w);w.StartWave();Check(w.SaleRefund(w.Grid.Towers[0].Id)==w.Config.Catalog[0].Refund,"refund stayed full after launch");
        }
        public static void QueueWaitsForGold()
        {
            var w=Paid();var c=Free(w,2);w.Players[0].Gold=w.Config.Catalog[0].Cost;Check(w.OrderBuild(c[0].X,c[0].Y,out _,true)&&w.OrderBuild(c[1].X,c[1].Y,out _,true),"plan beyond purse refused");
            for(int i=0;i<600;i++)w.Step();Check(w.Grid.Towers.Count==1&&w.QueuedBuilds==1&&w.Gold==0,"poor builder did not wait");w.Players[0].Gold=100;Settle(w);Check(w.Grid.Towers.Count==2,"builder did not resume");
        }
        public static void PlansNeverOverlap()
        {
            var w=Paid();w.Players[0].Gold=9999;var c=Free(w,2);w.OrderBuild(c[0].X,c[0].Y,out _,true);Check(!w.OrderBuild(c[0].X+.5f,c[0].Y,out _,true),"overlapping plan accepted");
            w.OrderBuild(c[1].X,c[1].Y,out _,true);Check(w.QueuedBuilds==2&&w.Unplan(c[1].X+.2f,c[1].Y+.2f)&&w.QueuedBuilds==1&&w.Unplan(c[0].X+.2f,c[0].Y+.2f)&&w.QueuedBuilds==0,"unplan failed");
        }
        public static void MazesStayDeterministic()
        {
            string Play(){var w=Paid();w.Players[0].Gold=9999;foreach(var c in Free(w,30))w.OrderBuild(c.X,c.Y,out _,true);w.StartWave();for(int i=0;i<1500;i++)w.Step();return StateDigest.Of(w);}
            Check(Play()==Play(),"two identical matches diverged");
        }
    }
}
