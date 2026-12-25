using System;
using System.Collections.Generic;
using System.Linq;
using FrostMaze.Simulation;
using FrostMaze.Simulation.Online;
namespace FrostMaze.Tests
{
    /// <summary>Special creeps, bosses, targeting, gifts, endless waves and saved matches.</summary>
    static class DeedCases
    {
        static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
        static World Open(){var w=new World(Scenario.SharedDefense(),new MatchOptions{AutomaticWaves=false});w.Players[0].Gold=99999;return w;}
        static Tower Put(World w,float x,float y,TowerSpec s){var t=w.Grid.Build(x,y,s);Check(t!=null,"tower rejected");return t;}
        static TowerSpec Gun(float damage)=>new TowerSpec{Damage=damage,Range=6,Interval=100};
        /// <summary>Each map's host has a nature: fur holds off slows, shells hold off blasts, plate stops the first part of a hit, mist birds shrug off two-way towers.</summary>
        public static void Natures()
        {
            World With(Action<Scenario> set){var c=Scenario.SharedDefense();set(c);return new World(c,new MatchOptions{AutomaticWaves=false});}
            var blast=Gun(20);blast.SplashRadius=2;blast.SlowFraction=.5f;blast.SlowDuration=2;blast.TargetsAir=true;
            var w=With(c=>{c.BlastShare=.45f;c.SlowShare=.4f;});var near=w.Spawn(new WaveSpec{Health=100},new V2(18.5f,15));var far=w.Spawn(new WaveSpec{Health=100},new V2(19.3f,15));Put(w,18,17,blast.Copy()).Aim=Aim.Nearest;w.Step();
            Check(near.Health==80&&Math.Abs(far.Health-91)<.01f,"shells took "+(100-near.Health)+" and "+(100-far.Health));Check(Math.Abs(near.SlowFraction-.2f)<.001f,"fur was slowed "+near.SlowFraction);
            w=Open();var plated=w.Spawn(new WaveSpec{Health=100,Armour=12},new V2(18,15));Put(w,18,17,Gun(20));w.Step();Check(plated.Health==92,"plate let through "+(100-plated.Health));
            w=Open();plated=w.Spawn(new WaveSpec{Health=100,Armour=50},new V2(18,15));Put(w,18,17,Gun(20));w.Step();Check(plated.Health==96,"a light hit did "+(100-plated.Health));
            w=Open();var shelled=w.Spawn(new WaveSpec{Health=100,Shell=2},new V2(18,15));var quick=Gun(20);quick.Interval=.1f;Put(w,18,17,quick);for(int i=0;i<30&&shelled.Shell>0;i++){Check(shelled.Health==100,"a shell let a hit through");w.Step();}Check(shelled.Shell==0&&shelled.Health==100,"the shell held");for(int i=0;i<4;i++)w.Step();Check(shelled.Health<100,"nothing under the shell");
            // Two maps never ask for the same thing.
            var kinds=new HashSet<string>();foreach(var map in new[]{"iron","winter","sun","salt","gloam","keep"}){var c=RemakeRules.Apply(MapCases.Load(map));Check(kinds.Add(c.SlowShare+" "+c.BlastShare+" "+c.MixedAirDamage+" "+c.Waves[19].Armour+" "+c.Waves[0].Shell),map+" has another map's nature");}
        }
        public static void Traits()
        {
            var w=Open();w.TowersFire=false;var hurt=w.Spawn(new WaveSpec{Health=100},new V2(18,15));hurt.Health=50;w.Spawn(new WaveSpec{Health=100,Trait=Trait.Mender},new V2(18.8f,15));
            for(int i=0;i<62;i++)w.Step();Check(hurt.Health>54&&hurt.Health<=60,"mender healed to "+hurt.Health);
            w=Open();var s=new WaveSpec{Health=10,Trait=Trait.Splitter,Brood=new WaveSpec{Health=5,Count=3,KillGold=0}};var parent=w.Spawn(s,new V2(18,15));var t=Put(w,18,17,Gun(50));w.Step();
            Check(w.Enemies.Count==3&&w.Enemies.All(e=>e!=parent&&e.Health==5),"splitter left "+w.Enemies.Count);Check(t.Kills==1&&Math.Abs(t.Dealt-10)<.01f,"damage tally "+t.Dealt);
            w=Open();var hide=w.Spawn(new WaveSpec{Health=100,Trait=Trait.Hide},new V2(19.3f,15));var plain=w.Spawn(new WaveSpec{Health=100},new V2(18.5f,15));var splash=Gun(20);splash.SplashRadius=2;splash.SlowFraction=.5f;splash.SlowDuration=2;t=Put(w,18,17,splash);t.Aim=Aim.Nearest;w.Step();
            Check(plain.Health==80&&hide.Health==90,"hide took "+(100-hide.Health));
            w=Open();var free=w.Spawn(new WaveSpec{Health=100,Trait=Trait.Unslowed},new V2(18,15));Put(w,18,17,splash.Copy());w.Step();Check(free.Health==80&&free.SlowRemaining==0,"veteran was slowed");
        }
        public static void Bosses()
        {
            var w=Open();w.TowersFire=false;var gore=w.Spawn(new WaveSpec{Health=100,Trait=Trait.Charger},new V2(18,15));gore.Health=70;w.Step();Check(gore.Haste>0&&gore.Deeds==1,"no charge");
            w=Open();w.TowersFire=false;w.Spawn(new WaveSpec{Health=1000,Speed=.1f,Trait=Trait.Matron,Brood=new WaveSpec{Count=3,Health=5}},new V2(18,15));for(int i=0;i<World.BroodTicks+1;i++)w.Step();Check(w.Enemies.Count==4,"matron has "+w.Enemies.Count);
            w=Open();var rust=w.Spawn(new WaveSpec{Health=1000,Speed=.1f,Trait=Trait.Shielded},new V2(18,15));for(int i=0;i<91;i++)w.Step();Check(rust.Shield>60,"no shield");Put(w,18,17,Gun(50));w.Step();Check(rust.Health==1000&&rust.Shield<30,"shield let damage through");for(int i=0;i<125;i++)w.Step();Check(rust.Shield==0,"shield never fades");
            w=Open();var howl=w.Spawn(new WaveSpec{Health=1000,Speed=.1f,Trait=Trait.Howler},new V2(18,15));var pup=w.Spawn(new WaveSpec{Health=1000,Speed=.1f},new V2(19,15));var gun=Put(w,18,17,new TowerSpec{Damage=0,Range=4});for(int i=0;i<120;i++)w.Step();Check(gun.Stunned>0&&pup.Haste>0,"howl did nothing");
            foreach(bool iron in new[]{true,false}){var c=Balance.Map(iron);w=new World(c,new MatchOptions{AutomaticWaves=false,Difficulty=Difficulty.Hard});for(int i=0;i<20;i++){var v=w.PreviewWave(i);Check((v.Chief!=null)==(i%5==4),"boss schedule");if(v.Chief!=null)Check(v.Chief.Health>c.Waves[i].Chief.Health,"boss ignores difficulty");}}
            w=new World(Balance.Map(true),new MatchOptions{AutomaticWaves=false});for(int i=0;i<5;i++){Check(w.StartWave(),"wave refused");int want=w.Config.Waves[i].Count*w.LaneCount+(i==4?1:0);Check(w.Pending==want,"pending");bool boss=false;for(int t=0;t<30*300&&w.WaveActive&&!w.Finished;t++){foreach(var e in w.Enemies)e.Health=Math.Min(e.Health,e.Spec.Boss&&t<900?e.Health:t%60==59?0:e.Health);boss|=w.Enemies.Any(e=>e.Spec.Boss);w.Step();}Check(boss==(i==4),"boss missing on wave "+(i+1));Check(!w.WaveActive,"wave never ended");}
            w=new World(Balance.Map(true),new MatchOptions{AutomaticWaves=false});var chief=w.PreviewWave(4).Chief;var gate=w.LaneRoute(0,false).Last();var b=w.Spawn(chief,new V2(gate.X,gate.Y+.7f),0);for(int i=0;i<90&&w.Leaked==0;i++)w.Step();Check(w.Leaked==10,"boss cost "+w.Leaked);
        }
        static readonly string[] Everywhere={"iron","winter","sun","salt","gloam","keep"};
        /// <summary>No two maps may share a wave list, a signature creep or a last boss.</summary>
        public static void EveryMapItsOwn()
        {
            var lists=new HashSet<string>();var gifts=new HashSet<Trait>();var ends=new HashSet<Trait>();
            foreach(string map in Everywhere) {
                var c=Balance.Map(map);Check(c.Waves.Length==20,map+" waves");Check(lists.Add(string.Join(",",c.Waves.Select(v=>v.Name))),map+" repeats a wave list");
                var own=c.Waves.SelectMany(v=>new[]{v,v.Escort}).Where(v=>v!=null&&v.Trait>=Trait.Drummer&&v.Trait<Trait.Charger).Select(v=>v.Trait).Distinct().ToArray();Check(own.Length==1&&gifts.Add(own[0]),map+" signature "+string.Join(",",own));
                Check(ends.Add(c.Waves[19].Chief.Trait),map+" shares its last boss");Check(c.Waves.Where(v=>v.Chief!=null).Select(v=>v.Chief.Name).Distinct().Count()==4,map+" repeats a boss");
                Check(c.Waves.Any(v=>v.Flying)&&!c.Waves[0].Flying&&!c.Waves[1].Flying,map+" flyers");foreach(var v in c.Waves)Check(v.Escort==null||v.Escort.Flying==v.Flying&&v.EscortEvery>1,map+" escort");
            }
        }
        /// <summary>The six creeps that live on one map each.</summary>
        public static void Signatures()
        {
            WaveSpec Slow(Trait t,float health=1000)=>new WaveSpec{Health=health,Speed=.1f,Trait=t};
            var w=Open();w.Spawn(Slow(Trait.Drummer),new V2(18,15));var near=w.Spawn(Slow(Trait.None),new V2(19,15));w.TowersFire=false;for(int i=0;i<20;i++)w.Step();Check(near.Drummed>0,"drum unheard");
            float Shots(bool cold){var q=Open();q.Spawn(Slow(cold?Trait.Chiller:Trait.None,100000),new V2(18,15));var g=Gun(1);g.Interval=.5f;var t=Put(q,18,17,g);for(int i=0;i<300;i++)q.Step();return t.Dealt;}
            float warm=Shots(false),numb=Shots(true);Check(numb<warm*.62f&&numb>warm*.4f,"chilled tower dealt "+numb+" of "+warm);
            w=Open();var mole=w.Spawn(Slow(Trait.Burrower,100000),new V2(18,15));var fast=Gun(1);fast.Interval=.03f;fast.SplashRadius=3;var tower=Put(w,18,17,fast);int hidden=0;for(int i=0;i<720;i++){float was=mole.Health;w.Step();if(mole.Under>0&&mole.Under<World.BurrowUnder){hidden++;Check(mole.Health==was,"hit underground");}}Check(hidden>180&&hidden<300,"underground "+hidden);
            w=Open();var crab=w.Spawn(Slow(Trait.Hermit),new V2(18,15));w.TowersFire=false;crab.Health=400;w.Step();Check(crab.Tucked>0,"did not withdraw");w.TowersFire=true;Put(w,18,17,Gun(100));w.Step();Check(Math.Abs(crab.Health-375)<.1f,"shell let "+(400-crab.Health)+" through");
            w=Open();var shade=w.Spawn(Slow(Trait.Shade),new V2(18.5f,12.8f));tower=Put(w,18,17,Gun(100));w.Step();Check(shade.Health==1000,"shade seen from afar");Put(w,18,14,Gun(100));w.Step();Check(shade.Health==900,"shade unseen up close");
            foreach(bool eaten in new[]{false,true}){w=Open();var bomb=w.Spawn(Slow(Trait.Bomber,10),new V2(18,15));var close=Put(w,18,16,Gun(50));var far=Put(w,22,17,Gun(0));if(eaten){w.TowersFire=false;bomb.Eaten=true;bomb.Health=0;}w.Step();Check(close.Stunned>0!=eaten&&far.Stunned<=0,"powder "+eaten);}
        }
        /// <summary>The five new ways a last stand goes.</summary>
        public static void LastBosses()
        {
            WaveSpec Big(Trait t)=>new WaveSpec{Health=1000,Speed=.1f,Trait=t};
            var w=Open();w.TowersFire=false;var king=w.Spawn(Big(Trait.Undying),new V2(18,15));king.Health=0;w.Step();Check(w.Enemies.Contains(king)&&king.Health==400&&king.Down>0&&w.Killed==0,"stayed dead");w.TowersFire=true;Put(w,18,17,Gun(5000));w.Step();Check(king.Health==400,"hit while down");for(int i=0;i<World.RiseTicks+2;i++)w.Step();king.Health=0;w.Step();Check(w.Killed==1&&!w.Enemies.Contains(king),"rose twice");
            w=Open();w.TowersFire=false;var ice=Big(Trait.Shatterer);ice.Brood=new WaveSpec{Health=100,Count=3,Toll=3};var giant=w.Spawn(ice,new V2(18,15));giant.Health=0;w.Step();Check(w.Enemies.Count==3&&w.Enemies.All(e=>e.Spec.Toll==3),"left "+w.Enemies.Count);
            w=Open();w.TowersFire=false;w.Spawn(Big(Trait.Surger),new V2(18,15));var mate=w.Spawn(new WaveSpec{Health=100,Speed=.1f},new V2(19,15));for(int i=0;i<121;i++)w.Step();Check(mate.Shield==25,"no water");for(int i=0;i<125;i++)w.Step();Check(mate.Shield==0,"the water stayed");
            w=Open();var worm=w.Spawn(Big(Trait.Digger),new V2(18,15));for(int i=0;i<125;i++)w.Step();Check(worm.Under>0,"did not dive");
            w=Open();w.TowersFire=false;var maw=w.Spawn(Big(Trait.Devourer),new V2(18,15));maw.Health=500;var wall=Put(w,18,16,new TowerSpec{Damage=0});var gun=Put(w,18,17,Gun(5));for(int i=0;i<125;i++)w.Step();Check(gun.Stunned>0&&wall.Stunned<=0&&maw.Health==520,"chewed "+maw.Health);
        }
        public static void Targeting()
        {
            foreach(var (aim,want) in new[]{(Aim.First,1),(Aim.Strongest,2),(Aim.Weakest,3),(Aim.Nearest,0),(Aim.Flyers,4)}) {
                var w=Open();var e=new[]{w.Spawn(new WaveSpec{Health=100},new V2(18.5f,16)),w.Spawn(new WaveSpec{Health=101},new V2(18.5f,13)),w.Spawn(new WaveSpec{Health=300},new V2(17,15)),w.Spawn(new WaveSpec{Health=40},new V2(20,15)),w.Spawn(new WaveSpec{Health=102,Flying=true},new V2(18.5f,14.6f))};foreach(var q in e)q.Checkpoint=w.RouteFor(q).Length-1;w.TowersFire=false;w.Step();w.TowersFire=true;
                var t=Put(w,18,17,Gun(5));t.Aim=aim;w.Step();Check(t.LastTarget==e[want].Id,aim+" chose "+Array.FindIndex(e,q=>q.Id==t.LastTarget));
            }
        }
        public static void EndlessAndGifts()
        {
            var w=new World(Balance.Map(false),new MatchOptions{AutomaticWaves=false,PlayerCount=2});int all=w.Players.Sum(p=>p.Gold);Check(w.Gift(1,100,out _)&&w.Players[1].Gold-w.Players[0].Gold>=199&&w.Players.Sum(p=>p.Gold)==all,"gift lost gold");Check(!w.Gift(0,10,out _)&&!w.Gift(1,999999,out _)&&!w.Gift(1,-5,out _),"bad gift accepted");
            Check(!w.FightOn(),"endless before winning");Win(w);Check(w.Won&&w.FightOn()&&!w.Finished&&!w.Won,"could not fight on");float last=0;
            for(int i=20;i<70;i+=10){float h=w.PreviewWave(i).Health;Check(h>last,"wave "+i+" is not tougher");last=h;}Check(w.PreviewWave(24).Chief!=null,"no endless boss");Check(w.StartWave()&&w.WaveIndex==20,"wave 21 refused");
        }
        static void Win(World w){while(!w.Finished){Check(w.StartWave(),"wave refused");while(w.WaveActive&&!w.Finished){foreach(var e in w.Enemies)e.Health=0;w.Step();}}}
        /// <summary>A slowed crowd in a tight maze used to push itself to a standstill. Everyone must get through.</summary>
        static World Sun(int f=0){var w=new World(RemakeRules.Apply(MapCases.Load("sun")),new MatchOptions{Factions=new[]{f,0,0,0},AutomaticWaves=false});w.Players[0].Gold=99999;return w;}
        static bool Place(World w,float x,float y,int d,out string why){w.SelectedDesign=d;w.Players[0].Position=new V2(x+.5f,y+.5f);return w.Build(x,y,out why);}
        public static void Ledges()
        {
            var w=Sun();var survey=new MazeSurvey(w.Config);var before=survey.Measure().Select(r=>r.Seconds).ToArray();float plain=w.Config.Catalog[0].Spec.Range;int stood=0;string why;
            Check(Place(w,30,30,0,out why)&&Math.Abs(w.Grid.At(30.5f,30.5f).Spec.Range-plain)<.001f&&!w.Grid.At(30.5f,30.5f).High,"floor tower "+why);Check(w.Sell(30.5f,30.5f),"sell");
            for(int r=0;r<64;r++)for(int x=0;x<64;x++)if(w.Config.LayoutRows[r][x]=='H'){int y=63-r;Check(Place(w,x,y,0,out why),"ledge "+x+","+y+": "+why);var t=w.Grid.At(x+.5f,y+.5f);Check(t.High&&Math.Abs(t.Spec.Range-plain-MazeGrid.LedgeReach)<.001f,"no extra reach");stood++;}
            Check(stood>40,"few ledges: "+stood);survey.Arrange(w.Grid.Towers.Select(t=>new V2(t.CellX,t.CellY)));var after=survey.Measure();for(int i=0;i<3;i++)Check(!after[i].Sealed&&Math.Abs(after[i].Seconds-before[i])<.01f,"ledge towers changed road "+i);
            // Half on the rock and half off is refused; so is plain cliff.
            Check(!Place(w,17.5f,36,0,out why),"straddled a ledge");Check(!Place(w,2,30,0,out why),"built in a cliff");
            // An upgrade and a save both keep the reach, once.
            var up=w.Grid.Towers[0];Check(w.Upgrade(up.Id,out why),why);float reach=up.Spec.Range;var back=World.Resume(w.Config,w.Save());var same=back.Grid.Find(up.Id);Check(same.High&&Math.Abs(same.Spec.Range-reach)<.001f,"saved reach "+same.Spec.Range+" not "+reach);
            // The builder can serve every ledge on foot.
            w=Sun();w.SelectedDesign=0;for(int r=0;r<64;r++)for(int x=0;x<64;x++)if(w.Config.LayoutRows[r][x]=='H'&&(r+x)%5==0){int y=63-r;Check(w.OrderBuild(x,y,out why),why);for(int i=0;i<900&&w.HasBuildOrder;i++)w.Step();Check(w.Grid.At(x+.5f,y+.5f)!=null,"builder never reached "+x+","+y+" "+w.BuilderNotice);}
        }
        public static void SunRoads()
        {
            var w=Sun();Check(w.LaneCount==3&&w.Config.Factions.Length==4&&w.Config.Catalog.Length==24,"Sunscar roster");var roads=new MazeSurvey(w.Config).Measure();Check(roads.All(r=>!r.Sealed),"road sealed");Check(Math.Abs(roads[0].Seconds-roads[2].Seconds)<.6f,"uneven sides "+roads[0].Seconds+" "+roads[2].Seconds);
            for(int f=0;f<4;f++){var set=w.Config.Factions[f].Designs.Select(d=>w.Config.Catalog[d]).ToArray();Check(set.Any(t=>t.Spec.TargetsAir&&!t.Spec.TargetsGround)&&set.Any(t=>t.Spec.Damage<=0)&&set.Any(t=>t.Spec.TargetsGround&&t.Spec.TargetsAir),"order "+f+" lacks a role");}
            w.TowersFire=false;w.Players[0].Gold=0;w.StartWave();for(int i=0;i<30*120&&w.WaveActive&&!w.Finished;i++)w.Step();Check(w.Leaked>0&&w.Enemies.All(e=>e.Health>0),"nobody reached the gate");
        }
        static World Gloam(int f=0){var w=new World(RemakeRules.Apply(MapCases.Load("gloam")),new MatchOptions{Factions=new[]{f,0,0,0},AutomaticWaves=false});w.Players[0].Gold=99999;return w;}
        /// <summary>Mirror building relies on every map having the same ground, left and right.</summary>
        public static void MirroredMaps()
        {
            foreach(string map in new[]{"iron","winter","sun","salt","gloam","keep"}) {
                var w=new World(RemakeRules.Apply(MapCases.Load(map)),new MatchOptions{AutomaticWaves=false});w.Players[0].Gold=99999;int d=w.Config.Factions[0].Designs[0];w.SelectedDesign=d;int free=0;
                for(float y=0;y<=63;y+=w.PlacementStep)for(float x=0;x<31.5f;x+=w.PlacementStep){bool a=w.CanBuild(x,y,out string why),b=w.CanBuild(63-x,y,out string other);if(a)free++;bool body(string s)=>s!=null&&s.Contains("uilder");if(!body(why)&&!body(other))Check(a==b,map+" differs at "+x+","+y+": "+why+" / "+other);}
                Check(free>200,map+" has hardly any room: "+free);
            }
        }
        /// <summary>Planned near, far, near: the builder does both near ones before crossing, and nothing is left out.</summary>
        public static void NearFirst()
        {
            var w=Gloam();int d=w.Config.Factions[0].Designs[0];w.SelectedDesign=d;var at=w.BuilderPosition;V2 a=default,b=default,far=default;int found=0;
            for(float y=0;y<=63&&found<3;y++)for(float x=0;x<=63&&found<3;x++){float g=V2.Distance(at,new V2(x,y));if(!w.CanBuild(x,y,out _))continue;if(found==0&&g>3&&g<7){a=new V2(x,y);found=1;}else if(found==1&&g>3&&g<7&&V2.Distance(a,new V2(x,y))>=2){b=new V2(x,y);found=2;}}
            for(float y=63;y>=0&&found==2;y--)for(float x=0;x<=63;x++)if(V2.Distance(at,new V2(x,y))>25&&w.CanBuild(x,y,out _)){far=new V2(x,y);found=3;break;}
            Check(found==3,"no sites");foreach(var c in new[]{a,far,b})Check(w.OrderBuild(c.X,c.Y,out string why,true),why);
            for(int i=0;i<30*40&&w.Grid.Towers.Count<3;i++)w.Step();
            Check(w.Grid.Towers.Count==3&&w.QueuedBuilds==0,"built "+w.Grid.Towers.Count);Check(w.Grid.Towers[1].CellX==b.X&&w.Grid.Towers[1].CellY==b.Y,"crossed the map first");
        }
        /// <summary>Everyone walks the ring the same way round and passes its west side twice; a wall across it seals the road instead of turning them.</summary>
        public static void Ring()
        {
            var w=Gloam();Check(w.LaneCount==2&&w.Config.Factions.Length==4&&w.Config.Catalog.Length==24,"Gloamroot roster");
            for(int f=0;f<4;f++){var set=w.Config.Factions[f].Designs.Select(d=>w.Config.Catalog[d]).ToArray();Check(set.Any(t=>t.Spec.TargetsAir&&!t.Spec.TargetsGround)&&set.Any(t=>t.Spec.Damage<=0)&&set.Any(t=>t.Spec.TargetsGround&&t.Spec.TargetsAir),"order "+f+" lacks a role");}
            var survey=new MazeSurvey(w.Config);var roads=survey.Measure();Check(roads.All(r=>!r.Sealed),"road sealed");
            // The entrances mirror each other but the ring runs one way, so the east road is about seven seconds longer. Balance allows for that much.
            Check(Math.Abs(roads[0].Seconds-roads[1].Seconds)<8,"uneven roads "+roads[0].Seconds+" "+roads[1].Seconds);
            int Crossings(LaneReport r,Func<V2,bool> on,Func<V2,float> along,float line,int way){int n=0;for(int i=1;i<r.Path.Count;i++)if(on(r.Path[i])&&(along(r.Path[i-1])-line)*way<0&&(along(r.Path[i])-line)*way>=0)n++;return n;}
            foreach(var r in roads){Check(Crossings(r,p=>p.X<27,p=>p.Y,33,-1)==2&&Crossings(r,p=>p.X<27,p=>p.Y,33,1)==0,"west side not passed twice going south");Check(Crossings(r,p=>p.X>37,p=>p.Y,33,1)==1&&Crossings(r,p=>p.X>37,p=>p.Y,33,-1)==0,"east side not passed once going north");}
            // Closing the west side must seal both roads: nobody may walk the ring backwards.
            var wall=new List<V2>();for(int x=17;x<28;x++)wall.Add(new V2(x,31));survey.Arrange(wall);Check(survey.Measure().All(r=>r.Sealed),"the ring was walked backwards");
            wall.RemoveAt(3);survey.Arrange(wall);Check(survey.Measure().All(r=>!r.Sealed),"a gap in the wall is not a road");
            // The living creeps agree with the forecast.
            w.TowersFire=false;w.StartWave();var seen=new Dictionary<int,(float Y,int Down,int Up)>();float last=0;
            for(int i=0;i<30*150&&w.WaveActive&&!w.Finished;i++){w.Step();foreach(var e in w.Enemies)if(!e.Spec.Flying){seen.TryGetValue(e.Id,out var q);if(q.Y!=0&&e.Position.X<27&&e.Position.Y<44){if(q.Y>33&&e.Position.Y<=33)q.Down++;if(q.Y<33&&e.Position.Y>=33)q.Up++;}q.Y=e.Position.Y;seen[e.Id]=q;last=Math.Max(last,e.Remaining);}}
            Check(w.Leaked>0,"nobody reached the gate");Check(seen.Values.Count(q=>q.Down==2&&q.Up==0)>seen.Count*.9f,"creeps lost their way round");Check(last>80,"remaining road ignores the ring: "+last);
        }
        /// <summary>Glowing flowers quicken the towers that touch them, through upgrades and saves, and nothing can stand on them.</summary>
        public static void Bloom()
        {
            var w=Gloam();float plain=w.Config.Catalog[0].Spec.Interval;int fed=0,far=0;
            for(int r=0;r<64;r++)for(int x=0;x<64;x++)if(w.Config.LayoutRows[r][x]=='*'){int y=63-r;w.SelectedDesign=0;Check(!w.CanBuild(x,y,out _),"built on the flowers at "+x+","+y);for(int k=-1;k<2;k++)for(int j=-1;j<2;j++)if(w.CanBuild(x+k,y+j,out _)){Check(Place(w,x+k,y+j,0,out string why),why);var t=w.Grid.At(x+k+.5f,y+j+.5f);Check(t.Fed&&Math.Abs(t.Spec.Interval*MazeGrid.BloomHaste-plain)<.001f,"no haste beside the flowers");fed++;}}
            foreach(var (x,y) in new[]{(21,35),(43,33),(30,12)})if(w.CanBuild(x,y,out _)&&!w.Grid.ByBloom(x,y,1,1)){Check(Place(w,x,y,0,out string why),why);Check(!w.Grid.At(x+.5f,y+.5f).Fed,"haste far from flowers");far++;}
            Check(fed>=60&&far>0,"flower spots "+fed+" "+far);var up=w.Grid.Towers[0];Check(w.Upgrade(up.Id,out string no),no);var back=World.Resume(w.Config,w.Save()).Grid.Find(up.Id);Check(back.Fed&&Math.Abs(back.Spec.Interval-up.Spec.Interval)<.0001f,"saved haste");
        }
        static World Salt(int f=0){var w=new World(RemakeRules.Apply(MapCases.Load("salt")),new MatchOptions{Factions=new[]{f,0,0,0},AutomaticWaves=false});w.Players[0].Gold=99999;return w;}
        static bool Wet(World w,V2 p)=>w.Config.LayoutRows[Math.Min(63,Math.Max(0,63-(int)p.Y))][Math.Min(63,Math.Max(0,(int)p.X))]=='~';
        public static void Tide()
        {
            var w=Salt();Check(w.LaneCount==2&&w.Config.Factions.Length==4&&w.Config.Catalog.Length==24,"Saltmere roster");
            for(int f=0;f<4;f++){var set=w.Config.Factions[f].Designs.Select(d=>w.Config.Catalog[d]).ToArray();Check(set.Any(t=>t.Spec.TargetsAir&&!t.Spec.TargetsGround)&&set.Any(t=>t.Spec.Damage<=0)&&set.Any(t=>t.Spec.TargetsGround&&t.Spec.TargetsAir),"order "+f+" lacks a role");}
            var s=new MazeSurvey(w.Config);var high=s.Measure();s.Ebb=true;var low=s.Measure();s.Ebb=false;var again=s.Measure();
            Check(high.All(r=>!r.Sealed&&!r.Path.Any(p=>Wet(w,p))),"road wades at high tide");Check(low.All(r=>!r.Sealed&&r.Path.Any(p=>Wet(w,p))),"road ignores the sandbar at low tide");
            Check(low[0].Seconds<high[0].Seconds*.85f,"sandbar is no short cut: "+low[0].Seconds+" against "+high[0].Seconds);Check(Math.Abs(high[0].Seconds-high[1].Seconds)<.6f&&Math.Abs(low[0].Seconds-low[1].Seconds)<.6f,"uneven sides");Check(Math.Abs(again[0].Seconds-high[0].Seconds)<.001f,"tide does not turn back");
            Console.WriteLine($"  tide: beach {high[0].Seconds:0.0}s, sandbar {low[0].Seconds:0.0}s");
            // Towers stand in the shallows whatever the tide, and the builder can wade out to them.
            w.SelectedDesign=1;string why;Check(!w.Grid.Ebb&&w.OrderBuild(26,34,out why),"no building in the shallows");for(int i=0;i<1500&&w.HasBuildOrder;i++)w.Step();Check(w.Grid.At(26.5f,34.5f)!=null,"builder never waded out: "+w.BuilderNotice);
            // Real creeps, wave by wave: the water is shut or open for the whole wave, and turns the moment it ends.
            w.TowersFire=false;w.Config.StartingLives=99999;bool crossed=false;
            for(int n=0;n<9;n++) {
                bool ebb=w.Config.LowTide(n);w.Step();Check(w.Grid.Ebb==ebb,"tide late before wave "+(n+1));
                var back=World.Resume(w.Config,w.Save());Check(back.Grid.Ebb==ebb&&back.Grid.Towers.Count==w.Grid.Towers.Count,"saved tide");
                Check(w.StartWave(),"start");for(int i=0;i<30*200&&w.WaveActive;i++){w.Step();if(w.WaveActive)Check(w.Grid.Ebb==ebb,"tide turned mid-wave");foreach(var e in w.Enemies)if(!e.Spec.Flying&&Wet(w,e.Position)){Check(ebb,"creep in deep water on wave "+(n+1));crossed=true;}}
                Check(!w.WaveActive,"wave "+(n+1)+" never ended");
            }
            Check(crossed,"nobody used the sandbar");
            // A wall right across the sandbar buys no way round it: the road counts as sealed and the creeps break through.
            var shut=Enumerable.Range(23,18).Select(x=>new V2(x,43)).ToArray();s.Arrange(shut);s.Ebb=true;Check(s.Measure().All(r=>r.Sealed),"a wall sent the tide wave round by the beach");s.Ebb=false;Check(s.Measure().All(r=>!r.Sealed),"the wall shut the beach at high tide");
            // A maze on the sand is fair, and is walked.
            s.Arrange(shut.Where(p=>p.X>24));s.Ebb=true;var bent=s.Measure();Check(bent.All(r=>!r.Sealed&&r.Path.Any(p=>Wet(w,p)))&&bent[1].Seconds>low[1].Seconds,"no maze on the sandbar");s.Ebb=false;
            var d=Salt();d.TowersFire=false;d.Config.StartingLives=99999;d.SelectedDesign=1;foreach(var p in shut)Check(d.Grid.Build(p.X,p.Y,d.Config.Catalog[1].Spec)!=null,"no wall at "+p.X);
            for(int n=0;n<4;n++){Check(d.StartWave(),"start");bool ebb=d.Grid.Ebb;for(int i=0;i<30*300&&d.WaveActive;i++){d.Step();foreach(var e in d.Enemies)Check(!ebb||e.Spec.Flying||!(e.Position.Y<28&&(e.Position.X<18||e.Position.X>46)&&e.Position.Y>21),"creep on the beach at low tide");}Check(!d.WaveActive,"walled wave "+(n+1)+" never ended");}
            Console.WriteLine($"  walled sandbar: {18-d.Grid.Towers.Count} of 18 walls broken");Check(d.Grid.Towers.Count<18,"nobody broke the wall");
            var g=w.Grid;var clock=System.Diagnostics.Stopwatch.StartNew();for(int i=0;i<6;i++){g.Tide(i%2==0);w.Navigation.Get(new V2(32,8.5f),.2f);}Console.WriteLine($"  tide turn {clock.Elapsed.TotalMilliseconds/6:0}ms");
        }
        /// <summary>The moat bites walkers that come close, half a life at a time, rests in between, and leaves flyers and bosses standing.</summary>
        public static void Moat()
        {
            World Keep(Action<Scenario> change=null){var c=RemakeRules.Apply(MapCases.Load("keep"));change?.Invoke(c);var q=new World(c,new MatchOptions{AutomaticWaves=false});q.TowersFire=false;return q;}
            var w=Keep();Check(w.LaneCount==2&&w.Config.Factions.Length==4&&w.Config.Catalog.Length==24&&w.Crocs.Length==8,"Kingsmaw roster");
            for(int f=0;f<4;f++){var set=w.Config.Factions[f].Designs.Select(d=>w.Config.Catalog[d]).ToArray();Check(set.Any(t=>t.Spec.TargetsAir&&!t.Spec.TargetsGround)&&set.Any(t=>t.Spec.Damage<=0)&&set.Any(t=>t.Spec.TargetsGround&&t.Spec.TargetsAir),"order "+f+" lacks a role");}
            foreach(var c in w.Crocs)Check(w.Config.LayoutRows[63-(int)c.At.Y][(int)c.At.X]=='w'&&!w.CanBuild((int)c.At.X,(int)c.At.Y,out _),"a crocodile on dry land");
            var roads=new MazeSurvey(w.Config).Measure();Check(roads.All(r=>!r.Sealed)&&Math.Abs(roads[0].Seconds-roads[1].Seconds)<.6f,"uneven roads "+roads[0].Seconds+" "+roads[1].Seconds);
            w.StartWave();var last=new long[8];var health=new Dictionary<int,float>();int bites=0;
            for(int i=0;i<30*120&&w.WaveActive&&!w.Finished;i++){
                health.Clear();foreach(var e in w.Enemies)health[e.Id]=e.Health;w.Step();
                for(int k=0;k<8;k++){var c=w.Crocs[k];if(c.LastBite!=w.Tick)continue;bites++;Check(last[k]==0||w.Tick-last[k]>World.CrocRest,"bit again without resting");last[k]=w.Tick;Check(V2.Distance(c.Prey,c.At)<=World.CrocReach,"bit out of reach");
                    if(health.TryGetValue(c.Victim,out float before)){float max=w.Listed(0).Health;Check(c.Swallowed==(before<=max*.5f+.01f),"swallowed the wrong creep");}}
            }
            Check(bites>=10&&w.Crocs.Sum(c=>c.Bites)==bites&&w.Crocs.Any(c=>c.Eaten>0)&&w.Killed==w.Crocs.Sum(c=>c.Eaten),"bites "+bites+" kills "+w.Killed);
            // Flyers cross untouched.
            w=Keep(c=>c.Waves[0]=new WaveSpec{Count=1,Health=1000,Speed=1.4f,Giant=true});w.StartWave();Enemy big=null;for(int i=0;i<30*120&&w.WaveActive&&w.Crocs.All(c=>c.Bites==0);i++){w.Step();big=w.Enemies.FirstOrDefault()??big;}Check(big!=null&&w.Crocs.Any(c=>c.Bites>0)&&w.Enemies.All(e=>e.Health>=1000*(1-World.CrocGiantShare)-.1f),"a giant lost more than a mouthful");
            w=Keep(c=>c.Waves[0]=c.Waves[7].Flying?c.Waves[7]:c.Waves.First(q=>q.Flying&&q.Chief==null||q.Flying));w.StartWave();for(int i=0;i<30*60&&w.WaveActive&&!w.Finished;i++)w.Step();Check(w.Crocs.All(c=>c.Bites==0||w.Listed(0).Chief!=null),"a flyer was bitten");
            // A boss only loses a mouthful.
            w=Keep(c=>{var b=c.Waves[4].Chief;c.Waves[0]=new WaveSpec{Name=b.Name,Count=1,Health=1000,Speed=1.4f,Trait=Trait.Charger};});w.StartWave();for(int i=0;i<30*120&&w.WaveActive&&!w.Finished&&w.Crocs.All(c=>c.Bites==0);i++)w.Step();var bitten=w.Crocs.First(c=>c.Bites>0);Check(!bitten.Swallowed&&w.Enemies.Any(e=>Math.Abs(e.Health-970)<.1f),"a boss was half eaten");
        }
        public static void ScoutAdvice()
        {
            foreach(string map in new[]{"iron","winter","sun","salt","gloam","keep"}) for(int f=0;f<(map=="iron"?8:4);f++) {
                var c=RemakeRules.Apply(MapCases.Load(map));var w=new World(c,new MatchOptions{Factions=new[]{f,0,0,0},AutomaticWaves=false});w.Players[0].Gold=9999;var names=Enumerable.Range(0,w.LaneCount).Select(i=>"Road "+i).ToArray();
                Advisor Ask(){var survey=new MazeSurvey(c);survey.Arrange(w.Grid.Towers.Select(t=>new V2(t.CellX,t.CellY)));return new Advisor(w,names).Study(survey.Measure());}
                var first=Ask();Check(first.Tips[0].Need==Need.Guns&&first.Tips[0].Urgent&&first.Roads.All(r=>r==Grade.Weak),"an empty field should be called weak");
                foreach(var t in first.Tips)if(t.Design>=0)Check(w.DesignAvailable(t.Design)&&w.RequirementsMet(t.Design),"advised a tower this player cannot build");
                // Ground-only guns everywhere must still raise the alarm once flyers are next.
                c.Waves[0]=c.Waves.First(v=>v.Flying);var d=c.Factions[f].Designs.First(k=>c.Catalog[k].Spec.Damage>0&&c.Catalog[k].Spec.TargetsGround);var blind=c.Catalog[d].Spec.Copy();blind.TargetsAir=false;foreach(var lane in c.Lanes)w.Grid.Build(lane.Spawn.X+2,lane.Spawn.Y-6,blind.Copy());
                Check(w.PreviewWave(0).Flying,"the first flyers should fly");var air=Ask();Check(air.Tips[0].Need==Need.Air&&air.Tips[0].Title=="Nothing you own can hit flyers","flyers unannounced: "+air.Tips[0].Title);Check(air.Tips[0].Design>=0&&c.Catalog[air.Tips[0].Design].Spec.TargetsAir,"advised a tower that cannot hit flyers");
                // Buying what it asks for settles it: a giant gun beside every road silences the warning.
                var god=new TowerSpec{Damage=200000,Interval=.05f,Range=60};Check(w.Grid.Build(first.Tips[0].Spot.X+2,first.Tips[0].Spot.Y+3,god)!=null||w.Grid.Build(first.Tips[0].Spot.X-2,first.Tips[0].Spot.Y,god)!=null||w.Grid.Build(first.Tips[0].Spot.X+3,first.Tips[0].Spot.Y,god)!=null,"no room for the test gun");
                var safe=Ask();Check(safe.Roads.All(r=>r==Grade.Holds)&&!safe.Tips.Any(t=>t.Urgent),"still worried: "+safe.Tips[0].Title);
            }
        }
        public static void CrowdKeepsMoving()
        {
            var c=Balance.Map(true);c.Economy=false;c.StartingLives=100000;c.Waves=new[]{new WaveSpec{Name="Crowd",Count=30,Health=50000,Speed=2.2f,SpawnInterval=.12f,Radius=.2f}};
            var w=new World(c,new MatchOptions{AutomaticWaves=false});var plan=Balance.Plan("iron",3);foreach(var cell in plan.cells.Take(plan.walls)){var q=c.Catalog[0].Spec.Copy();q.Damage=0;w.Grid.Build(cell.X,cell.Y,q);}
            w.StartWave();for(int i=0;i<30*400&&w.WaveActive;i++){foreach(var e in w.Enemies){e.SlowFraction=.4f;e.SlowRemaining=1;}w.Step();}Check(!w.WaveActive,w.Enemies.Count+" creeps stand still");
        }
        /// <summary>A match saved and loaded must go on exactly as the original would have.</summary>
        public static void SavedMatch()
        {
            using(var s=new Session(m=>Balance.Map(m=="Ironfold"),StateDigest.Scenario)){s.Solo("Rimewatch","A");s.Send(new Packet{Kind=Kind.Faction,A=1});s.Send(new Packet{Kind=Kind.Ready});s.Send(new Packet{Kind=Kind.Difficulty,A=2});Check(s.World!=null,"no solo match");var kept=s.World.Save();using(var q=new Session(m=>Balance.Map(m=="Ironfold"),StateDigest.Scenario)){q.Resume("Rimewatch","A",kept);Check(q.World!=null&&StateDigest.Of(q.World)==StateDigest.Of(s.World),"solo match not carried on");}}
            foreach(bool iron in new[]{true,false}) {
                var c=Balance.Map(iron);var a=new World(c,new MatchOptions{Difficulty=Difficulty.Hard,Factions=new[]{2,0,0,0}});int gold=a.Gold;a.Players[0].Gold=3000;
                var roster=c.Factions[2].Designs;int n=0;var home=a.BuilderPosition;for(int y=-8;y<9&&n<14;y+=2)for(int x=-8;x<9&&n<14;x+=2){a.SelectedDesign=roster[n%2];if(a.OrderBuild((int)home.X+x,(int)home.Y+y,out _,true))n++;}
                for(int i=0;i<1200;i++)a.Step();Check(a.Grid.Towers.Count>8,"too few towers");a.Upgrade(a.Grid.Towers[1].Id,out _);a.SetAim(a.Grid.Towers[2].Id,Aim.Strongest);a.Sell(a.Grid.Towers[3].Center.X,a.Grid.Towers[3].Center.Y);
                a.StartWave();for(int i=0;i<30*300&&a.WaveActive&&!a.Finished;i++){if(i%200==199)foreach(var e in a.Enemies)e.Health=Math.Min(e.Health,1);a.Step();}Check(!a.Finished,"lost the first wave");a.OrderBuild((int)home.X,(int)home.Y+9,out _,true);
                var data=a.Save();var b=World.Resume(c,data);Check(b.Save().SequenceEqual(data),"save changed by loading");Check(b.Gold==a.Gold&&b.Lives==a.Lives&&b.NextWaveSeconds==a.NextWaveSeconds,"state lost");
                for(int i=0;i<2400&&!a.Finished;i++){a.Step();b.Step();if(i%300==0)Check(StateDigest.Of(a)==StateDigest.Of(b),"loaded match drifted at tick "+i);}Check(a.WaveIndex==1,"second wave never came");
            }
        }
    }
}
