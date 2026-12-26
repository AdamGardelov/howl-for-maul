using System;
using System.Collections.Generic;
using System.Linq;
using FrostMaze.Simulation;
/// <summary>Where two roads are equally long, walkers take turns. Where one is shorter, they all take it.</summary>
static class SplitCases
{
    static void Check(bool ok,string what){if(!ok)throw new Exception(what);}
    static World Field(string map){var c=Balance.Map(map);c.StartingLives=9999;return new World(c,new MatchOptions{AutomaticWaves=false});}
    /// <summary>How many of a lane's walkers pass on either side of the map, by where they stray furthest from its middle.</summary>
    static (int Left,int Right) Sides(World w,int lane)
    {
        var far=new Dictionary<int,float>();float mid=w.Config.Width/2f;w.StartWave();
        for(int i=0;i<30*400&&w.WaveActive&&!w.Finished;i++){w.Step();foreach(var e in w.Enemies)if(e.Lane==lane&&!e.Spec.Flying){float x=e.Position.X-mid;if(!far.TryGetValue(e.Id,out float was)||Math.Abs(x)>Math.Abs(was))far[e.Id]=x;}}
        Check(!w.WaveActive,"wave never ended");return (far.Values.Count(x=>x<-6),far.Values.Count(x=>x>6));
    }
    public static void Turns()
    {
        var w=Field("winter");var roads=new MazeSurvey(w.Config).Measure();Check(roads[1].Other!=null,"the middle road does not split");Check(roads[0].Other==null&&roads[2].Other==null,"a side road splits");
        var (l,r)=Sides(w,1);Check(l>2&&Math.Abs(l-r)<=1,"uneven turns "+l+" "+r);
        // A row that lengthens the left road sends everybody right, and its mirror image evens things out again.
        var c=w.Config;w=Field("winter");var path=roads[1].Path;var low=path.First(p=>Math.Abs(p.X-32)>14);int y=0;var row=new List<V2>();var survey=new MazeSurvey(c);
        foreach(var p in path.Where(p=>p.X<18)) {
            y=(int)p.Y;int a=(int)p.X,b=a;w.Players[0].Gold=99999;w.SelectedDesign=0;while(a>1&&w.CanBuild(a-1,y,out _))a--;while(b<30&&w.CanBuild(b+1,y,out _))b++;if(b-a<4||b-a>16)continue;
            foreach(bool left in new[]{true,false}){row=Enumerable.Range(a,b-a+1).Where(x=>x!=(left?a:b)).Select(x=>new V2(x,y)).ToList();survey.Arrange(row);var s=survey.Measure();if(!s.Any(q=>q.Sealed)&&s[1].Other==null)goto found;}
        }
        throw new Exception("no row lengthens the left road");
        found:foreach(var q in row)Check(w.Grid.Build(q.X,q.Y,new TowerSpec{Damage=0})!=null,"row");(l,r)=Sides(w,1);Check(l==0&&r>4,"walkers took the longer road "+l+" "+r);
        foreach(var q in row)Check(w.Grid.Build(63-q.X,q.Y,new TowerSpec{Damage=0})!=null,"mirrored row");survey.Arrange(w.Grid.Towers.Select(t=>new V2(t.CellX,t.CellY)));Check(survey.Measure()[1].Other!=null,"a mirrored maze does not split");(l,r)=Sides(w,1);Check(l>2&&Math.Abs(l-r)<=1,"uneven turns in a mirrored maze "+l+" "+r);
    }
    public static void Fair()
    {
        foreach(string map in new[]{"iron","winter","sun","salt","gloam","keep"}) {
            var w=Field(map);bool fenced=w.Config.Fences.Length>0;var turns=new Dictionary<(int,string),int>();
            for(int k=0;k<5;k++){w.StartWave();var seen=new HashSet<int>();for(int i=0;i<30*400&&w.Pending>0;i++){w.Step();foreach(var e in w.Enemies.Where(e=>seen.Add(e.Id))){Check(fenced?e.Lean==0:e.Lean!=0||e.Spec==w.Listed(k).Brood,"lean on "+map);if(!e.Spec.Boss){turns.TryGetValue((e.Lane,k+e.Spec.Name),out int n);turns[(e.Lane,k+e.Spec.Name)]=n+e.Lean;}e.Health=0;}}w.Step();w.Step();Check(!w.WaveActive,"wave left over");while(w.Offer(0)!=null)w.ChooseBoon(0,out _);}
            foreach(var t in turns)Check(Math.Abs(t.Value)<=1,"uneven "+t.Key+" on "+map+" "+t.Value);
        }
        // The two fields measure the same true distances, mirrored.
        var g=new MazeGrid(32,32);var nav=new FlowNavigation(g);var goal=new V2(16,2);var a=nav.Get(goal,.2f,false,0,-1);var b=nav.Get(goal,.2f,false,0,1);
        for(int i=0;i<a.Distance.Length;i++){int m=i/a.Columns*a.Columns+a.Columns-1-i%a.Columns;Check(Math.Abs(a.Distance[i]-b.Distance[m])<.01f&&Math.Abs(a.Cost[i]-b.Cost[m])<.01f,"fields are not mirror images");}
    }
}
