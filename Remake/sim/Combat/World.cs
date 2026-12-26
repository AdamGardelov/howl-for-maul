using System;
using System.Collections.Generic;
namespace FrostMaze.Simulation
{
    public sealed partial class World
    {
        public const float FixedDelta = 1f / 30f;
        public readonly Scenario Config;
        public readonly MazeGrid Grid;
        public readonly FlowNavigation Navigation;
        public readonly List<Enemy> Enemies = new List<Enemy>();
        public int WaveIndex { get; private set; } = -1;
        public int Pending
        {
            get; private set;
        }
        public int Killed
        {
            get; private set;
        }
        public int Leaked
        {
            get; private set;
        }
        public long Tick
        {
            get; private set;
        }
        public bool WaveActive => Pending > 0 || Enemies.Count > 0;
        public const int IntermissionSeconds=30,IntermissionTicks=30*IntermissionSeconds;
        public long NextWaveTick { get; private set; } = -1;
        public bool CountingDown => !Finished&&!WaveActive&&NextWaveTick>=0;
        public int NextWaveSeconds => CountingDown?(int)Math.Max(0,(NextWaveTick-Tick+29)/30):0;
        public bool TowersFire = true;
        public readonly PlayerState[] Players;
        public int ActivePlayer { get; private set; }
        public Difficulty Difficulty { get; }
        PlayerState Player => Players[ActivePlayer];
        public void SelectPlayer(int index) { if(index<0||index>=Players.Length)throw new ArgumentOutOfRangeException(nameof(index)); ActivePlayer=index; }
        public int Gold { get=>Player.Gold; private set=>Player.Gold=value; }
        public int Wood => Player.Wood;
        public int TotalGoldEarned { get; private set; }
        public bool FactionUnlocked(int faction) => faction>=0&&faction<Config.Factions.Length&&(Player.UnlockedFactions&(1<<faction))!=0;
        public bool RosterVisible(int design) => Config.Factions.Length==0||Array.IndexOf(Config.Factions[Player.Faction].Designs,design)>=0;
        public bool ChooseFaction(int faction,out string reason)
        {
            if(Finished||!Config.FactionWoodUnlocks||faction<0||faction>=Config.Factions.Length){reason="Faction choice unavailable.";return false;}
            bool fresh=!FactionUnlocked(faction);
            if(fresh) {
                if(Config.Economy&&Wood<1){reason=LumberShort(1);return false;}
                if(Config.Economy)Player.Wood--;
                Player.UnlockedFactions|=1<<faction;
            }
            Player.Faction=faction;Player.SelectedDesign=Config.Factions[faction].Designs[0];
            reason=fresh?FactionName+" joined you. Their towers are yours to build.":"Building with "+FactionName+".";return true;
        }
        /// <summary>A player's part of the lumber a wave leaves. The team shares it out, one each, from the first builder on.</summary>
        public int LumberFor(int wave,int player){int all=Listed(wave).WoodReward;return all/Players.Length+(player<all%Players.Length?1:0);}
        /// <summary>The next wave, counted from one, that pays the active player lumber; 0 when none will.</summary>
        public int LumberWave {get{for(int i=Math.Max(0,rewardedWave+1);i<Config.Waves.Length;i++)if(LumberFor(i,ActivePlayer)>0)return i+1;return 0;}}
        string LumberShort(int need)=>"Need "+need+" lumber."+(LumberWave>0?" Clear wave "+LumberWave+" to earn some.":"");
        public int KillGold(int wave) => Listed(wave).KillGold<0?Config.KillReward:Listed(wave).KillGold;
        public int ClearGold(int wave) => Listed(wave).ClearGold<0?Config.WaveReward:Listed(wave).ClearGold;
        public readonly List<ShotEvent> Shots=new List<ShotEvent>();
        long nextShot;
        public bool DesignAvailable(int design) {
            if(Config.Factions.Length==0)return true;
            for(int f=0;f<Config.Factions.Length;f++)if(FactionUnlocked(f)&&Array.IndexOf(Config.Factions[f].Designs,design)>=0)return true;
            return false;
        }
        public string FactionName => Config.Factions.Length==0?"Free build":Config.Factions[Player.Faction].Name;
        public int SelectedDesign {get=>Player.SelectedDesign;set {if(value<0||value>=Math.Max(1,Config.Catalog.Length)||!DesignAvailable(value))throw new ArgumentOutOfRangeException();Player.SelectedDesign=value;} }
        public TowerSpec BuildSpec => Config.Catalog.Length==0?Config.Tower:Config.Catalog[SelectedDesign].Spec;
        public int BuildCost => Config.Catalog.Length==0?Config.TowerCost:Config.Catalog[SelectedDesign].Cost;
        public string BuildName => Config.Catalog.Length==0?"Bolt Spire":Config.Catalog[SelectedDesign].Name;
        public int BuildWoodCost => Config.Catalog.Length==0?0:Config.Catalog[SelectedDesign].WoodCost;
        int BuildRefund => Config.Catalog.Length==0?Config.SaleRefund:Config.Catalog[SelectedDesign].Refund;
        public int DefensesFor(WaveSpec wave)
        {
            int count=0;foreach(var tower in Grid.Towers)
                if(tower.Spec.Damage>0&&(wave.Flying?tower.Spec.TargetsAir:tower.Spec.TargetsGround))count++;
            return count;
        }
        public string WaveAdvice(int index)
        {
            var wave=PreviewWave(index);string advice=WaveAdvice(wave);
            for(int i=index;i<Config.Waves.Length;i++)if(!Config.Waves[i].Flying)return advice;
            int count=0,refund=0;
            foreach(var tower in Grid.Towers)
                if(TowerOwner(tower.Id)==ActivePlayer&&tower.Spec.Damage>0&&!tower.Spec.TargetsAir) {
                    count++;refund+=SaleRefund(tower.Id);
                }
            if(count==0)return advice;
            advice+=" Only flying waves remain. Your "+count+" ground-only weapons cannot fire; selling them would return "+refund+"g. Check flight-route coverage before launching.";
            foreach(var design in Config.Catalog)if(design.Requires!=null&&design.Requires.Length>0) {
                advice+=" Selling prerequisites can lock new champions.";break;
            }
            return advice;
        }
        public string WaveAdvice(WaveSpec wave)
        {
            string advice=wave.Flying?"Flying enemies ignore your maze.":wave.Speed>=2.6f?"Fast rush: lengthen the route and keep repeated firing coverage.":wave.SpawnInterval<=.45f&&wave.Count>=30?"Dense swarm: splash and chain attacks benefit from clustered enemies.":wave.Damage>=30?"Heavy siege: leave a route through your maze; sealed paths invite tower attacks.":"Keep an open winding route through overlapping tower ranges.";
            int choice=-1;float best=0;
            for(int i=0;i<Config.Catalog.Length;i++) {
                var d=Config.Catalog[i];var spec=d.Spec;
                if(!DesignAvailable(i)||spec.Damage<=0||!RequirementsMet(i)||!(wave.Flying?spec.TargetsAir:spec.TargetsGround))continue;
                float score=wave.Flying?(!spec.TargetsGround?100:0)+spec.Range:wave.Speed>=2.6f?spec.SlowFraction:wave.SpawnInterval<=.45f&&wave.Count>=30?spec.SplashRadius+spec.ChainTargets*.5f:0;
                if(score>best){choice=i;best=score;}
            }
            return choice<0?advice:advice+" Faction option: "+Config.Catalog[choice].Name+" ("+Config.Catalog[choice].Cost+"g).";
        }
        public int UpgradeCost(Tower tower)
        {
            int cost=(Config.Catalog.Length==0?Config.TowerCost:Config.Catalog[tower.Design].Cost)*tower.Level;
            return Holds(TowerOwner(tower.Id),BoonKind.CheapCraft)?(cost*3+3)/4:cost;
        }
        // Read-only inspector queries ignore records retained after siege destruction.
        public int TowerOwner(int id) => Grid.Find(id)!=null&&owners.TryGetValue(id,out int owner)?owner:-1;
        public int SaleRefund(int id) { var t=Grid.Find(id);return t!=null&&paidTowers.TryGetValue(id,out int refund)?(Fresh(t)?t.Paid:Holds(TowerOwner(id),BoonKind.EasyComeEasyGo)?t.Paid*9/10:refund):0; }
        /// <summary>A tower about to reach level three has to be told which of its two paths to take.</summary>
        public bool PathDue(Tower t)=>Config.Paths&&t.Level==2;
        public TowerPath[] PathsOf(Tower t)=>TowerPath.For(Config.Catalog.Length==0?Config.Tower:Config.Catalog[t.Design].Spec);
        public bool Upgrade(int id,out string reason)=>Upgrade(id,0,out reason);
        public bool Upgrade(int id,int path,out string reason)
        {
            var tower=Grid.Find(id);
            if(Finished||tower==null||!owners.TryGetValue(id,out int owner)||owner!=ActivePlayer){reason="Select one of your towers.";return false;}
            if(tower.Level>=3){reason="Maximum level reached.";return false;}
            bool parting=PathDue(tower);if(parting&&path!=1&&path!=2){reason="Choose one of its two paths.";return false;}
            int cost=UpgradeCost(tower);
            if(Config.Economy&&Gold<cost){reason="Not enough gold.";return false;}
            if(Config.Economy){Gold-=cost;tower.Paid+=cost;paidTowers[id]+=cost*3/4;}
            float oldHealth=tower.Spec.Health;
            tower.Level++;if(parting)tower.Path=path;Refit(tower);tower.Health+=tower.Spec.Health-oldHealth;if(parting&&tower.Spec.Damage<=0)Resettle(tower);
            reason=tower.Name+" upgraded to level "+tower.Level;return true;
        }
        int rewardCursor;
        readonly int[] waveGold, waveWood;
        int waveKilledStart,waveLeakedStart;
        public WaveSummary LastWaveSummary { get; private set; }
        void Reward(int amount) {
            if(WaveIndex>=0)TotalGoldEarned+=amount;
            for(int i=0;i<amount;i++) {
                Players[rewardCursor].Gold++;
                if(WaveIndex>=0&&LastWaveSummary==null)waveGold[rewardCursor]++;
                if(WaveIndex>=0&&Has(Players[rewardCursor],BoonKind.WarChest)&&++Players[rewardCursor].Tithe>=Boon.Chest){Players[rewardCursor].Tithe=0;Players[rewardCursor].Gold++;TotalGoldEarned++;if(LastWaveSummary==null)waveGold[rewardCursor]++;}
                rewardCursor=(rewardCursor+1)%Players.Length;
            }
        }
        void SummarizeWave(bool cleared) { LastWaveSummary=new WaveSummary(WaveIndex+1,Killed-waveKilledStart,Leaked-waveLeakedStart,cleared,waveGold,waveWood); }
        public int LaneCount => Math.Max(1,Config.Lanes.Length);
        public V2 LaneSpawn(int lane) => Config.Lanes.Length==0?Config.Spawn:Config.Lanes[lane].Spawn;
        public V2[] LaneRoute(int lane,bool flying) => Config.Lanes.Length==0?(flying?Config.FlightRoute:Config.GroundRoute):(flying?Config.Lanes[lane].FlightRoute:Config.Lanes[lane].GroundRoute);
        public V2[] RouteFor(Enemy enemy) => LaneRoute(enemy.Lane,enemy.Spec.Flying);
        public int Lives => Math.Max(0, Config.StartingLives - Leaked + Restored);
        public bool Defeated => Config.Economy && Lives == 0;
        public bool Won => !Defeated && !Endless && WaveIndex == Config.Waves.Length - 1 && !WaveActive && rewardedWave == WaveIndex;
        public bool Finished => Defeated || Won;
        public V2 BuilderPosition { get=>Player.Position; private set=>Player.Position=value; }
        public V2 BuilderDestination { get=>Player.Destination; private set=>Player.Destination=value; }
        public int QueuedBuilds => Player.Queue.Count+(HasBuildOrder?1:0);
        public bool HasBuildOrder { get=>Player.HasBuildOrder; private set=>Player.HasBuildOrder=value; }
        public V2 BuildOrder { get=>Player.BuildOrder; private set=>Player.BuildOrder=value; }
        public string BuilderNotice { get=>Player.Notice; private set=>Player.Notice=value; }
        int rewardedWave = -1;
        readonly Dictionary<int, int> paidTowers = new Dictionary<int, int>();
        /// <summary>Walk somewhere. With keepPlan the builder goes there first and then carries on building; otherwise the plan is dropped.</summary>
        public void MoveBuilder(V2 destination, bool keepPlan=false)
        {
            if (Finished) return;
            var goal = new V2(Geometry.Clamp(destination.X, .5f, Config.Width - .5f), Geometry.Clamp(destination.Y, .5f, Config.Height - .5f));
            if(keepPlan&&HasBuildOrder){Player.Detour=goal;BuilderNotice="";return;}
            HasBuildOrder = false;Player.Queue.Clear();Player.Detour=null;
            BuilderDestination = goal;
            BuilderNotice = "Moving. Previous build order cancelled.";
        }
        /// <summary>Orders may outrun your purse: the builder waits beside the next site until it is affordable.</summary>
        public bool OrderBuild(float x, float y, out string reason, bool append=false)
        {
            if (!Config.BuilderEnabled) return Build(x, y, out reason);
            if (!CanBuild(x, y, out reason)&&!(append&&reason==NoGold)) return false;
            var size=BuildSpec;
            if(append&&HasBuildOrder) {
                foreach(var task in Orders(Player)) {
                    var other=Config.Catalog.Length==0?Config.Tower:Config.Catalog[task.Design].Spec;
                    if(x<task.X+other.Width&&x+size.Width>task.X&&y<task.Y+other.Height&&y+size.Height>task.Y){reason="A tower is already planned here.";return false;}
                }
                if(Player.Queue.Count>=128){reason="Build queue is full.";return false;}
                Player.Queue.Enqueue(new BuildTask{X=x,Y=y,Design=SelectedDesign});
                BuilderNotice=reason="";return true;
            }
            Player.Queue.Clear();
            Begin(new BuildTask{X=x,Y=y,Design=SelectedDesign});
            BuilderNotice = reason = "";
            return true;
        }
        /// <summary>Everything a player still intends to build, in order.</summary>
        public static IEnumerable<BuildTask> Orders(PlayerState p)
        {
            if(p.HasBuildOrder)yield return new BuildTask{X=p.BuildOrder.X,Y=p.BuildOrder.Y,Design=p.OrderedDesign};
            foreach(var task in p.Queue)yield return task;
        }
        public bool Unplan(float x,float y)
        {
            if(HasBuildOrder&&Inside(BuildOrder.X,BuildOrder.Y,Player.OrderedDesign,x,y)){HasBuildOrder=false;BuilderDestination=BuilderPosition;Next();return true;}
            var keep=Player.Queue.ToArray();bool found=false;Player.Queue.Clear();
            foreach(var task in keep)if(!found&&Inside(task.X,task.Y,task.Design,x,y))found=true;else Player.Queue.Enqueue(task);
            return found;
        }
        bool Inside(float cx,float cy,int design,float x,float y){var s=Config.Catalog.Length==0?Config.Tower:Config.Catalog[design].Spec;return x>=cx&&y>=cy&&x<cx+s.Width&&y<cy+s.Height;}
        void Begin(BuildTask task)
        {
            var spec=Config.Catalog.Length==0?Config.Tower:Config.Catalog[task.Design].Spec;
            Player.OrderedDesign=task.Design;Player.Waited=0;BuildOrder=new V2(task.X,task.Y);HasBuildOrder=true;
            BuilderDestination=new V2(task.X+spec.Width*.5f,task.Y+spec.Height*.5f);
        }
        const float CloseBy=12;
        /// <summary>Plans are built in the order given, except that the builder finishes what is close by before crossing the map.</summary>
        void Next()
        {
            if(Player.Queue.Count==0)return;
            bool Far(BuildTask t)=>V2.Distance(BuilderPosition,new V2(t.X,t.Y))>CloseBy;
            var all=Player.Queue.ToArray();int pick=Array.FindIndex(all,t=>!Far(t));if(pick<=0){Begin(Player.Queue.Dequeue());return;}
            Player.Queue.Clear();
            for(int i=0;i<all.Length;i++)if(i!=pick)Player.Queue.Enqueue(all[i]);
            Begin(all[pick]);
        }
        /// <summary>One tick on foot. True once the builder stands as close to the goal as it can get.</summary>
        bool Walk(V2 goal)
        {
            var p=Player;float left=Config.BuilderSpeed*FixedDelta;
            bool stale=p.Route==null||!p.RouteGoal.Equals(goal);
            if(!stale&&p.RouteVersion!=Grid.Version) {
                // Only towers standing in the remaining way are worth a new search.
                var at=p.Position;foreach(var q in p.Route){if(!Grid.Clear(at,q,BuilderPath.Radius)){stale=true;break;}at=q;}
                p.RouteVersion=Grid.Version;
            }
            if(stale){p.Route=BuilderPath.Find(Grid,p.Position,goal);p.RouteGoal=goal;p.RouteVersion=Grid.Version;}
            while(p.Route.Count>0) {
                var way=p.Route[0]-p.Position;float length=way.Length;
                if(length>left){p.Position+=way.Normalized*left;return false;}
                p.Position=p.Route[0];p.Route.RemoveAt(0);left-=length;
            }
            return true;
        }
        void StepBuilder()
        {
            if (!Config.BuilderEnabled) return;
            if(Player.Detour is V2 detour){if(Walk(detour))Player.Detour=null;return;}
            bool arrived=false;
            if(!HasBuildOrder||V2.Distance(BuilderPosition,BuilderDestination)>Config.BuildRange)arrived=Walk(BuilderDestination);
            if (!HasBuildOrder) return;
            if (V2.Distance(BuilderPosition, BuilderDestination) > Config.BuildRange) {
                if(arrived){BuilderNotice="The builder cannot reach that spot.";HasBuildOrder=false;BuilderDestination=BuilderPosition;Next();}
                return;
            }
            int selected=SelectedDesign;SelectedDesign=Player.OrderedDesign;
            bool built=Build(BuildOrder.X, BuildOrder.Y, out string message);
            SelectedDesign=selected;
            if(!built&&message==NoGold){if(Player.Waited++==0)BuilderNotice="Waiting for gold.";return;}
            // A creep standing on the site moves on by itself; give it a moment before trying the next site.
            if(!built&&message==Crowded&&Player.Waited++<30)return;
            if(!built&&message==Crowded&&Player.Queue.Count>0)Player.Queue.Enqueue(new BuildTask{X=BuildOrder.X,Y=BuildOrder.Y,Design=Player.OrderedDesign});
            else if(!built)BuilderNotice="Skipped order: "+message;
            else BuilderNotice=message;
            HasBuildOrder=false;BuilderDestination=BuilderPosition;Next();
        }
        readonly float[] spawnTimers;
        readonly int[] lanePending;
        readonly Dictionary<int,int> owners=new Dictionary<int,int>();
        readonly MatchOptions options;
        WaveSpec currentWave;
        public World Restart() => new World(Config,options);
        int nextEnemy = 1;
        public World(Scenario config, MatchOptions matchOptions=null)
        {
            config.Validate();
            Config = config;
            var selected=matchOptions??new MatchOptions(); selected.Validate(config.BuilderStarts.Length==0?4:config.BuilderStarts.Length);
            options=new MatchOptions {PlayerCount=selected.PlayerCount,AutomaticWaves=selected.AutomaticWaves,UseSelectedSoloStart=selected.UseSelectedSoloStart,Difficulty=selected.Difficulty,StartingPositions=(int[])selected.StartingPositions.Clone(),Factions=(int[])selected.Factions.Clone()};
            Difficulty=options.Difficulty;
            Players=new PlayerState[options.PlayerCount];
            for(int i=0;i<Players.Length;i++) {
                var pos=config.Lanes.Length==0?config.Spawn:Players.Length==1&&!options.UseSelectedSoloStart?config.SoloBuilderStart:config.BuilderStarts[options.StartingPositions[i]];
                int faction=options.Factions[i];
                if(config.Factions.Length>0&&(faction<0||faction>=config.Factions.Length))throw new ArgumentException("Invalid faction.");
                Players[i]=new PlayerState {Position=pos,Destination=pos,Faction=faction,UnlockedFactions=1<<faction,SelectedDesign=config.Factions.Length==0?0:config.Factions[faction].Designs[0]};
            }
            waveGold=new int[Players.Length];waveWood=new int[Players.Length];
            Reward(config.StartingGold);
            spawnTimers=new float[LaneCount]; lanePending=new int[LaneCount];
            Grid = new MazeGrid(config.Width, config.Height){Fences=config.Fences,Gates=config.Gates};
            foreach(var block in config.Terrain)Grid.AddTerrain(block);Grid.Tide(config.LowTide(0));
            Crocs=new Croc[config.Dens.Length];for(int i=0;i<Crocs.Length;i++)Crocs[i]=new Croc{At=config.Dens[i]};
            Grid.TowerChanged+=Resettle;
            Navigation = new FlowNavigation(Grid, config.NavigationStep, config.BreachCost);
        }
        public bool StartWave()
        {
            if (Finished || WaveActive || WaveIndex + 1 >= WaveTotal)
                return false;
            NextWaveTick=-1;
            WaveIndex++;Grid.Tide(Config.LowTide(WaveIndex));
            LastWaveSummary=null;Array.Clear(waveGold,0,waveGold.Length);Array.Clear(waveWood,0,waveWood.Length);
            waveKilledStart=Killed;waveLeakedStart=Leaked;
            currentWave=PreviewWave(WaveIndex);
            Pending=currentWave.Count*LaneCount;
            if(currentWave.Chief!=null){chiefDue=true;Pending++;}
            foreach(var t in Grid.Towers)t.WaveDealt=0;
            for(int lane=0;lane<LaneCount;lane++){lanePending[lane]=currentWave.Count;spawnTimers[lane]=0;}
            return true;
        }
        // A fresh copy keeps previews, difficulty scaling and actual spawns in agreement.
        public WaveSpec PreviewWave(int index)
        {
            var source=Listed(index);
            float factor=Difficulty==Difficulty.Relaxed?.7f:Difficulty==Difficulty.Hard?1.4f:1f;
            return source.Scaled((Difficulty==Difficulty.Relaxed?Config.RelaxedHealth:Difficulty==Difficulty.Hard?Config.HardHealth:1)*Config.CrewHealth[Math.Min(Players.Length,4)-1],factor);
        }
        public IEnumerable<int> MissingPrerequisites(int design)
        {
            if(Config.Catalog.Length==0)yield break;
            foreach(int required in Config.Catalog[design].Requires??Array.Empty<int>()) {
                bool found=false;
                foreach(var tower in Grid.Towers)
                    if(tower.Design==required&&owners.TryGetValue(tower.Id,out int owner)&&owner==ActivePlayer){found=true;break;}
                if(!found)yield return required;
            }
        }
        public bool RequirementsMet(int design)
        {
            foreach(int missing in MissingPrerequisites(design))return false;
            return true;
        }
        public float PlacementStep => Config.LayoutRows.Length>0?.5f:1f;
        public V2 SnapBuildOrigin(V2 point) => new V2((float)Math.Floor(point.X/PlacementStep)*PlacementStep,(float)Math.Floor(point.Y/PlacementStep)*PlacementStep);
        public bool CanBuild(float x, float y, out string reason)
        {
            if(float.IsNaN(x)||float.IsNaN(y)||float.IsInfinity(x)||float.IsInfinity(y)||Math.Abs(x/PlacementStep-Math.Round(x/PlacementStep))>.0001||Math.Abs(y/PlacementStep-Math.Round(y/PlacementStep))>.0001){reason="Align the tower to the placement grid.";return false;}
            if (Finished) { reason = "Match finished. Reset to play again."; return false; }
            if(!RequirementsMet(SelectedDesign)){reason="Build each regular tower in your faction before its champion.";return false;}
            if(Config.Economy&&Wood<BuildWoodCost){reason=LumberShort(BuildWoodCost);return false;}
            var spec = BuildSpec;
            var replaced=Replaceable(x,y);
            if (Config.Economy && Gold + (replaced==null?0:SaleRefund(replaced.Id)) < BuildCost) { reason = NoGold; return false; }
            var center = new V2(x + spec.Width * 0.5f, y + spec.Height * 0.5f);
            var half = new V2(spec.Width * 0.5f - (1 - spec.Fill) * 0.5f, spec.Height * 0.5f - (1 - spec.Fill) * 0.5f);
            float protection = Config.NavigationStep * 1.5f;
            foreach (var wave in Config.Waves)
                protection = Math.Max(protection, wave.Radius);
            for(int lane=0;lane<LaneCount;lane++)
            if (Geometry.PointBox(LaneSpawn(lane), center, half) < protection)
            {
                reason = "Keep the spawn clear.";
                return false;
            }
            for(int lane=0;lane<LaneCount;lane++) {
                var route=LaneRoute(lane,false);
                if (Geometry.PointBox(route[route.Length-1], center, half) < protection) {
                    reason = "Keep the exit clear.";
                    return false;
                }
            }
            foreach (var e in Enemies)
                if (replaced==null && !e.Spec.Flying && Geometry.PointBox(e.Position, center, half) < e.Spec.Radius)
                {
                    reason = Crowded;
                    return false;
                }
            if(!Grid.Buildable(x,y,spec.Width,spec.Height)){reason="Terrain cannot be built on.";return false;}
            bool occupied = x < 0 || y < 0 || x + spec.Width > Grid.Width || y + spec.Height > Grid.Height;
            foreach(var tower in Grid.Towers)if(tower!=replaced)occupied |= x<tower.CellX+tower.Spec.Width&&x+spec.Width>tower.CellX&&y<tower.CellY+tower.Spec.Height&&y+spec.Height>tower.CellY;
            if (occupied)
            {
                reason = "Outside map or occupied footprint.";
                return false;
            }
            reason = replaced==null?"Placement valid.":"Replaces "+replaced.Name+".";
            return true;
        }
        const string NoGold="Not enough gold.",Crowded="An enemy occupies this footprint.";
        /// <summary>One of your own towers of another design on exactly this cell; building here swaps it in place.</summary>
        public Tower Replaceable(float x,float y)
        {
            foreach(var t in Grid.Towers)if(Math.Abs(t.CellX-x)<.01f&&Math.Abs(t.CellY-y)<.01f)
                return t.Design!=SelectedDesign&&!(Config.Catalog.Length>0&&Array.IndexOf(Config.Catalog[SelectedDesign].Requires??Array.Empty<int>(),t.Design)>=0)&&TowerOwner(t.Id)==ActivePlayer&&t.Spec.Width==BuildSpec.Width&&t.Spec.Height==BuildSpec.Height?t:null;
            return null;
        }
        /// <summary>Placed since the last wave ended, with no wave running: experiments cost nothing.</summary>
        public bool Fresh(Tower t)=>Config.FreeRevision&&!WaveActive&&t.PlacedAfter==WaveIndex;
        public bool Build(float x, float y, out string reason)
        {
            if (!CanBuild(x, y, out reason)) return false;
            var center = new V2(x + BuildSpec.Width * .5f, y + BuildSpec.Height * .5f);
            if (Config.BuilderEnabled && V2.Distance(BuilderPosition, center) > Config.BuildRange)
            { reason = "Builder out of range. Issue a build order."; return false; }
            var replaced=Replaceable(x,y);
            if(replaced!=null&&!Sell(replaced.Center.X,replaced.Center.Y)){reason="Cannot replace this tower.";return false;}
            var tower = Grid.Build(x, y, BuildSpec.Copy());
            if (tower == null) { reason = "Invalid tower footprint."; return false; }
            tower.Design=SelectedDesign;tower.Name=BuildName;owners[tower.Id]=ActivePlayer;tower.PlacedAfter=WaveActive?-2:WaveIndex;tower.Paid=BuildCost;
            if (Config.Economy) { Gold -= BuildCost; Player.Wood-=BuildWoodCost; paidTowers[tower.Id] = BuildRefund; }
            if(Config.Paths||Config.Boons)Refit(tower);
            reason = "";
            return true;
        }
        public bool Sell(float x, float y)
        {
            if (Finished) return false;
            var t = Grid.At(x, y);
            int refund=t==null?0:SaleRefund(t.Id);
            if (t == null || owners.TryGetValue(t.Id,out int owner)&&owner!=ActivePlayer || !Grid.Remove(t.Id)) return false;
            if (paidTowers.ContainsKey(t.Id)) { Gold += refund; if(Config.Catalog.Length>0)Player.Wood+=Config.Catalog[t.Design].WoodCost; paidTowers.Remove(t.Id); }
            return true;
        }
        public Enemy Spawn(WaveSpec spec, V2 position, int lane=0)
        {
            if (!spec.Flying && !Grid.Clear(position, position, spec.Radius))
                return null;
            foreach (var other in Enemies)
                if (other.Spec.Flying == spec.Flying && V2.Distance(position, other.Position) < spec.Radius + other.Spec.Radius + 0.02f)
                    return null;
            var e = new Enemy { Id = nextEnemy++, Position = position, Lane=lane, Spec = spec, Health = spec.Health, Shell = spec.Shell };
            Enemies.Add(e);
            return e;
        }
        /// <summary>Walkers from one entrance take turns, left and right, where two roads are equally long. Fenced roads have only one way round.</summary>
        int Turn(int number)=>Config.Fences.Length>0?0:number%2==0?-1:1;
        float CheckpointRegion(Enemy enemy,V2[] route)
        {
            // Intermediate route hints are areas when a tower covers their exact point.
            // Terrain still separates areas; the terminal exit remains exact and protected.
            return !enemy.Spec.Flying && enemy.Checkpoint<route.Length-1
                && !Grid.Clear(enemy.Destination,enemy.Destination,enemy.Spec.Radius)
                ? 1.25f+enemy.Spec.Radius : 0;
        }
        public void Step()
        {
            if (Finished) return;
            Tick++;
            // The tide turns as soon as a wave is over, so there is time to build for the next one.
            if(!WaveActive)Grid.Tide(Config.LowTide(WaveIndex+1));
            // Alone, the clock waits while there is a boon to choose. Friends are never kept waiting.
            if(CountingDown&&Players.Length==1&&Players[0].Offers.Count>0)NextWaveTick++;
            if(CountingDown&&Tick>=NextWaveTick)StartWave();
            int active=ActivePlayer;
            for(int i=0;i<Players.Length;i++){ActivePlayer=i;StepBuilder();}
            ActivePlayer=active;
            for(int lane=0;lane<LaneCount;lane++)
                if(chiefDue&&lane==ChiefLane(WaveIndex)&&lanePending[lane]<=currentWave.Count/2){var chief=Spawn(currentWave.Chief,LaneSpawn(lane),lane);if(chief!=null){chief.Lean=Turn(WaveIndex/5);chiefDue=false;Pending--;}}
                else if(lanePending[lane]>0) {
                    spawnTimers[lane]-=FixedDelta;
                    if(spawnTimers[lane]>0)continue;
                    // Escorts and the rest take turns each for themselves, so both roads get their share of either.
                    int turn=currentWave.Count-lanePending[lane],every=currentWave.EscortEvery;bool escort=currentWave.Escort!=null&&turn%every==every/2;if(currentWave.Escort!=null){int led=(turn+every-1-every/2)/every;turn=escort?led:turn-led;}
                    var e=Spawn(escort?currentWave.Escort:currentWave,LaneSpawn(lane),lane);
                    if(e!=null) {
                        e.Lean=Turn(turn);
                        lanePending[lane]--;Pending--;spawnTimers[lane]=currentWave.SpawnInterval;
                    }
                }
            foreach (var tower in Grid.Towers)
            {
                tower.Cooldown = Math.Max(0, tower.Cooldown - (tower.Chilled>0?FixedDelta*ChillPace:FixedDelta));
                if(tower.Chilled>0)tower.Chilled=Math.Max(0,tower.Chilled-FixedDelta);
                tower.LastTarget = 0;
                if(tower.Stunned>0){tower.Stunned-=FixedDelta;continue;}
                if (!TowersFire || tower.Spec.Damage<=0 || tower.Cooldown > 0)
                    continue;
                var e=Choose(tower);if(e==null)continue;
                Hit(e,tower,true);
                if(tower.Spec.SplashRadius>0)foreach(var other in Enemies)
                    if(other!=e&&Exposed(other)&&other.Spec.Flying==e.Spec.Flying&&V2.Distance(other.Position,e.Position)<=tower.Spec.SplashRadius)Hit(other,tower,false);
                if(tower.Spec.ChainTargets>0) {
                    int left=tower.Spec.ChainTargets;
                    foreach(var other in Enemies)if(other!=e&&Exposed(other)&&(other.Spec.Flying?tower.Spec.TargetsAir:tower.Spec.TargetsGround)&&V2.Distance(other.Position,e.Position)<=2) {
                        Hit(other,tower,false);Shots.Add(new ShotEvent{Serial=++nextShot,Design=tower.Design,From=e.Position,To=other.Position,Flying=other.Spec.Flying,Chained=true,FromFlying=e.Spec.Flying});if(--left==0)break;
                    }
                }
                if(tower.Spec.Extra>0) {
                    int more=tower.Spec.Extra;
                    foreach(var other in Enemies)if(other!=e&&CanHit(tower,other)){Hit(other,tower,true);Shots.Add(new ShotEvent{Serial=++nextShot,Design=tower.Design,From=tower.Center,To=other.Position,Flying=other.Spec.Flying});if(--more==0)break;}
                }
                Shots.Add(new ShotEvent {Serial=++nextShot,Design=tower.Design,From=tower.Center,To=e.Position,Splash=tower.Spec.SplashRadius,Flying=e.Spec.Flying});
                if(Shots.Count>128)Shots.RemoveRange(0,Shots.Count-128);
                tower.Cooldown = tower.Spec.Interval;
                tower.LastTarget = e.Id;
            }
            StepMoat();bool crooked=Crooked;
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                if (e.Health <= 0)
                    continue;
                Smoulder(e);if(e.Health<=0)continue;
                if(e.ShieldTime>0&&(e.ShieldTime-=FixedDelta)<=0)e.Shield=0;
                if(e.Under>0)e.Under--;if(e.Tucked>0)e.Tucked--;if(e.Drummed>0)e.Drummed--;
                if(e.Down>0){e.Down--;e.Velocity=default;continue;}
                if(e.Spec.Trait!=Trait.None)Deed(e);
                var route = RouteFor(e);
                e.Destination = route[e.Checkpoint];
                float goalRegion=CheckpointRegion(e,route);
                if (V2.Distance(e.Position, e.Destination) < (goalRegion>0?goalRegion:Config.CheckpointRadius+e.Spec.Radius)
                    && (e.Spec.Flying || (goalRegion>0?Grid.TerrainClear(e.Position,e.Destination,e.Spec.Radius):Grid.Clear(e.Position,e.Destination,e.Spec.Radius))))
                {
                    e.Checkpoint++;
                    if (e.Checkpoint >= route.Length)
                    {
                        e.Health = 0;
                        e.Exited = true;
                        Leaked+=Math.Max(1,e.Spec.Toll);
                        continue;
                    }
                    e.Destination = route[e.Checkpoint];
                    goalRegion=CheckpointRegion(e,route);
                }
                V2 aim = e.Destination;float drag=0;
                e.Blocked = false;
                e.BlockerId = 0;
                if (!e.Spec.Flying)
                {
                    var field = Navigation.Get(e.Destination, e.Spec.Radius, false, goalRegion, e.Lean);
                    aim = Navigation.Waypoint(field, e.Position, out bool reachable, out _);
                    if(reachable){drag=DragAt(field,e.Position,crooked);e.Remaining=field.Distance[field.Index(e.Position)]+RoadAfter(route,e.Checkpoint,e.Spec.Radius);}
                    if (!reachable)
                    {
                        e.Blocked = true;
                        var breach = Navigation.Get(e.Destination, e.Spec.Radius, true, goalRegion, e.Lean);
                        aim = Navigation.Waypoint(breach, e.Position, out _, out var blocker);
                        if (blocker != null)
                        {
                            e.BlockerId = blocker.Id;
                            // Aim at closest rectangle point so melee approaches the collision boundary without entering it.
                            aim = new V2(Geometry.Clamp(e.Position.X, blocker.Center.X - blocker.Half.X, blocker.Center.X + blocker.Half.X), Geometry.Clamp(e.Position.Y, blocker.Center.Y - blocker.Half.Y, blocker.Center.Y + blocker.Half.Y));
                            if (Geometry.PointBox(e.Position, blocker.Center, blocker.Half) <= e.Spec.Radius + Config.AttackReach)
                            {
                                aim = e.Position;
                                e.AttackCooldown -= FixedDelta;
                                if (e.AttackCooldown <= 0)
                                {
                                    e.LastAttackTick=Tick;
                                    e.AttackDirection=(blocker.Center-e.Position).Normalized;
                                    Grid.Damage(blocker.Id, e.Spec.Damage);
                                    e.AttackCooldown = e.Spec.AttackInterval;
                                }
                            }
                        }
                    }
                }
                else e.Remaining=V2.Distance(e.Position,e.Destination)+RoadAfter(route,e.Checkpoint,0);
                var toAim = aim - e.Position;
                e.IntendedDirection = toAim.Normalized;
                e.SlowRemaining=Math.Max(0,e.SlowRemaining-FixedDelta);
                e.MazeDrag+=Geometry.Clamp(drag-e.MazeDrag,-.6f*FixedDelta,1.2f*FixedDelta);
                float speed=e.Spec.Speed*Math.Max(MinimumPace,(e.SlowRemaining>0?1-e.SlowFraction:1)*(1-e.MazeDrag))*(e.Haste>0?1.6f:e.Drummed>0?DrumPace:1)*(e.Tucked>0?TuckPace:1)*(e.Under>0&&e.Spec.Trait==Trait.Digger?DigPace:1);
                if(e.Haste>0)e.Haste-=FixedDelta;
                V2 desired = e.IntendedDirection * speed;
                V2 separation = new V2();
                foreach (var other in Enemies)
                    if (other != e && other.Health > 0 && other.Spec.Flying == e.Spec.Flying && e.Slip==0 && other.Slip==0)
                    {
                        var away = e.Position - other.Position;
                        float d = away.Length, range = (e.Spec.Radius + other.Spec.Radius) * 1.8f;
                        if (d > 0.0001f && d < range)
                            separation += away / d * ((range - d) / range * Config.Separation);
                    }
                // Bound avoidance so dense neighbours cannot create a false equilibrium on an open route.
                if (separation.Length > speed * 0.5f)
                    separation = separation.Normalized * (speed * 0.5f);
                desired += separation;
                if (desired.Length > speed)
                    desired = desired.Normalized * speed;
                if(e.DetourTicks>0&&!e.Blocked){desired=e.DetourDirection*speed;e.DetourTicks--;}
                var acceleration = desired - e.Velocity;
                float limit = Config.Acceleration * FixedDelta;
                if (acceleration.Length > limit)
                    acceleration = acceleration.Normalized * limit;
                e.Velocity += acceleration;
                var delta = e.Velocity * FixedDelta;
                if (toAim.Length < delta.Length && toAim.Length > 0.0001f)
                    delta = delta.Normalized * toAim.Length;
                if (toAim.Length < 0.001f)
                    delta = new V2();
                Move(e, delta);
                // Two walkers wedged in a gap would hold up the whole road: the one in front squeezes through after three seconds.
                if(e.Slip>0)e.Slip--;
                if(e.Spec.Flying||e.Blocked){e.Watched=0;e.Anchor=e.Position;}
                else if(++e.Watched>=90){if(V2.Distance(e.Anchor,e.Position)<.35f&&HeadsJam(e))e.Slip=45;e.Watched=0;e.Anchor=e.Position;}
            }
            for (int i = Enemies.Count - 1; i >= 0; i--)
                if (Enemies[i].Health <= 0)
                {
                    if (!Enemies[i].Exited)
                    {
                        if(Rises(Enemies[i]))continue;
                        Killed++;
                        var dead=Enemies[i];if (Config.Economy) Reward(Bounty(dead.Spec));
                        Enemies.RemoveAt(i);Fall(dead);
                        continue;
                    }
                    Enemies.RemoveAt(i);
                }
            if (!WaveActive && WaveIndex > rewardedWave && !Defeated)
            {
                rewardedWave = WaveIndex;
                if (Config.Economy) {
                    Reward(ClearGold(WaveIndex));
                    for(int i=0;i<Listed(WaveIndex).WoodReward;i++) {int p=i%Players.Length;Players[p].Wood++;waveWood[p]++;}
                }
                SummarizeWave(true);
                bool feast=Config.Boons&&Listed(WaveIndex).Chief!=null;if(feast)DealBoons();
                if(options.AutomaticWaves&&WaveIndex+1<WaveTotal)NextWaveTick=Tick+IntermissionTicks*(feast&&Players.Length>1?3:2)/2;
            }
            if(Defeated&&WaveIndex>=0&&LastWaveSummary==null)SummarizeWave(false);
            if (Finished) foreach(var player in Players){player.HasBuildOrder=false;player.Queue.Clear();}
        }
        /// <summary>The more a maze twists, the slower ground creeps move through it. Flyers never feel it.</summary>
        public const float DragPerRadian=.28f,MaximumDrag=.55f,MinimumPace=.3f;
        public static float Drag(float winding,bool crooked=false)=>crooked?Math.Min(Boon.MostBends,DragPerRadian*Boon.Bends*winding):Math.Min(MaximumDrag,DragPerRadian*winding);
        static float DragAt(FlowField field,V2 p,bool crooked)=>Drag(field.Winding[field.Index(p)],crooked);
        /// <summary>True for the creep nearest its goal among those around it. The rest are only queueing.</summary>
        bool HeadsJam(Enemy e)
        {
            foreach(var o in Enemies)if(o!=e&&o.Health>0&&!o.Spec.Flying&&o.Slip==0&&V2.Distance(o.Position,e.Position)<1.2f&&(o.Remaining<e.Remaining||o.Remaining==e.Remaining&&o.Id<e.Id))return false;
            return true;
        }
        void Move(Enemy e, V2 delta)
        {
            // Short substeps prevent tunnelling even at high configured speed.
            int steps = Math.Max(1, (int)Math.Ceiling(delta.Length / Math.Max(0.02f, e.Spec.Radius * 0.5f)));
            var step = delta / steps;
            var start = e.Position;
            for (int n = 0; n < steps; n++)
            {
                var before=e.Position;
                if (CanMove(e, e.Position + step))
                    e.Position += step;
                else if (CanMove(e, e.Position + new V2(step.X, 0)))
                    e.Position += new V2(step.X, 0);
                else if (CanMove(e, e.Position + new V2(0, step.Y)))
                    e.Position += new V2(0, step.Y);
                // Contact with a neighbour at a corner can defeat both axis slides.
                // Try deterministic side steps and brief backsteps, using swept collision checks.
                // A truly blocked route retains the normal siege behaviour.
                if(!e.Blocked&&V2.Distance(before,e.Position)<.000001f&&step.Length>.000001f) {
                    var tangent=new V2(-step.Y,step.X);int preferred=e.Id%2==0?1:-1;
                    for(int attempt=0;attempt<7;attempt++) {
                        int side=attempt%2==0?preferred:-preferred;
                        var candidate=attempt<2?step*.5f+tangent*(side*.8660254f):attempt<4?tangent*side:attempt<6?step*-.5f+tangent*(side*.8660254f):step*-1;
                        if(CanMove(e,e.Position+candidate)&&CanMove(e,e.Position+candidate.Normalized*(e.Spec.Radius*.5f))){e.Position+=candidate;e.DetourDirection=candidate.Normalized;e.DetourTicks=20;break;}
                    }
                }
            }
            e.Velocity = (e.Position - start) / FixedDelta;
        }
        bool CanMove(Enemy e, V2 to)
        {
            if (!Grid.InBounds(to, e.Spec.Radius) || (!e.Spec.Flying && !Grid.Clear(e.Position, to, e.Spec.Radius)))
                return false;
            if(e.Slip>0)return true;
            foreach (var other in Enemies)
                if (other != e && other.Health > 0 && other.Spec.Flying == e.Spec.Flying && other.Slip==0 && Geometry.PointSegment(other.Position, e.Position, to) < e.Spec.Radius + other.Spec.Radius - 0.001f
                    && V2.Distance(other.Position,to)<V2.Distance(other.Position,e.Position)) // overlapping ones may always part
                    return false;
            return true;
        }
    }
}
