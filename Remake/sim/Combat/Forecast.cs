using System;
using System.Collections.Generic;
namespace FrostMaze.Simulation
{
    /// <summary>
    /// How well the towers standing now would meet a coming wave, road by road. Hold is the damage they can deal while the
    /// wave passes, over the health it brings; Checks (--advice) fits what each value means against simulated matches.
    /// </summary>
    public sealed class Forecast
    {
        /// <summary>A boss walks among its horde, which soaks up a good share of the shots.</summary>
        const float Guard=1.55f;
        /// <summary>Four hordes on foot meet in one corridor and hide behind each other.</summary>
        const float Meeting=1.28f;
        public struct Gun{public V2 At;public TowerSpec Spec;}
        public int Wave;public float[] Hold;public float Boss=99;public int BossLane=-1;
        public int Weakest{get{int k=0;for(int i=1;i<Hold.Length;i++)if(Hold[i]<Hold[k])k=i;return k;}}
        public float Worst=>Math.Min(Hold[Weakest],Boss);
        public static Gun[] Guns(World w){var l=new List<Gun>();foreach(var t in w.Grid.Towers)if(t.Spec.Damage>0)l.Add(new Gun{At=t.Center,Spec=t.Spec});return l.ToArray();}
        static float Crowd(TowerSpec s,WaveSpec v,float gap,float blast)
        {
            // How many creeps one shot really touches depends on how tightly they walk.
            float more=0;if(s.SplashRadius>0)more+=Math.Min(5,1.5f*s.SplashRadius/Math.Max(.18f,gap));if(s.ChainTargets>0)more+=Math.Min(s.ChainTargets,3/Math.Max(.18f,gap));
            return 1+Math.Min(more,v.Count-1)*(v.Trait==Trait.Hide?Math.Min(World.HideBlock,blast):blast)+Math.Min(s.Extra,v.Count-1)*.8f;
        }
        /// <summary>Seconds each gun has a single walker of this wave within reach, slows included.</summary>
        static float[] Dwell(Gun[] guns,List<V2> path,List<float> drag,WaveSpec v,float bite,out float gap)
        {
            var time=new float[guns.Length];float seconds=0,length=0,sight=v.Trait==Trait.Shade?World.ShadeSight:1;
            for(int i=1;i<path.Count;i++) {
                float step=V2.Distance(path[i-1],path[i]);if(step<=0)continue;float slow=0;var p=path[i];
                if(v.Trait!=Trait.Unslowed)for(int g=0;g<guns.Length;g++){var s=guns[g].Spec;if(s.SlowFraction>slow&&(v.Flying?s.TargetsAir:s.TargetsGround)&&V2.Distance(guns[g].At,p)<=s.Range)slow=s.SlowFraction;}
                slow*=bite;if(v.Boss)slow*=.5f;float t=step/v.Speed/Math.Max(World.MinimumPace,(1-slow*.8f)*(1-(drag==null?0:drag[Math.Min(i,drag.Count-1)])));seconds+=t;length+=step;
                for(int g=0;g<guns.Length;g++)if(V2.Distance(guns[g].At,p)<=guns[g].Spec.Range*sight)time[g]+=t;
            }
            // Whoever dives is out of reach part of the way.
            float seen=v.Trait==Trait.Burrower?World.BurrowUp/(float)(World.BurrowUp+World.BurrowUnder):v.Trait==Trait.Digger?.55f:1;if(seen<1)for(int g=0;g<time.Length;g++)time[g]*=seen;
            gap=v.SpawnInterval*length/Math.Max(.1f,seconds);return time;
        }
        /// <summary>The same for a road that may part in two: a gun on one side meets every other walker, and they come twice as far apart.</summary>
        static float[] Dwell(Gun[] guns,LaneReport road,WaveSpec v,float bite,out float gap)
        {
            var time=Dwell(guns,road.Path,road.Drag,v,bite,out gap);if(road.Other==null)return time;
            var second=Dwell(guns,road.Other.Path,road.Other.Drag,v,bite,out float after);for(int g=0;g<time.Length;g++)time[g]=(time[g]+second[g])/2;gap+=after;return time;
        }
        /// <summary>How much more than its health a creep takes to bring down, for the tricks that cost shots.</summary>
        static float Tough(WaveSpec v)=>v.Trait==Trait.Hermit?1.3f:v.Trait==Trait.Chiller?1.35f:v.Trait==Trait.Bomber?1.15f:v.Trait==Trait.Undying?1+World.RiseShare:v.Trait==Trait.Shatterer?1.25f:v.Trait==Trait.Devourer?1.2f:v.Trait==Trait.Surger?1.1f:1;
        /// <summary>What a tower's gifts add against this creep, on average over the creep's life.</summary>
        public static float Edge(TowerSpec s,WaveSpec v)
        {
            float k=1;if(s.Giant>0&&(v.Boss||v.Giant))k*=1+s.Giant;if(s.Cold>0&&v.Trait!=Trait.Unslowed)k*=1+s.Cold*(s.SlowFraction>0?.85f:.5f);
            if(s.Fresh>0)k*=1+s.Fresh*Math.Min(1,s.Damage/Math.Max(1,v.Health));return k*(1+s.Burn*.7f)/(1-(v.Boss?s.Finish/3:s.Finish));
        }
        static float Dps(TowerSpec s,WaveSpec v,float mixed)
        {
            if(v.Flying?!s.TargetsAir:!s.TargetsGround)return 0;float raw=s.Damage*(v.Flying&&s.TargetsGround&&!s.FullAir?mixed:1)*Edge(s,v),d=s.Pierces?raw:World.Pierce(raw,v);
            // Shots spent on the shell count for nothing, so a heavy gun loses the most.
            if(v.Shell>0){float hits=(float)Math.Ceiling(v.Health/d);d=v.Health/(hits+v.Shell/(1f+s.Cracks));return d/s.Interval;}
            return Math.Min(d,v.Health)/s.Interval*(d>=v.Health?1:v.Health/d/(float)Math.Ceiling(v.Health/d));
        }
        internal static List<V2> Flight(LaneSpec lane){var l=new List<V2>{lane.Spawn};var from=lane.Spawn;foreach(var to in lane.FlightRoute){float len=V2.Distance(from,to);for(float f=.25f;f<len;f+=.25f)l.Add(from+(to-from)/len*f);l.Add(to);from=to;}return l;}
        public static Forecast Of(Scenario c,Gun[] guns,LaneReport[] roads,WaveSpec wave,int index,int chiefLane)
        {
            int lanes=roads.Length;var f=new Forecast{Wave=index,Hold=new float[lanes]};var dwell=new float[lanes][];var gaps=new float[lanes];
            for(int l=0;l<lanes;l++)dwell[l]=wave.Flying?Dwell(guns,Flight(c.Lanes[l]),null,wave,c.SlowShare,out gaps[l]):Dwell(guns,roads[l],wave,c.SlowShare,out gaps[l]);
            float need=wave.Health*wave.Count*Tough(wave);if(wave.Escort!=null&&wave.EscortEvery>0)need+=(wave.Escort.Health-wave.Health)*(wave.Count/wave.EscortEvery)+wave.Health*wave.Count*.12f;if(wave.Brood!=null)need+=wave.Brood.Health*wave.Brood.Count*wave.Count;
            float span=wave.SpawnInterval*(wave.Count-1);
            for(int l=0;l<lanes;l++) {
                float whole=0,one=0;
                for(int g=0;g<guns.Length;g++) {
                    float t=dwell[l][g];if(t<=0)continue;float d=Dps(guns[g].Spec,wave,c.MixedAirDamage);if(d<=0)continue;
                    // A gun that watches several roads splits its time between them.
                    float all=0;for(int k=0;k<lanes;k++)if(dwell[k][g]>0)all+=dwell[k][g];float share=t/all;
                    whole+=d*Crowd(guns[g].Spec,wave,gaps[l],c.BlastShare)*(t+span)*share;one+=d*t;
                }
                f.Hold[l]=Math.Min(whole/need,one/wave.Health/Tough(wave))/(wave.Flying||lanes<4?1:Meeting);
            }
            if(wave.Chief!=null&&!wave.Flying||wave.Chief!=null&&roads[chiefLane].Path.Count>1) {
                f.BossLane=chiefLane;var b=wave.Chief;var t=Dwell(guns,roads[chiefLane],b,c.SlowShare,out _);float sum=0;
                for(int g=0;g<guns.Length;g++)sum+=Dps(guns[g].Spec,b,c.MixedAirDamage)*t[g];f.Boss=sum/b.Health/Tough(b)/Guard;
            }
            return f;
        }
    }
}
