using System;
using System.Collections.Generic;
namespace FrostMaze.Simulation
{
    /// <summary>
    /// Finds the builder's way on foot. Terrain is always solid. Towers are walked around too, and only
    /// squeezed past when no open way exists, so nobody can wall their own builder in.
    /// An unreachable goal leads to the closest spot that can be reached.
    /// </summary>
    public static class BuilderPath
    {
        public const float Radius=.2f;
        const float Step=.5f,Squeeze=400;
        public static List<V2> Find(MazeGrid grid,V2 from,V2 goal)
        {
            var route=new List<V2>();
            if(grid.Clear(from,goal,Radius)){route.Add(goal);return route;}
            int cols=(int)Math.Ceiling(grid.Width/Step),rows=(int)Math.Ceiling(grid.Height/Step),n=cols*rows;
            V2 Point(int i)=>new V2((i%cols+.5f)*Step,(i/cols+.5f)*Step);
            var cost=new float[n];var back=new int[n];var done=new bool[n];for(int i=0;i<n;i++){cost[i]=float.PositiveInfinity;back[i]=-1;}
            var open=new SortedSet<(float Total,int Index)>();
            void Reach(int i,float c,int via){if(c+.00001f>=cost[i])return;if(!float.IsPositiveInfinity(cost[i]))open.Remove((cost[i]+V2.Distance(Point(i),goal),i));cost[i]=c;back[i]=via;open.Add((c+V2.Distance(Point(i),goal),i));}
            // Leave from the samples around the builder; if it somehow stands in terrain, from the nearest open one.
            int cx=(int)(from.X/Step),cy=(int)(from.Y/Step);
            for(int y=Math.Max(0,cy-1);y<=Math.Min(rows-1,cy+1);y++)for(int x=Math.Max(0,cx-1);x<=Math.Min(cols-1,cx+1);x++) {
                int i=x+y*cols;var p=Point(i);if(grid.TerrainClear(from,p,Radius,true))Reach(i,V2.Distance(from,p)+Squeeze*grid.TowerIntersections(from,p,Radius),-1);
            }
            if(open.Count==0) {
                int near=-1;float least=float.PositiveInfinity;for(int i=0;i<n;i++){float d=V2.Distance(from,Point(i));if(d<least&&grid.TerrainClear(Point(i),Point(i),Radius,true)){least=d;near=i;}}
                if(near<0)return route;Reach(near,least,-1);
            }
            int best=-1;float closest=float.PositiveInfinity;bool arrived=false;
            while(open.Count>0) {
                var item=open.Min;open.Remove(item);int at=item.Index;if(done[at])continue;done[at]=true;var a=Point(at);
                float gap=V2.Distance(a,goal);if(gap<closest-.00001f&&(cost[at]<Squeeze||best<0)){closest=gap;best=at;}
                if(gap<=Step*1.5f&&grid.Clear(a,goal,Radius)){best=at;arrived=true;break;}
                int ax=at%cols,ay=at/cols;
                for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++) {
                    int x=ax+dx,y=ay+dy;if(dx==0&&dy==0||x<0||y<0||x>=cols||y>=rows)continue;int next=x+y*cols;if(done[next])continue;
                    var b=Point(next);if(!grid.TerrainClear(a,b,Radius,true))continue;
                    Reach(next,cost[at]+V2.Distance(a,b)+Squeeze*grid.TowerIntersections(a,b,Radius),at);
                }
            }
            if(best<0)return route;
            var raw=new List<V2>();for(int i=best;i>=0;i=back[i])raw.Add(Point(i));raw.Reverse();if(arrived)raw.Add(goal);
            // Pull the stair-stepped line taut wherever the shortcut is open.
            var spot=from;for(int i=0;i<raw.Count;){int far=i;while(far+1<raw.Count&&grid.Clear(spot,raw[far+1],Radius))far++;spot=raw[far];route.Add(spot);i=far+1;}
            return route;
        }
    }
}
