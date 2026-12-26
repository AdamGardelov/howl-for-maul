using System;
namespace FrostMaze.Simulation
{
    public enum BoonKind{SpreadingCold,CrookedRoads,GiantKillers,FirstBlood,FinishingBlow,WideBlasts,LongChains,OpenSky,OldMasters,ShoulderToShoulder,LoneWolves,WarChest,CheapCraft,EasyComeEasyGo,LongReach,SharpPoints,MendTheGate,DeepFrost}
    /// <summary>What a fallen boss leaves behind. Three are offered, one is kept for the rest of the match.</summary>
    public sealed class Boon
    {
        public readonly string Name,Text;Boon(string name,string text){Name=name;Text=text;}
        public const float Bends=1.5f,MostBends=.68f,Finish=.12f;public const int Mends=8,Chest=5;
        public static readonly Boon[] All={
            new Boon("Spreading Cold","Your towers that slow also catch two creeps near the one they hit."),
            new Boon("Crooked Roads","Every corner slows walkers half as much again, up to 68%."),
            new Boon("Giant Killers","Bosses and giants take 45% more damage from your towers."),
            new Boon("First Blood","Your towers hit unhurt creeps 60% harder."),
            new Boon("Finishing Blow","Any creep you leave with less than 12% health falls at once. Bosses fall at 4%."),
            new Boon("Wide Blasts","Your blasts reach 45% further."),
            new Boon("Long Chains","Your chains jump on to two more creeps."),
            new Boon("Open Sky","Your towers that shoot at everything do full damage to flyers."),
            new Boon("Old Masters","Your level three towers fire a quarter faster."),
            new Boon("Shoulder to Shoulder","Your towers that touch three others fire a third faster."),
            new Boon("Lone Wolves","Your towers that touch no other tower hit 70% harder."),
            new Boon("War Chest","Every fifth coin you earn brings another one with it."),
            new Boon("Cheap Craft","Your upgrades cost a quarter less."),
            new Boon("Easy Come, Easy Go","Selling a tower gives back nine tenths of its cost. Move your maze whenever you like."),
            new Boon("Long Reach","All your towers reach further."),
            new Boon("Sharp Points","Your shots ignore armour and crack shells three times as fast."),
            new Boon("Mend the Gate","Eight lost lives come back, right now."),
            new Boon("Deep Frost","Your slows bite half as hard again and last twice as long.")};
        public static Boon Of(int kind)=>All[kind];
    }
    public sealed partial class World
    {
        /// <summary>Lives won back.</summary>
        public int Restored { get; private set; }
        static bool Has(PlayerState p,BoonKind b)=>(p.Boons&1<<(int)b)!=0;
        public bool Holds(int player,BoonKind b)=>player>=0&&player<Players.Length&&Has(Players[player],b);
        /// <summary>One crooked mind is enough: the roads belong to everybody.</summary>
        public bool Crooked { get{foreach(var p in Players)if(Has(p,BoonKind.CrookedRoads))return true;return false;} }
        /// <summary>The three on the table for a player, or nothing. Later ones wait behind.</summary>
        public int[] Offer(int player){var o=Players[player].Offers;return o.Count<3?null:new[]{o[0],o[1],o[2]};}
        bool Fits(PlayerState p,BoonKind b)
        {
            if(Has(p,b)||p.Offers.Contains((int)b))return false;
            bool Any(Predicate<TowerSpec> want){for(int f=0;f<Config.Factions.Length;f++)if((p.UnlockedFactions&1<<f)!=0)foreach(int d in Config.Factions[f].Designs){var s=Config.Catalog[d].Spec;if(s.Damage>0&&want(s))return true;}return false;}
            switch(b) {
                case BoonKind.SpreadingCold:return Any(s=>s.SlowFraction>0);
                case BoonKind.DeepFrost:return Config.SlowShare>.5f&&Any(s=>s.SlowFraction>0);
                case BoonKind.WideBlasts:return Any(s=>s.SplashRadius>0);
                case BoonKind.LongChains:return Any(s=>s.ChainTargets>0);
                case BoonKind.OpenSky:return Any(s=>s.TargetsAir&&s.TargetsGround);
                case BoonKind.SharpPoints:foreach(var w in Config.Waves)if(w.Shell>2||w.Armour>8)return true;return false;
                case BoonKind.MendTheGate:return Config.StartingLives-Lives>=5;
                case BoonKind.CrookedRoads:return !Crooked;
                default:return true;
            }
        }
        /// <summary>
        /// Three for each player. The draw follows from the match itself, so every computer in it deals the same hand
        /// and no two matches deal alike.
        /// </summary>
        void DealBoons()
        {
            for(int i=0;i<Players.Length;i++) {
                var p=Players[i];uint roll=unchecked((uint)(Tick*2654435761L)+(uint)(i*40503+WaveIndex*7919+Killed*131+p.Gold*17));
                for(int k=0;k<3;k++) {
                    var open=new System.Collections.Generic.List<int>();for(int b=0;b<Boon.All.Length;b++)if(Fits(p,(BoonKind)b))open.Add(b);
                    if(open.Count==0){if(k>0)p.Offers.RemoveRange(p.Offers.Count-k,k);break;}
                    roll=unchecked(roll*1664525u+1013904223u);roll^=roll>>15;p.Offers.Add(open[(int)(roll%(uint)open.Count)]);
                }
            }
        }
        public bool ChooseBoon(int slot,out string reason)
        {
            var p=Player;if(Finished||p.Offers.Count<3||slot<0||slot>2){reason="Nothing to choose from.";return false;}
            int kind=p.Offers[slot];p.Offers.RemoveRange(0,3);p.Boons|=1<<kind;
            if((BoonKind)kind==BoonKind.MendTheGate)Restored+=Math.Min(Boon.Mends,Config.StartingLives-Lives);
            foreach(var t in Grid.Towers)Refit(t);reason=Boon.All[kind].Name+". "+Boon.All[kind].Text;return true;
        }
        static bool Touching(Tower a,Tower b)
        {
            const float slack=.01f;float x=Math.Min(a.CellX+a.Spec.Width,b.CellX+b.Spec.Width)-Math.Max(a.CellX,b.CellX),y=Math.Min(a.CellY+a.Spec.Height,b.CellY+b.Spec.Height)-Math.Max(a.CellY,b.CellY);
            return x>-slack&&y>-slack&&(x>slack||y>slack);
        }
        /// <summary>The numbers of a tower as they would be: its design, level, path, its owner's boons, the ground it stands on and who stands beside it.</summary>
        public TowerSpec Fitted(Tower t,int level,int path)
        {
            bool plain=Config.Catalog.Length==0;var from=plain?Config.Tower:Config.Catalog[t.Design].Spec;var s=from.Copy();
            for(int l=1;l<level;l++){s.Health*=1.5f;s.Damage*=l==2&&Config.Paths?Config.MasterDamage:Config.UpgradeDamage;s.Range+=.35f;}
            if(level>=3&&path>0&&Config.Paths)TowerPath.For(from)[path-1].Fit(s);
            if(s.Damage>0) {
                int mask=owners.TryGetValue(t.Id,out int o)?Players[o].Boons:0;bool On(BoonKind b)=>(mask&1<<(int)b)!=0;
                if(mask!=0||Config.Paths) {
                    int near=0;bool banner=false,lookout=false;foreach(var n in Grid.Towers)if(n!=t&&Touching(n,t)){near++;if(n.Path>0&&n.Spec.Damage<=0){banner|=n.Path==1;lookout|=n.Path==2;}}
                    if(banner)s.Damage*=1+TowerPath.BannerDamage;if(lookout)s.Range+=TowerPath.LookoutRange;
                    if(On(BoonKind.ShoulderToShoulder)&&near>=3)s.Interval/=1.33f;if(On(BoonKind.LoneWolves)&&near==0)s.Damage*=1.7f;
                }
                if(mask!=0) {
                    if(On(BoonKind.DeepFrost)&&s.SlowFraction>0){s.SlowFraction=Math.Min(.75f,s.SlowFraction*1.5f);s.SlowDuration*=2;}
                    if(On(BoonKind.LongChains)&&s.ChainTargets>0)s.ChainTargets+=2;if(On(BoonKind.SpreadingCold)&&s.SlowFraction>0)s.ChainTargets+=2;
                    if(On(BoonKind.WideBlasts))s.SplashRadius*=1.45f;if(On(BoonKind.GiantKillers))s.Giant+=.45f;if(On(BoonKind.FirstBlood))s.Fresh+=.6f;if(On(BoonKind.FinishingBlow))s.Finish=Boon.Finish;
                    if(On(BoonKind.OpenSky))s.FullAir=true;if(On(BoonKind.OldMasters)&&level>=3)s.Interval/=1.25f;if(On(BoonKind.LongReach))s.Range+=.6f;if(On(BoonKind.SharpPoints)){s.Pierces=true;s.Cracks=2;}
                }
                if(t.High)s.Range+=MazeGrid.LedgeReach;if(t.Fed)s.Interval/=MazeGrid.BloomHaste;
            }
            return s;
        }
        void Refit(Tower t)=>t.Spec=Fitted(t,t.Level,t.Path);
        void Resettle(Tower changed){if(!Config.Paths&&!Config.Boons)return;foreach(var t in Grid.Towers)if(t!=changed&&Touching(t,changed))Refit(t);}
        /// <summary>What a creep on fire loses, and to whom.</summary>
        void Smoulder(Enemy e)
        {
            if(e.BurnTime<=0)return;e.BurnTime-=FixedDelta;float d=Math.Min(e.Burning*FixedDelta,e.Health);if(d<=0)return;
            var by=Grid.Find(e.BurnBy);e.Health-=d;if(by!=null){by.Dealt+=d;by.WaveDealt+=d;if(e.Health<=0)by.Kills++;}
        }
    }
}
