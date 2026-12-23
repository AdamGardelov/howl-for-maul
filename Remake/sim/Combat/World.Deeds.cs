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
        void Deed(Enemy e)
        {
            if(e.NextDeed==0)e.NextDeed=e.Spec.Trait==Trait.Mender?MendTicks+e.Id%MendTicks:e.Spec.Trait==Trait.Matron?BroodTicks:e.Spec.Trait==Trait.Shielded?90:120;
            if(e.ShieldTime>0&&(e.ShieldTime-=FixedDelta)<=0)e.Shield=0;
            switch(e.Spec.Trait) {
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
                var y=Spawn(from.Spec.Brood,at,from.Lane);if(y==null)continue;y.Checkpoint=from.Checkpoint;y.Remaining=from.Remaining;count--;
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
        bool CanHit(Tower t,Enemy e)=>e.Health>0&&(e.Spec.Flying?t.Spec.TargetsAir:t.Spec.TargetsGround)&&V2.Distance(t.Center,e.Position)<=t.Spec.Range;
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
        void Hit(Enemy enemy,Tower tower,bool direct)
        {
            var spec=tower.Spec;float d=enemy.Spec.Flying&&spec.TargetsGround?spec.Damage*Config.MixedAirDamage:spec.Damage;
            if(!direct&&enemy.Spec.Trait==Trait.Hide)d*=HideBlock;
            if(enemy.Shield>0){float held=Math.Min(enemy.Shield,d);enemy.Shield-=held;d-=held;}
            float real=Math.Min(d,Math.Max(0,enemy.Health));tower.Dealt+=real;tower.WaveDealt+=real;if(enemy.Health>0&&enemy.Health<=d)tower.Kills++;
            enemy.Health-=d;
            float slow=enemy.Spec.Trait==Trait.Unslowed?0:enemy.Spec.Boss?spec.SlowFraction*.5f:spec.SlowFraction;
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
