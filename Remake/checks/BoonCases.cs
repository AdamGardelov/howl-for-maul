using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using FrostMaze.Simulation;
using FrostMaze.Simulation.Online;
/// <summary>The gift after a boss and the fork at level three: offered fairly, kept, saved and the same on every computer.</summary>
static class BoonCases
{
    static void Check(bool ok,string what){if(!ok)throw new Exception(what);}
    static readonly string[] maps={"iron","winter","sun","salt","gloam","keep"};
    static World Field(string map,int f,int gold=100000,Action<Scenario> tweak=null){var c=Balance.Map(map);tweak?.Invoke(c);var w=new World(c,new MatchOptions{Factions=new[]{f,0,0,0},AutomaticWaves=false});w.Players[0].Gold=gold;return w;}
    static Tower Put(World w,int design,float x,float y){w.SelectedDesign=design;w.Players[0].Position=new V2(x+.5f,y-1);Check(w.Build(x,y,out string why),why);w.Players[0].Position=w.Players[0].Destination=new V2(x+.5f,y-1);return w.Grid.At(x+.5f,y+.5f);}
    /// <summary>A level spot of three by three on which anything may be built.</summary>
    static V2 Clearing(World w,int design){w.SelectedDesign=design;foreach(var c in Balance.Plan("iron",8).cells)for(int d=0;d<1;d++){bool all=true;for(int y=-1;y<=1&&all;y++)for(int x=-1;x<=1&&all;x++){w.Players[0].Position=new V2(c.X+x+.5f,c.Y+y-1);all=w.CanBuild(c.X+x,c.Y+y,out _);}if(all)return c;}throw new Exception("no clearing");}
    public static void Paths()
    {
        foreach(string map in maps)foreach(var t in Balance.Map(map).Catalog){var two=TowerPath.For(t.Spec);Check(two.Length==2&&two.All(p=>p.Name.Length>0&&p.Text.Length>0),"paths of "+t.Name);}
        var w=Field("iron",0);int gun=w.Config.Factions[0].Designs.First(d=>TowerPath.For(w.Config.Catalog[d].Spec)[0].Name=="Twin Shot");var at=Clearing(w,gun);var a=Put(w,gun,at.X,at.Y);var b=Put(w,gun,at.X+1,at.Y);
        Check(w.Upgrade(a.Id,out string why),why);int gold=w.Gold;Check(!w.Upgrade(a.Id,out why)&&w.Gold==gold&&a.Level==2,"level three without a path");Check(!w.Upgrade(a.Id,3,out _),"a third path");var seen=w.Fitted(a,3,2);
        Check(w.Upgrade(a.Id,2,out why)&&a.Path==2&&a.Level==3&&w.Gold<gold,why);Check(a.Spec.Damage==seen.Damage&&a.Spec.Range==seen.Range&&a.Spec.Pierces,"the preview lied");Check(!w.Upgrade(a.Id,1,out _),"two paths at once");
        Check(w.Upgrade(b.Id,out _)&&w.Upgrade(b.Id,1,out _)&&b.Spec.Extra==1,"twin shot");
        // A banner on a wall lifts the towers touching it, and only while it stands.
        w=Field("iron",1);int wall=w.Config.Factions[1].Designs.FirstOrDefault(d=>w.Config.Catalog[d].Spec.Damage<=0,-1);for(int f=0;wall<0&&f<w.Config.Factions.Length;f++){w=Field("iron",f);wall=w.Config.Factions[f].Designs.FirstOrDefault(d=>w.Config.Catalog[d].Spec.Damage<=0,-1);}
        if(wall<0)return;gun=w.Config.Factions[w.Players[0].Faction].Designs.First(d=>w.Config.Catalog[d].Spec.Damage>0);at=Clearing(w,gun);var g=Put(w,gun,at.X,at.Y);var far=Put(w,gun,at.X,at.Y+1);var m=Put(w,wall,at.X+1,at.Y);float hit=g.Spec.Damage;w.Upgrade(m.Id,out _);Check(w.Upgrade(m.Id,1,out why),why);
        Check(Math.Abs(g.Spec.Damage-hit*(1+TowerPath.BannerDamage))<.01f&&far.Spec.Damage==hit,"banner "+g.Spec.Damage+" "+far.Spec.Damage);Check(w.Sell(m.Center.X,m.Center.Y)&&Math.Abs(g.Spec.Damage-hit)<.01f,"the banner outlived its wall");
    }
    static void Win(World w){w.StartWave();for(int i=0;i<30*600&&w.WaveActive&&!w.Finished;i++){foreach(var e in w.Enemies)e.Health=0;w.Step();}Check(!w.WaveActive&&!w.Finished,"wave never ended");}
    public static void Offers()
    {
        foreach(string map in maps) {
            var w=Field(map,0);Check(w.Offer(0)==null,"a gift before any boss");for(int k=0;k<4;k++){Win(w);Check(w.Offer(0)==null,"a gift without a boss");}Win(w);var three=w.Offer(0);Check(three!=null&&three.Distinct().Count()==3,"no three gifts after the boss of "+map);
            var c=w.Config;var back=World.Resume(c,w.Save());Check(back.Offer(0).SequenceEqual(three)&&StateDigest.Of(back)==StateDigest.Of(w),"gifts lost in the save");Check(!w.ChooseBoon(3,out _),"a fourth gift");Check(w.ChooseBoon(1,out _)&&w.Holds(0,(BoonKind)three[1])&&!w.Holds(0,(BoonKind)three[0]),"wrong gift");Check(!w.ChooseBoon(0,out _)&&w.Offer(0)==null,"chose twice");
            for(int k=0;k<4;k++)Win(w);Check(w.Offer(0)==null,"early gift");w.StartWave();for(int i=0;i<30*600&&w.WaveActive&&!w.Finished;i++){foreach(var e in w.Enemies)e.Health=0;w.Step();}Check(w.Offer(0)!=null&&!w.Offer(0).Contains(three[1]),"the same gift again");
        }
    }
    public static void Gifts()
    {
        var w=Field("iron",0);var c=w.Config;var designs=c.Factions[0].Designs;int gun=designs.First(d=>c.Catalog[d].Spec.Damage>0);var at=Clearing(w,gun);var t=Put(w,gun,at.X,at.Y);var bare=t.Spec.Copy();
        void Take(BoonKind b){w.Players[0].Boons=0;w.Players[0].Offers.Clear();w.Players[0].Offers.AddRange(new[]{(int)b,0,1});Check(w.ChooseBoon(0,out string why),why);}
        Take(BoonKind.LongReach);Check(t.Spec.Range>bare.Range+.5f,"reach");Take(BoonKind.LoneWolves);Check(t.Spec.Damage>bare.Damage*1.3f,"alone");var near=Put(w,gun,at.X+1,at.Y);Check(Math.Abs(t.Spec.Damage-bare.Damage)<.01f,"no longer alone");
        Take(BoonKind.CheapCraft);int cheap=w.UpgradeCost(t);w.Players[0].Boons=0;Check(cheap<w.UpgradeCost(t),"cheap craft");Take(BoonKind.GiantKillers);Check(t.Spec.Giant>0,"giants");Take(BoonKind.SharpPoints);Check(t.Spec.Pierces,"points");
        Take(BoonKind.EasyComeEasyGo);w.Upgrade(t.Id,out _);Win(w);Check(w.SaleRefund(t.Id)==t.Paid*9/10,"refund");
        var open=Field("iron",0,100,s=>s.StartingLives=30);open.StartWave();for(int i=0;i<30*400&&open.WaveActive&&!open.Finished&&open.Lives>15;i++)open.Step();Check(open.Lives<=22&&!open.Finished,"nothing leaked");int lives=open.Lives;open.Players[0].Offers.AddRange(new[]{(int)BoonKind.MendTheGate,0,1});open.ChooseBoon(0,out _);Check(open.Lives==lives+Boon.Mends,"mend "+lives+" "+open.Lives);
        // Crooked roads bite where the road bends, for everybody.
        Check(World.Drag(1.2f,true)>World.Drag(1.2f)&&World.Drag(9,true)<=Boon.MostBends,"drag");
    }
    /// <summary>Two computers, one boss, one gift each and a tower at its fork: both must see the same world.</summary>
    public static void Together()
    {
        Scenario Map(string name){var c=Balance.Map(name=="Ironfold");c.StartingGold=6000;c.Waves[0].Chief=c.Waves[4].Chief.Scaled(.001f,1);c.Waves[0]=c.Waves[0].Scaled(.01f,1);c.Waves[0].Count=3;return c;}
        using(var host=new Session(Map,StateDigest.Scenario))using(var guest=new Session(Map,StateDigest.Scenario)) {
            host.Host("Rimewatch","Host","",0);guest.Join("127.0.0.1",host.Port,"Guest","");void Pump(int n){for(int i=0;i<n;i++){host.Update(.03);guest.Update(.03);if(i%4==0)Thread.Sleep(1);}}
            void Until(Func<bool> done,string what){for(int i=0;i<900&&!done();i++)Pump(10);Check(done(),what+" "+host.Failure+guest.Failure);}
            Until(()=>host.Members.Count==2,"no second player");foreach(var s in new[]{host,guest})s.Send(new Packet{Kind=Kind.Ready});Pump(20);host.Send(new Packet{Kind=Kind.Begin});Until(()=>guest.Stage==Stage.Factions,"factions");
            host.Send(new Packet{Kind=Kind.Faction,A=0});guest.Send(new Packet{Kind=Kind.Faction,A=1});Pump(20);foreach(var s in new[]{host,guest})s.Send(new Packet{Kind=Kind.Ready});Pump(40);
            if(host.Stage==Stage.Lanes){host.Send(new Packet{Kind=Kind.Lane,A=0});guest.Send(new Packet{Kind=Kind.Lane,A=1});Pump(20);foreach(var s in new[]{host,guest})s.Send(new Packet{Kind=Kind.Ready});Pump(40);}
            foreach(var s in new[]{host,guest})s.Send(new Packet{Kind=Kind.Difficulty,A=1});Until(()=>host.World!=null&&guest.World!=null,"no match, stage "+host.Stage);
            foreach(var s in new[]{host,guest}){var w=s.World;int d=w.Config.Factions[w.Players[w.ActivePlayer].Faction].Designs[0];w.SelectedDesign=d;var o=w.SnapBuildOrigin(w.BuilderPosition);bool put=false;for(int y=-3;y<=3&&!put;y++)for(int x=-3;x<=3&&!put;x++)if(w.CanBuild(o.X+x,o.Y+y,out _)){s.Submit(new Order{Kind=ActionKind.Build,Design=d,X=o.X+x,Y=o.Y+y});put=true;}Check(put,"no room");}
            Until(()=>guest.World.Grid.Towers.Count==2&&host.World.Grid.Towers.Count==2,"towers");Tower Mine(Session s)=>s.World.Grid.Towers.First(t=>s.World.TowerOwner(t.Id)==s.World.ActivePlayer);
            foreach(var s in new[]{host,guest})s.Submit(new Order{Kind=ActionKind.Upgrade,Target=Mine(s).Id});Until(()=>host.World.Grid.Towers.All(t=>t.Level==2),"level two");host.Submit(new Order{Kind=ActionKind.Upgrade,Target=Mine(host).Id,Design=1});guest.Submit(new Order{Kind=ActionKind.Upgrade,Target=Mine(guest).Id,Design=2});Until(()=>host.World.Grid.Towers.All(t=>t.Level==3)&&guest.World.Grid.Towers.All(t=>t.Level==3),"level three");Check(Mine(host).Path==1&&Mine(guest).Path==2&&host.World.Grid.Find(Mine(guest).Id).Path==2,"paths mixed up");
            host.Submit(new Order{Kind=ActionKind.Launch});Until(()=>host.World.Offer(0)!=null&&guest.World.Offer(1)!=null,"no gifts, wave "+host.World.WaveIndex);int a=host.World.Offer(0)[2],b=guest.World.Offer(1)[0];host.Submit(new Order{Kind=ActionKind.Boon,Target=2});guest.Submit(new Order{Kind=ActionKind.Boon,Target=0});
            Until(()=>guest.World.Holds(0,(BoonKind)a)&&host.World.Holds(1,(BoonKind)b),"gifts not kept");Check(!host.World.Holds(1,(BoonKind)a)||a==b,"gift shared");Pump(200);for(int i=0;i<400&&host.World.Tick!=guest.World.Tick;i++){if(host.World.Tick<guest.World.Tick)host.Update(.01);else guest.Update(.01);Thread.Sleep(1);}
            Check(host.Failure.Length==0&&guest.Failure.Length==0,host.Failure+guest.Failure);Check(host.World.Tick==guest.World.Tick&&StateDigest.Of(host.World)==StateDigest.Of(guest.World),"the two worlds differ");
        }
    }
}
