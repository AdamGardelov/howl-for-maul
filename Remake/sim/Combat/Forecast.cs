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
        static float Crowd(TowerSpec s,WaveSpec v,float gap)
        {
            // How many creeps one shot really touches depends on how tightly they walk.
            float more=0;if(s.SplashRadius>0)more+=Math.Min(5,1.5f*s.SplashRadius/Math.Max(.18f,gap));if(s.ChainTargets>0)more+=Math.Min(s.ChainTargets,3/Math.Max(.18f,gap));
            return 1+Math.Min(more,v.Count-1)*(v.Trait==Trait.Hide?World.HideBlock:1);
        }
        /// <summary>Seconds each gun has a single walker of this wave within reach, slows included.</summary>
        static float[] Dwell(Gun[] guns,List<V2> path,List<float> drag,WaveSpec v,out float gap)
        {
            var time=new float[guns.Length];float seconds=0,length=0;
            for(int i=1;i<path.Count;i++) {
                float step=V2.Distance(path[i-1],path[i]);if(step<=0)continue;float slow=0;var p=path[i];
                if(v.Trait!=Trait.Unslowed)for(int g=0;g<guns.Length;g++){var s=guns[g].Spec;if(s.SlowFraction>slow&&(v.Flying?s.TargetsAir:s.TargetsGround)&&V2.Distance(guns[g].At,p)<=s.Range)slow=s.SlowFraction;}
                if(v.Boss)slow*=.5f;float t=step/v.Speed/Math.Max(World.MinimumPace,(1-slow*.8f)*(1-(drag==null?0:drag[Math.Min(i,drag.Count-1)])));seconds+=t;length+=step;
                for(int g=0;g<guns.Length;g++)if(V2.Distance(guns[g].At,p)<=guns[g].Spec.Range)time[g]+=t;
            }
            gap=v.SpawnInterval*length/Math.Max(.1f,seconds);return time;
        }
        static float Dps(TowerSpec s,WaveSpec v,float mixed)
        {
            if(v.Flying?!s.TargetsAir:!s.TargetsGround)return 0;float d=s.Damage*(v.Flying&&s.TargetsGround?mixed:1);
            return Math.Min(d,v.Health)/s.Interval*(d>=v.Health?1:v.Health/d/(float)Math.Ceiling(v.Health/d));
        }
        internal static List<V2> Flight(LaneSpec lane){var l=new List<V2>{lane.Spawn};var from=lane.Spawn;foreach(var to in lane.FlightRoute){float len=V2.Distance(from,to);for(float f=.25f;f<len;f+=.25f)l.Add(from+(to-from)/len*f);l.Add(to);from=to;}return l;}
        public static Forecast Of(Scenario c,Gun[] guns,LaneReport[] roads,WaveSpec wave,int index,int chiefLane)
        {
            int lanes=roads.Length;var f=new Forecast{Wave=index,Hold=new float[lanes]};var dwell=new float[lanes][];var gaps=new float[lanes];
            for(int l=0;l<lanes;l++)dwell[l]=wave.Flying?Dwell(guns,Flight(c.Lanes[l]),null,wave,out gaps[l]):Dwell(guns,roads[l].Path,roads[l].Drag,wave,out gaps[l]);
            float need=wave.Health*wave.Count;if(wave.Escort!=null&&wave.EscortEvery>0)need+=(wave.Escort.Health-wave.Health)*(wave.Count/wave.EscortEvery)+wave.Health*wave.Count*.12f;if(wave.Brood!=null)need+=wave.Brood.Health*wave.Brood.Count*wave.Count;
            float span=wave.SpawnInterval*(wave.Count-1);
            for(int l=0;l<lanes;l++) {
                float whole=0,one=0;
                for(int g=0;g<guns.Length;g++) {
                    float t=dwell[l][g];if(t<=0)continue;float d=Dps(guns[g].Spec,wave,c.MixedAirDamage);if(d<=0)continue;
                    // A gun that watches several roads splits its time between them.
                    float all=0;for(int k=0;k<lanes;k++)if(dwell[k][g]>0)all+=dwell[k][g];float share=t/all;
                    whole+=d*Crowd(guns[g].Spec,wave,gaps[l])*(t+span)*share;one+=d*t;
                }
                f.Hold[l]=Math.Min(whole/need,one/wave.Health)/(wave.Flying||lanes<4?1:Meeting);
            }
            if(wave.Chief!=null&&!wave.Flying||wave.Chief!=null&&roads[chiefLane].Path.Count>1) {
                f.BossLane=chiefLane;var b=wave.Chief;var t=Dwell(guns,roads[chiefLane].Path,roads[chiefLane].Drag,b,out _);float sum=0;
                for(int g=0;g<guns.Length;g++)sum+=Dps(guns[g].Spec,b,c.MixedAirDamage)*t[g];f.Boss=sum/b.Health/Guard;
            }
            return f;
        }
    }
}
