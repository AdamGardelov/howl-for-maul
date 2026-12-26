using System;
using System.Collections.Generic;
namespace FrostMaze.Simulation
{
    /// <summary>What creeps and bosses can do beyond walking, and how towers pick among them.</summary>
    public sealed partial class World
    {
        bool chiefDue;
        /// <summary>The road a boss takes: a different one each time.</summary>
        public int ChiefLane(int wave)=>new[]{0,2,1,2}[((wave+1)/5+3)%4]%LaneCount;
        public const float MendReach=2.4f,MendShare=.05f,HowlReach=5.5f,HowlSilence=1.8f,HideBlock=.5f,ShieldShare=.07f;
        public const int MendTicks=30,BroodTicks=150,ShieldTicks=270,HowlTicks=300;
        public int Bounty(WaveSpec spec)=>WaveIndex<0?Config.KillReward:spec.KillGold>=0?spec.KillGold:KillGold(WaveIndex);
        // What the creeps and last bosses of single maps do.
        public const float DrumReach=2.8f,DrumPace=1.25f,ChillReach=2.6f,ChillPace=.5f,ShadeSight=.6f,TuckBlock=.25f,TuckPace=.4f,BombReach=2.4f,BombSilence=2.5f,DigPace=1.4f,SurgeReach=6,SurgeShare=.25f,RiseShare=.4f,ChewReach=4,ChewSilence=5,ChewShare=.02f,ChewLimit=.3f;
        public const int BurrowUp=120,BurrowUnder=60,DigUp=150,DigUnder=90,TuckTicks=90,SurgeTicks=240,RiseTicks=75,ChewTicks=210;
        void Deed(Enemy e)
        {
            var kind=e.Spec.Trait;
            if(e.NextDeed==0)e.NextDeed=kind==Trait.Mender?MendTicks+e.Id%MendTicks:kind==Trait.Matron?BroodTicks:kind==Trait.Shielded?90:kind==Trait.Burrower?45+e.Id*17%BurrowUp:kind==Trait.Drummer||kind==Trait.Chiller?1+e.Id%10:120;
            switch(kind) {
                case Trait.Drummer:
                    if(--e.NextDeed>0)return;e.NextDeed=10;bool heard=false;
                    foreach(var o in Enemies)if(o!=e&&o.Health>0&&!o.Spec.Flying&&!o.Spec.Boss&&o.Spec.Trait!=Trait.Drummer&&V2.Distance(o.Position,e.Position)<=DrumReach){o.Drummed=15;heard=true;}
                    if(heard&&Tick-e.LastDeedTick>=60)e.LastDeedTick=Tick;break;
                case Trait.Chiller:
                    if(--e.NextDeed>0)return;e.NextDeed=10;bool froze=false;
                    foreach(var t in Grid.Towers)if(t.Spec.Damage>0&&V2.Distance(t.Center,e.Position)<=ChillReach){t.Chilled=.5f;froze=true;}
                    if(froze&&Tick-e.LastDeedTick>=60)e.LastDeedTick=Tick;break;
                case Trait.Burrower:case Trait.Digger:
                    if(e.Under>0||--e.NextDeed>0)return;bool boss=kind==Trait.Digger;e.Under=boss?DigUnder:BurrowUnder;e.NextDeed=boss?DigUp:BurrowUp;e.LastDeedTick=Tick;break;
                case Trait.Hermit:if(e.Deeds==0&&e.Health<e.Spec.Health*.5f){e.Deeds=1;e.Tucked=TuckTicks;e.LastDeedTick=Tick;}break;
                case Trait.Surger:
                    if(--e.NextDeed>0)return;e.NextDeed=SurgeTicks;e.LastDeedTick=Tick;
                    foreach(var o in Enemies)if(o!=e&&o.Health>0&&!o.Spec.Flying&&V2.Distance(o.Position,e.Position)<=SurgeReach){o.SlowRemaining=0;o.Shield=o.Spec.Health*SurgeShare;o.ShieldTime=4;}
                    e.SlowRemaining=0;break;
                case Trait.Devourer:
                    if(--e.NextDeed>0)return;Tower prey=null;float near=ChewReach;
                    foreach(var t in Grid.Towers){float d=V2.Distance(t.Center,e.Position);if(t.Spec.Damage>0&&t.Stunned<=0&&d<near){near=d;prey=t;}}
                    if(prey==null){e.NextDeed=15;return;}
                    e.NextDeed=ChewTicks;e.LastDeedTick=Tick;prey.Stunned=ChewSilence;float fed=Math.Min(e.Spec.Health-e.Health,Math.Min(e.Spec.Health*ChewShare,e.Spec.Health*ChewLimit-e.Mended));if(fed>0){e.Health+=fed;e.Mended+=fed;}break;
                case Trait.Mender:
                    if(--e.NextDeed>0)return;e.NextDeed=MendTicks;bool any=false;
                    foreach(var o in Enemies)if(o!=e&&o.Health>0&&o.Health<o.Spec.Health&&o.Spec.Trait!=Trait.Mender&&!o.Spec.Boss&&o.Mended<o.Spec.Health&&V2.Distance(o.Position,e.Position)<=MendReach){float gain=Math.Min(o.Spec.Health-o.Health,o.Spec.Health*MendShare);o.Health+=gain;o.Mended+=gain;any=true;}
                    if(any)e.LastDeedTick=Tick;break;
                // Runs at every quarter of its health it loses.
                case Trait.Charger:if(e.Deeds<3&&e.Health<e.Spec.Health*(.75f-.25f*e.Deeds)){e.Deeds++;e.Haste=3;e.LastDeedTick=Tick;}break;
                case Trait.Matron:if(--e.NextDeed>0)return;e.NextDeed=BroodTicks;e.LastDeedTick=Tick;Hatch(e,e.Spec.Brood.Count);break;
                case Trait.Shielded:if(--e.NextDeed>0)return;e.NextDeed=ShieldTicks;e.LastDeedTick=Tick;e.Shield=e.Spec.Health*ShieldShare;e.ShieldTime=4;break;
                case Trait.Howler:
                    if(--e.NextDeed>0)return;e.NextDeed=HowlTicks;e.LastDeedTick=Tick;
                    foreach(var t in Grid.Towers)if(V2.Distance(t.Center,e.Position)<=HowlReach)t.Stunned=HowlSilence;
                    foreach(var o in Enemies)if(o!=e&&o.Health>0&&V2.Distance(o.Position,e.Position)<=HowlReach+1)o.Haste=3;break;
            }
        }
        /// <summary>Young ones appear around a creep, wherever there is room for them.</summary>
        void Hatch(Enemy from,int count)
        {
            for(int k=0;k<12&&count>0;k++) {
                float a=k*.7853982f+from.Id,r=k<8?.45f:.85f;var at=from.Position+new V2((float)Math.Cos(a),(float)Math.Sin(a))*r;
                if(!Grid.Clear(from.Position,at,from.Spec.Brood.Radius))continue;
                var y=Spawn(from.Spec.Brood,at,from.Lane);if(y==null)continue;y.Checkpoint=from.Checkpoint;y.Lean=from.Lean;y.Remaining=from.Remaining;count--;
            }
        }
        /// <summary>What is left once the next stop is reached. On a loop the stops lie across the middle from each other, so there it is measured along the road.</summary>
        float RoadAfter(V2[] route,int at,float radius)
        {
            float d=0;for(int i=at+1;i<route.Length;i++) {
                float leg=V2.Distance(route[i-1],route[i]);if(Config.Fences.Length>0&&radius>0){var f=Navigation.Get(route[i],radius);float walk=f.Distance[f.Index(route[i-1])];leg=float.IsPositiveInfinity(walk)?leg*1.6f:walk;}d+=leg;
            }
            return d;
        }
        /// <summary>The fallen that will not lie down, and those that take something with them.</summary>
        bool Rises(Enemy e)
        {
            if(e.Spec.Trait!=Trait.Undying||e.Deeds>0||e.Exited)return false;
            e.Deeds=1;e.Health=e.Spec.Health*RiseShare;e.Under=e.Down=RiseTicks;e.SlowRemaining=e.Haste=0;e.Velocity=default;e.LastDeedTick=Tick;return true;
        }
        void Fall(Enemy e)
        {
            if(e.Spec.Trait==Trait.Splitter||e.Spec.Trait==Trait.Shatterer)Hatch(e,e.Spec.Brood.Count);
            if(e.Spec.Trait==Trait.Bomber&&!e.Eaten)foreach(var t in Grid.Towers)if(V2.Distance(t.Center,e.Position)<=BombReach)t.Stunned=Math.Max(t.Stunned,BombSilence);
        }
        /// <summary>Whether shots of any kind can touch it now.</summary>
        static bool Exposed(Enemy e)=>e.Health>0&&e.Under==0;
        bool CanHit(Tower t,Enemy e)=>Exposed(e)&&(e.Spec.Flying?t.Spec.TargetsAir:t.Spec.TargetsGround)&&V2.Distance(t.Center,e.Position)<=t.Spec.Range*(e.Spec.Trait==Trait.Shade?ShadeSight:1);
        /// <summary>The creep this tower shoots next. Equals go to whoever arrived first.</summary>
        Enemy Choose(Tower t)
        {
            Enemy best=null;float score=0;
            foreach(var e in Enemies) {
                if(!CanHit(t,e))continue;float s;
                switch(t.Aim) {
                    case Aim.Strongest:s=-e.Health-e.Shield;break;
                    case Aim.Weakest:s=e.Health+e.Shield;break;
                    case Aim.Nearest:s=V2.Distance(t.Center,e.Position);break;
                    case Aim.Flyers:s=(e.Spec.Flying?0:1000000)+e.Remaining;break;
                    default:s=e.Remaining;break;
                }
                if(best==null||s<score){best=e;score=s;}
            }
            return best;
        }
        /// <summary>What is left of a hit after armour.</summary>
        public static float Pierce(float damage,WaveSpec v)=>v.Armour<=0?damage:Math.Max(damage*.2f,damage-v.Armour);
        void Hit(Enemy enemy,Tower tower,bool direct)
        {
            var spec=tower.Spec;float d=enemy.Spec.Flying&&spec.TargetsGround&&!spec.FullAir?spec.Damage*Config.MixedAirDamage:spec.Damage;
            if(spec.Giant>0&&(enemy.Spec.Boss||enemy.Spec.Giant))d*=1+spec.Giant;if(spec.Fresh>0&&enemy.Health>=enemy.Spec.Health)d*=1+spec.Fresh;if(spec.Cold>0&&enemy.SlowRemaining>0)d*=1+spec.Cold;
            if(!direct)d*=enemy.Spec.Trait==Trait.Hide?Math.Min(HideBlock,Config.BlastShare):Config.BlastShare;
            if(!spec.Pierces)d=Pierce(d,enemy.Spec);if(enemy.Shell>0){if(direct)enemy.Shell=Math.Max(0,enemy.Shell-1-spec.Cracks);d=0;}
            if(enemy.Tucked>0)d*=TuckBlock;
            if(enemy.Shield>0){float held=Math.Min(enemy.Shield,d);enemy.Shield-=held;d-=held;}
            float real=Math.Min(d,Math.Max(0,enemy.Health));tower.Dealt+=real;tower.WaveDealt+=real;if(enemy.Health>0&&enemy.Health<=d)tower.Kills++;
            enemy.Health-=d;
            if(spec.Burn>0&&d>0){float rate=d*spec.Burn/3;if(enemy.BurnTime<=0||rate>=enemy.Burning){enemy.Burning=rate;enemy.BurnTime=3;enemy.BurnBy=tower.Id;}}
            if(spec.Finish>0&&real>0&&enemy.Health>0&&enemy.Health<enemy.Spec.Health*(enemy.Spec.Boss?spec.Finish/3:spec.Finish)){tower.Dealt+=enemy.Health;tower.WaveDealt+=enemy.Health;tower.Kills++;enemy.Health=0;}
            float slow=enemy.Spec.Trait==Trait.Unslowed?0:enemy.Spec.Boss?spec.SlowFraction*.5f:spec.SlowFraction;slow*=Config.SlowShare;
            if(slow>0&&(enemy.SlowRemaining<=0||slow>=enemy.SlowFraction)) {enemy.SlowFraction=slow;enemy.SlowRemaining=spec.SlowDuration;}
        }
        public bool SetAim(int id,Aim aim)
        {
            var t=Grid.Find(id);if(Finished||t==null||TowerOwner(id)!=ActivePlayer||!Enum.IsDefined(typeof(Aim),aim))return false;t.Aim=aim;return true;
        }
        /// <summary>Hand gold to another builder.</summary>
        public bool Gift(int to,int amount,out string reason)
        {
            if(Finished||to<0||to>=Players.Length||to==ActivePlayer||amount<=0||amount>10000){reason="Choose another builder.";return false;}
            if(Gold<amount){reason=NoGold;return false;}
            Gold-=amount;Players[to].Gold+=amount;reason="Sent "+amount+" gold.";return true;
        }
        // ---- past the last wave
        public bool Endless { get; private set; }
        public int WaveTotal=>Endless?int.MaxValue:Config.Waves.Length;
        readonly Dictionary<int,WaveSpec> beyond=new Dictionary<int,WaveSpec>();
        /// <summary>After a win, keep the maze and fight on until it breaks.</summary>
        public bool FightOn()
        {
            if(!Won)return false;Endless=true;NextWaveTick=options.AutomaticWaves?Tick+IntermissionTicks:-1;return true;
        }
        /// <summary>The wave as designed for Normal. Past the campaign its second half repeats, tougher every time.</summary>
        public WaveSpec Listed(int index)
        {
            int n=Config.Waves.Length;if(index<0||index>=WaveTotal)throw new ArgumentOutOfRangeException(nameof(index));
            if(index<n)return Config.Waves[index];
            if(beyond.TryGetValue(index,out var w))return w;
            int half=Math.Max(1,n/2),k=index-n;float tough=(float)(Math.Pow(1.65,k/half+1)*Math.Pow(1.06,k%half));
            w=Config.Waves[n-half+k%half].Scaled(tough,1+.1f*k);w.WoodReward=0;return beyond[index]=w;
        }
    }
}
