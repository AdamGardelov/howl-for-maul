using System;
namespace FrostMaze.Simulation
{
    /// <summary>
    /// The remake's campaign on top of the reference maps: direct roads, free revision between waves, a more varied
    /// horde, and tower damage and creep health fitted by simulated play (Remake/checks, --tune).
    /// </summary>
    public static class RemakeRules
    {
        public sealed class Tuning
        {
            public float[] Health;      // per wave, on Normal
            public float[] Ground,Air;  // per element: damage of ordinary towers, and of air-only towers
            public float[] Climb;       // per element: how much better value its costly towers are than its first
            public float[] Boss={6000,14000,30000,60000};  // health of the four bosses, on Normal
            public float Relaxed=.55f,Hard=1.15f;
        }
        public static readonly string[] Creeps={"Gnarl Raiders","Direhounds","Skitterlings","Ramhorn Ogres","Ironmask Veterans","Gargoyles","Gatebreaker Titans","Storm Drakes","Bogwives","Broodsacks"};
        public static readonly string[] Bosses={"Old Gorehorn","Mother Skein","The Rust Warden","Vharokh, the Howl"};
        static readonly Trait[] Traits={Trait.None,Trait.None,Trait.None,Trait.Hide,Trait.Unslowed,Trait.None,Trait.None,Trait.None,Trait.Mender,Trait.Splitter};
        struct Kind{public float Speed,Interval,Damage;public bool Air;}
        static readonly Kind[] Kinds={
            new Kind{Speed=1.9f,Interval=.75f,Damage=12},new Kind{Speed=2.65f,Interval=.5f,Damage=10},new Kind{Speed=2.1f,Interval=.3f,Damage=6},new Kind{Speed=1.55f,Interval=1.1f,Damage=32},
            new Kind{Speed=1.95f,Interval=.7f,Damage=18},new Kind{Speed=2.4f,Interval=.65f,Damage=12,Air=true},new Kind{Speed=1.35f,Interval=3f,Damage=70},new Kind{Speed=2.4f,Interval=.7f,Damage=20,Air=true},
            new Kind{Speed=1.9f,Interval=.75f,Damage=8},new Kind{Speed=1.6f,Interval=.9f,Damage=14}};
        // creep, count per lane
        static readonly int[,] Horde={{0,10},{0,14},{1,10},{2,22},{5,8},{3,8},{0,22},{1,18},{4,14},{5,16},{9,12},{1,26},{2,38},{3,14},{5,24},{4,26},{6,4},{9,20},{6,7},{7,22}};
        // Waves that bring a Bogwife along as every nth creep.
        static readonly int[] Wives={0,0,0,0,0,0,7,0,0,0,0,0,9,0,0,8,0,0,0,0};
        public static readonly Tuning Iron=new Tuning{
            Boss=new[]{2600f,7998f,14252f,12000f},Health=new[]{667f,678f,268f,298f,130f,1247f,659f,490f,901f,134f,1136f,998f,660f,1704f,316f,1517f,9429f,1220f,4944f,519f},
            Ground=new[]{0.747f,0.911f,1.026f,0.992f,3.356f,0.683f,0.956f,0.902f},Air=new[]{0.757f,0.643f,1.416f,0.949f,2.781f,0.585f,1.708f,1.237f},Climb=new[]{0.291f,0.234f,0.132f,-0.012f,-0.3f,0.19f,0.172f,0.362f}};
        public static readonly Tuning Winter=new Tuning{
            Boss=new[]{3670f,14283f,28000f,19000f},Health=new[]{117f,213f,157f,172f,166f,1508f,819f,307f,951f,194f,2385f,2087f,835f,2697f,579f,4045f,33539f,1811f,10721f,990f},
            Ground=new[]{0.822f,1.012f,1.241f,1.03f},Air=new[]{1.016f,0.769f,0.891f,0.92f},Climb=new[]{0.396f,0.006f,0.104f,-0.064f}};
        public static readonly Tuning Sun=new Tuning{
            Boss=new[]{3969f,12900f,28271f,78615f},Health=new[]{698f,688f,433f,321f,225f,1622f,962f,665f,910f,320f,2981f,2649f,1106f,3180f,512f,2729f,30288f,3249f,14566f,825f},
            Ground=new[]{0.942f,0.86f,0.96f,1.268f},Air=new[]{0.875f,1.208f,1.033f,0.919f},Climb=new[]{0.113f,0.28f,0.186f,-0.052f}};
        public static readonly Tuning Salt=new Tuning{
            Boss=new[]{3000f,9600f,19500f,34000f},Health=new[]{860f,860f,470f,460f,231f,1560f,1010f,500f,1080f,270f,2380f,2006f,1090f,2850f,490f,2350f,20000f,2000f,11500f,800f},
            Ground=new[]{1.06f,1.10f,1.02f,1.01f},Air=new[]{1.68f,1.48f,.92f,.90f},Climb=new[]{.242f,.285f,0f,.085f}};
        public static readonly Tuning Gloam=new Tuning{
            Boss=new[]{5400f,22000f,29500f,66000f},Health=new[]{940f,1040f,770f,690f,200f,3500f,2080f,880f,2180f,295f,5000f,3420f,1410f,4950f,650f,5450f,37500f,3750f,12700f,980f},
            Ground=new[]{1.14f,0.87f,0.95f,1.43f},Air=new[]{1.19f,0.93f,1f,1.48f},Climb=new[]{0.15f,0.14f,0.16f,0.145f}};
        public static readonly Tuning Keep=new Tuning{
            Boss=new[]{5000f,14700f,25500f,47000f},Health=new[]{963f,1089f,541f,538f,270f,2449f,1357f,631f,1486f,293f,3080f,2360f,960f,3480f,607f,2985f,30939f,1712f,14715f,1006f},
            Ground=new[]{1.330f,0.820f,1.132f,0.945f},Air=new[]{1.590f,0.980f,1.358f,1.110f},Climb=new[]{.15f,.15f,.15f,.15f}};
        public static Tuning For(string theme)=>theme=="iron"?Iron:theme=="sun"?Sun:theme=="salt"?Salt:theme=="gloam"?Gloam:theme=="keep"?Keep:Winter;
        /// <summary>
        /// What a coin buys. In the reference game a field of level-one starters beats everything else; here each step up
        /// the roster pays slightly more damage per coin, and levels keep pace, so good maze spots deserve good towers.
        /// </summary>
        static void Price(Scenario c,float[] climb)
        {
            for(int f=0;f<c.Factions.Length;f++) {var roster=c.Factions[f];
                var first=c.Catalog[roster.Designs[0]];float worth=Value(first.Spec)/first.Cost;
                foreach(int d in roster.Designs) {
                    var t=c.Catalog[d];if(t.Spec.Damage<=0||t==first)continue;
                    float want=worth*(float)Math.Pow(t.Cost/(float)first.Cost,climb==null?.13f:climb[f]);
                    if(t.Spec.SlowFraction>0)want*=.72f;if(t.Spec.TargetsAir!=t.Spec.TargetsGround)want*=t.Spec.TargetsAir?1.35f:1.1f;if(t.Requires!=null&&t.Requires.Length>0)want*=1.35f;
                    t.Spec.Damage*=want*t.Cost/Value(t.Spec);
                }
            }
        }
        static float Value(TowerSpec s)=>s.Damage/s.Interval*(1+.65f*s.SplashRadius)*(1+.4f*s.ChainTargets)*(float)Math.Pow(s.Range/4,.8);
        public static Scenario Apply(Scenario c,Tuning tuning=null)
        {
            var t=tuning??For(c.Theme);c.FreeRevision=true;c.DirectRoads();c.RelaxedHealth=t.Relaxed;c.HardHealth=t.Hard;
            for(int i=0;i<20;i++) {
                var old=c.Waves[i];int kind=Horde[i,0],count=Horde[i,1];var k=Kinds[kind];
                // A wave's purse stays what the reference economy pays, however many heads carry it.
                int bounty=Math.Max(1,(int)Math.Round(old.KillGold*(double)old.Count/count));
WaveSpec Creep(int which,float health,int gold){var q=Kinds[which];return new WaveSpec{Name=Creeps[which],Trait=Traits[which],Health=(float)Math.Round(health),Speed=q.Speed,SpawnInterval=q.Interval*.8f,Damage=q.Damage,Flying=q.Air,KillGold=gold,Count=1};}
                float hp=t.Health[i];var v=Creep(kind,hp,bounty);v.Count=count;v.ClearGold=old.ClearGold;v.WoodReward=old.WoodReward;
                if(kind==9){v.Brood=Creep(2,hp*.28f,0);v.Brood.Count=3;}
                if(Wives[i]>0){v.Escort=Creep(8,hp*1.15f,bounty);v.EscortEvery=Wives[i];}
                if(i%5==4) {
                    int b=i/5;var chief=v.Chief=new WaveSpec{Name=Bosses[b],Trait=Trait.Charger+b,Count=1,Health=t.Boss[b],Speed=new[]{1.45f,1.3f,1.2f,1.05f}[b],Damage=60+20*b,Toll=10,KillGold=Math.Max(20,old.ClearGold/2)};
                    if(chief.Trait==Trait.Matron){chief.Brood=Creep(2,t.Boss[b]*.012f,0);chief.Brood.Count=3;}
                }
                c.Waves[i]=v;
            }
            // Flyers come in frail swarms, where one heavy shot is mostly wasted: every dedicated anti-air tower fires fast and light.
            foreach(var d in c.Catalog)if(d.Spec.TargetsAir&&!d.Spec.TargetsGround)d.Spec.Interval=Math.Min(d.Spec.Interval,.5f);
            c.UpgradeDamage=2.15f;c.MixedAirDamage=.5f;Price(c,t.Climb);
            for(int f=0;f<c.Factions.Length;f++)foreach(int d in c.Factions[f].Designs){var s=c.Catalog[d].Spec;s.Damage=(float)Math.Round(s.Damage*(s.TargetsGround?t.Ground[f]:t.Air[f]),1);}
            return c;
        }
    }
}
