using System;using System.Linq;using System.Collections.Generic;using FrostMaze.Simulation;
static class MazeProbe{public static int Run(){
 foreach(int width in new[]{4,6,8,12,22})foreach(int rows in new[]{2,5,10}){
  var c=new Scenario{Width=width,Height=40,StartingLives=99,Spawn=new V2(width/2f,38.5f),GroundRoute=new[]{new V2(width/2f,1.5f)},FlightRoute=new[]{new V2(width/2f,1.5f)},Waves=new[]{new WaveSpec{Count=1}}};
  var s=new MazeSurvey(c);var cells=new List<V2>();for(int r=0;r<rows;r++)for(int x=0;x<width;x++)if(r%2==0?x<width-1:x>0)cells.Add(new V2(x,8+r*2));s.Arrange(cells);var l=s.Measure()[0];
  Console.WriteLine($"width {width,2} rows {rows,2}: length {l.Length,6:0.0} (x{l.Length/37:0.00}) time {l.Seconds,5:0.0}s slowdown {l.Slowdown*100,4:0}% peak {l.Drag.Max()*100:0}%");}
 foreach(bool iron in new[]{true,false})foreach(bool direct in new[]{false,true}){var c=FrostMaze.Tests.MapCases.Load(iron);if(direct)c.DirectRoads();var w=System.Diagnostics.Stopwatch.StartNew();var v=new MazeSurvey(c);var l=v.Measure();long first=w.ElapsedMilliseconds;v.Arrange(new[]{new V2(20,20)});w.Restart();v.Measure();
  Console.WriteLine((iron?"Ironfold":"Rimewatch")+(direct?" direct ":" waypoints ")+string.Join(" | ",l.Select(x=>$"{x.Length:0.0} via x={x.Path[x.Path.Count/2].X:0},{x.Path[x.Path.Count/2].Y:0}"))+$"  first {first}ms again {w.ElapsedMilliseconds}ms");}
 return 0;}}
