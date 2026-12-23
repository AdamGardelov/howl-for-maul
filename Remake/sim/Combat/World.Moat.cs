using System;
namespace FrostMaze.Simulation
{
    /// <summary>One crocodile in the moat. It never leaves its place, and it cannot be hurt.</summary>
    public sealed class Croc
    {
        public V2 At,Prey;
        /// <summary>Ticks until it is hungry again.</summary>
        public int Rest;
        public long LastBite=-1;
        public int Victim,Bites,Eaten;
        public bool Swallowed;
    }
    public sealed partial class World
    {
        public const float CrocReach=3.4f,CrocShare=.5f,CrocGiantShare=.08f,CrocBossShare=.03f;
        public const int CrocRest=240;
        public readonly Croc[] Crocs;
        /// <summary>
        /// A hungry crocodile takes the nearest walker within reach: half the creep's full life, or all of it when less is left.
        /// Then it rests. Giants and bosses only lose a small piece. Flyers pass over.
        /// </summary>
        void StepMoat()
        {
            foreach(var c in Crocs) {
                if(!WaveActive){c.Rest=0;continue;}
                if(c.Rest>0){c.Rest--;continue;}
                Enemy prey=null;float near=CrocReach;
                foreach(var e in Enemies){if(!Exposed(e)||e.Spec.Flying)continue;float d=V2.Distance(e.Position,c.At);if(d<near||prey==null&&d<=near){prey=e;near=d;}}
                if(prey==null)continue;
                prey.Health-=prey.Spec.Health*(prey.Spec.Boss?CrocBossShare:prey.Spec.Giant?CrocGiantShare:CrocShare);
                c.Rest=CrocRest;c.LastBite=Tick;c.Prey=prey.Position;c.Victim=prey.Id;c.Bites++;c.Swallowed=prey.Health<=0;if(c.Swallowed){c.Eaten++;prey.Eaten=true;}
            }
        }
    }
}
