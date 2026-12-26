using System;
using System.Collections.Generic;
namespace FrostMaze.Simulation
{
    /// <summary>What one lane's ground creeps would experience on a given tower layout.</summary>
    public sealed class LaneReport
    {
        public readonly List<V2> Path=new List<V2>();
        /// <summary>Share of speed lost at each path point.</summary>
        public readonly List<float> Drag=new List<float>();
        public float Length,Seconds;
        public bool Sealed;
        public float Slowdown=>Length<=0||Pace<=0?0:1-Length/Pace/Math.Max(.01f,Seconds);
        internal float Pace;
        /// <summary>The second road, when two are equally good and walkers take turns. Length and Seconds are then the average.</summary>
        public LaneReport Other;
        public IEnumerable<LaneReport> Ways{get{yield return this;if(Other!=null)yield return Other;}}
        /// <summary>Whether the other road ever strays from this one by more than a wall and its gaps.</summary>
        internal bool Parts(LaneReport other)
        {
            for(int i=0;i<other.Path.Count;i+=4){bool near=false;for(int k=0;k<Path.Count&&!near;k++)near=V2.Distance(Path[k],other.Path[i])<2.5f;if(!near)return true;}
            return false;
        }
    }
    /// <summary>
    /// Forecasts creep roads through towers that need not exist yet, on its own grid, so a player can
    /// judge a wall before paying for it. Follows the same fields and the same drag as living creeps.
    /// Never touches a World, and may run on another thread.
    /// </summary>
    public sealed class MazeSurvey
    {
        readonly Scenario config;readonly MazeGrid grid;readonly FlowNavigation navigation;
        readonly Dictionary<(float,float),int> placed=new Dictionary<(float,float),int>();
        static readonly TowerSpec Block=new TowerSpec();
        const float Stride=.25f;
        public MazeSurvey(Scenario scenario)
        {
            config=scenario;grid=new MazeGrid(scenario.Width,scenario.Height){Fences=scenario.Fences,Gates=scenario.Gates};
            foreach(var block in scenario.Terrain)grid.AddTerrain(block);
            navigation=new FlowNavigation(grid,scenario.NavigationStep,scenario.BreachCost);
        }
        /// <summary>Make the private grid hold exactly these one-by-one footprints. Overlaps are ignored.</summary>
        public void Arrange(IEnumerable<V2> cells)
        {
            var want=new HashSet<(float,float)>();foreach(var c in cells)want.Add((c.X,c.Y));
            var drop=new List<(float,float)>();foreach(var k in placed.Keys)if(!want.Contains(k))drop.Add(k);
            foreach(var k in drop){grid.Remove(placed[k]);placed.Remove(k);}
            foreach(var k in want)if(!placed.ContainsKey(k)){var t=grid.Build(k.Item1,k.Item2,Block);if(t!=null)placed[k]=t.Id;}
        }
        /// <summary>Whether somebody holds the boon that makes corners bite harder.</summary>
        public bool Crooked;
        public bool Ebb{set{grid.Tide(value);}}
        public LaneReport[] Measure(float speed=1.9f,float radius=.2f)
        {
            int lanes=Math.Max(1,config.Lanes.Length);var result=new LaneReport[lanes];
            for(int lane=0;lane<lanes;lane++){
                if(config.Fences.Length>0){result[lane]=Walk(lane,speed,radius,0);continue;}
                var left=result[lane]=Walk(lane,speed,radius,-1);if(left.Sealed)continue;var right=Walk(lane,speed,radius,1);
                if(!right.Sealed&&left.Parts(right)){left.Other=right;left.Length=(left.Length+right.Length)/2;left.Seconds=(left.Seconds+right.Seconds)/2;}
            }
            return result;
        }
        LaneReport Walk(int lane,float speed,float radius,int lean)
        {
            var report=new LaneReport{Pace=speed};
            var route=config.Lanes.Length==0?config.GroundRoute:config.Lanes[lane].GroundRoute;
            var at=config.Lanes.Length==0?config.Spawn:config.Lanes[lane].Spawn;
            report.Path.Add(at);report.Drag.Add(0);
            for(int c=0;c<route.Length;c++) {
                var goal=route[c];
                float region=c<route.Length-1&&!grid.Clear(goal,goal,radius)?1.25f+radius:0;
                var field=navigation.Get(goal,radius,false,region,lean);
                for(int guard=0;guard<6000;guard++) {
                    if(V2.Distance(at,goal)<(region>0?region:config.CheckpointRadius+radius))break;
                    var aim=navigation.Waypoint(field,at,out bool open,out _);
                    if(!open){report.Sealed=true;return report;}
                    var step=aim-at;float length=step.Length;
                    if(length<.001f)break;
                    if(length>Stride){step=step/length*Stride;length=Stride;}
                    at+=step;float drag=World.Drag(field.Winding[field.Index(at)],Crooked);
                    report.Length+=length;report.Seconds+=length/(speed*(1-drag));
                    report.Path.Add(at);report.Drag.Add(drag);
                }
            }
            return report;
        }
    }
}
