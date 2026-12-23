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
        public static readonly string[] Creeps={"Gnarl Raiders","Direhounds","Skitterlings","Ramhorn Ogres","Ironmask Veterans","Gargoyles","Gatebreaker Titans","Storm Drakes","Bogwives","Broodsacks","War Drummers"};
        public static readonly string[] Bosses={"Old Gorehorn","Mother Skein","The Rust Warden","Vharokh, the Howl"};
        static readonly Trait[] Traits={Trait.None,Trait.None,Trait.None,Trait.Hide,Trait.Unslowed,Trait.None,Trait.None,Trait.None,Trait.Mender,Trait.Splitter};
        struct Kind{public float Speed,Interval,Damage;public bool Air;}
        static readonly Kind[] Kinds={
            new Kind{Speed=1.9f,Interval=.75f,Damage=12},new Kind{Speed=2.65f,Interval=.5f,Damage=10},new Kind{Speed=2.1f,Interval=.3f,Damage=6},new Kind{Speed=1.55f,Interval=1.1f,Damage=32},
            new Kind{Speed=1.95f,Interval=.7f,Damage=18},new Kind{Speed=2.4f,Interval=.65f,Damage=12,Air=true},new Kind{Speed=1.35f,Interval=3f,Damage=70},new Kind{Speed=2.4f,Interval=.7f,Damage=20,Air=true},
            new Kind{Speed=1.9f,Interval=.75f,Damage=8},new Kind{Speed=1.6f,Interval=.9f,Damage=14}};
        /// <summary>One map's campaign: creep, count per lane, and which creep takes every nth place (or -1). Creep 10 lives on that map alone.</summary>
        sealed class Campaign{public int[,] Horde;public Kind Own;public Trait OwnTrait;public int[] Chiefs;public Trait[] Tricks;
            // The nature of the whole host: what slows, blasts and two-way towers are worth here, the armour it wears on the first and the last wave, how fast it goes, and its shell on the first and the last wave.
            public float Slow=1,Blast=1,Mixed=.5f,Plate,FullPlate,Pace=1,Shell,FullShell;}
        // The host: a bit of everything, on the march to its drums.
        static readonly Campaign IronWaves=new Campaign{Mixed=.35f,Own=new Kind{Speed=1.8f,Interval=0.95f,Damage=12},OwnTrait=Trait.Drummer,Chiefs=new[]{0,1,2,3},Tricks=new[]{Trait.Charger,Trait.Matron,Trait.Shielded,Trait.Howler},
            Horde=new[,]{{0,10,-1,0},{0,14,-1,0},{1,10,-1,0},{2,22,-1,0},{5,8,-1,0},{3,8,-1,0},{0,20,10,5},{1,18,-1,0},{4,14,-1,0},{5,16,-1,0},{9,12,-1,0},{1,24,10,6},{2,38,-1,0},{3,14,8,7},{5,24,-1,0},{4,26,10,6},{6,4,-1,0},{9,20,-1,0},{6,7,10,3},{7,22,-1,0}}};
        // Wolf packs, veterans and giants. Little flies here, and the end comes on foot.
        static readonly Campaign WinterWaves=new Campaign{Slow=.35f,Own=new Kind{Speed=1.7f,Interval=1.1f,Damage=14},OwnTrait=Trait.Chiller,Chiefs=new[]{2,0,1,3},Tricks=new[]{Trait.Shielded,Trait.Charger,Trait.Matron,Trait.Shatterer},
            Horde=new[,]{{1,8,-1,0},{0,12,-1,0},{2,18,-1,0},{1,14,-1,0},{5,8,-1,0},{4,10,-1,0},{0,20,10,5},{3,9,-1,0},{1,24,-1,0},{3,12,-1,0},{10,12,-1,0},{7,8,-1,0},{2,40,-1,0},{6,4,-1,0},{1,30,8,10},{3,18,10,6},{9,16,-1,0},{5,28,-1,0},{4,30,10,7},{6,9,-1,0}}};
        // Swarms, and things that dig.
        static readonly Campaign SunWaves=new Campaign{Slow=2f,Pace=1.6f,Own=new Kind{Speed=2.0f,Interval=0.85f,Damage=12},OwnTrait=Trait.Burrower,Chiefs=new[]{1,0,2,3},Tricks=new[]{Trait.Matron,Trait.Charger,Trait.Undying,Trait.Digger},
            Horde=new[,]{{2,16,-1,0},{0,12,-1,0},{2,26,-1,0},{10,8,-1,0},{3,7,-1,0},{5,12,-1,0},{1,18,-1,0},{9,9,-1,0},{2,40,8,13},{5,18,-1,0},{10,16,-1,0},{4,20,-1,0},{2,44,-1,0},{6,4,-1,0},{9,16,-1,0},{7,12,-1,0},{3,18,8,9},{10,24,-1,0},{2,46,9,8},{7,24,-1,0}}};
        // Shells and armour. Whatever runs comes when the tide is out.
        static readonly Campaign SaltWaves=new Campaign{Blast=.2f,Shell=3,FullShell=10,Own=new Kind{Speed=1.7f,Interval=1.15f,Damage=16},OwnTrait=Trait.Hermit,Chiefs=new[]{0,2,1,3},Tricks=new[]{Trait.Charger,Trait.Shielded,Trait.Matron,Trait.Surger},
            Horde=new[,]{{0,10,-1,0},{2,16,-1,0},{3,6,-1,0},{1,14,-1,0},{10,8,-1,0},{5,12,-1,0},{0,22,8,7},{2,32,-1,0},{4,14,-1,0},{3,14,-1,0},{7,8,-1,0},{10,16,-1,0},{1,30,-1,0},{9,14,-1,0},{5,26,-1,0},{3,18,10,4},{2,44,-1,0},{6,6,-1,0},{7,18,-1,0},{4,34,8,9}}};
        // Wings from the third wave, and shapes hard to see.
        static readonly Campaign GloamWaves=new Campaign{Mixed=.2f,Own=new Kind{Speed=2.1f,Interval=0.7f,Damage=12},OwnTrait=Trait.Shade,Chiefs=new[]{1,2,0,3},Tricks=new[]{Trait.Matron,Trait.Howler,Trait.Charger,Trait.Undying},
            Horde=new[,]{{0,10,-1,0},{1,10,-1,0},{5,6,-1,0},{2,22,-1,0},{0,18,8,6},{10,10,-1,0},{5,14,-1,0},{3,10,-1,0},{1,22,-1,0},{9,12,-1,0},{7,8,-1,0},{10,18,8,9},{4,20,-1,0},{5,28,-1,0},{3,16,-1,0},{5,32,-1,0},{10,26,-1,0},{7,16,-1,0},{9,24,-1,0},{7,24,-1,0}}};
        // A siege: armour early, engines often, powder in between.
        static readonly Campaign KeepWaves=new Campaign{Plate=3,FullPlate=30,Own=new Kind{Speed=1.85f,Interval=0.9f,Damage=10},OwnTrait=Trait.Bomber,Chiefs=new[]{2,1,0,3},Tricks=new[]{Trait.Shielded,Trait.Matron,Trait.Charger,Trait.Devourer},
            Horde=new[,]{{0,12,-1,0},{2,18,-1,0},{4,6,-1,0},{0,20,10,7},{3,8,-1,0},{10,9,-1,0},{5,10,-1,0},{9,8,-1,0},{4,16,-1,0},{6,3,-1,0},{2,36,8,12},{10,18,-1,0},{5,22,-1,0},{9,16,-1,0},{3,18,10,6},{1,28,-1,0},{6,6,-1,0},{4,28,8,9},{7,18,-1,0},{6,9,10,3}}};
        public static readonly Tuning Iron=new Tuning{
            Boss=new[]{3037f,11582f,17200f,30202f},Health=new[]{797f,783f,576f,482f,135f,1438f,859f,500f,807f,73f,989f,1062f,612f,1526f,249f,1602f,9506f,1002f,7877f,416f},
            Ground=new[]{0.688f,0.945f,1.454f,1.251f,2.931f,0.449f,1.055f,0.831f},Air=new[]{0.746f,0.694f,1.717f,1.061f,2.529f,0.482f,2.231f,0.874f},Climb=new[]{0.307f,0.294f,0.029f,0.015f,-0.3f,0.307f,0.17f,0.35f}};
        public static readonly Tuning Winter=new Tuning{
            Boss=new[]{4324f,10090f,63813f,133894f},Health=new[]{127f,426f,175f,166f,180f,1197f,932f,2140f,1370f,1308f,1321f,808f,3206f,21100f,3491f,2496f,2705f,800f,6481f,9966f},
            Ground=new[]{0.766f,1.115f,1.172f,1.062f},Air=new[]{0.964f,0.891f,0.875f,0.851f},Climb=new[]{0.412f,-0.004f,0.082f,-0.047f}};
        public static readonly Tuning Sun=new Tuning{
            Boss=new[]{8640f,20743f,40107f,57477f},Health=new[]{361f,557f,422f,408f,773f,268f,947f,701f,556f,376f,1785f,1979f,2170f,10270f,1989f,899f,2646f,2405f,1739f,682f},
            Ground=new[]{1.387f,0.595f,0.943f,1.266f},Air=new[]{0.958f,0.909f,1.127f,1.02f},Climb=new[]{-0.097f,0.5f,0.288f,-0.244f}};
        public static readonly Tuning Salt=new Tuning{
            Boss=new[]{4147f,13578f,24209f,49825f},Health=new[]{664f,534f,1836f,405f,695f,245f,643f,698f,863f,1124f,581f,1192f,671f,966f,510f,2187f,1017f,6909f,771f,1260f},
            Ground=new[]{0.953f,1.117f,1.11f,1.018f},Air=new[]{1.08f,0.833f,1.509f,1.52f},Climb=new[]{0.404f,-0.157f,0.102f,0.265f}};
        public static readonly Tuning Gloam=new Tuning{
            Boss=new[]{6692f,9119f,16107f,60998f},Health=new[]{530f,322f,341f,1406f,378f,513f,291f,4593f,488f,1100f,650f,1556f,2322f,743f,3215f,874f,2665f,1231f,3465f,1304f},
            Ground=new[]{1.391f,0.929f,0.734f,1.419f},Air=new[]{1.406f,0.99f,0.961f,1.225f},Climb=new[]{-0.016f,0.154f,0.276f,0.181f}};
        public static readonly Tuning Keep=new Tuning{
            Boss=new[]{5462f,14733f,21714f,40240f},Health=new[]{1188f,1222f,3268f,1589f,2093f,1910f,365f,3070f,2710f,17730f,980f,1894f,546f,3892f,4420f,3816f,14383f,2484f,1112f,23849f},
            Ground=new[]{0.612f,0.869f,1.5f,1.462f},Air=new[]{1.123f,1.003f,1.816f,1.148f},Climb=new[]{0.466f,0.155f,0.029f,-0.05f}};
        static Campaign Of(string theme)=>theme=="iron"?IronWaves:theme=="sun"?SunWaves:theme=="salt"?SaltWaves:theme=="gloam"?GloamWaves:theme=="keep"?KeepWaves:WinterWaves;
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
            var t=tuning??For(c.Theme);c.FreeRevision=true;c.DirectRoads();c.RelaxedHealth=t.Relaxed;c.HardHealth=t.Hard;var plan=Of(c.Theme);
            for(int i=0;i<20;i++) {
                var old=c.Waves[i];int kind=plan.Horde[i,0],count=plan.Horde[i,1],mate=plan.Horde[i,2];
                // A wave's purse stays what the reference economy pays, however many heads carry it.
                int bounty=Math.Max(1,(int)Math.Round(old.KillGold*(double)old.Count/count));
                WaveSpec Creep(int which,float health,int gold){var q=which<10?Kinds[which]:plan.Own;return new WaveSpec{Name=Creeps[which],Trait=which<10?Traits[which]:plan.OwnTrait,Health=(float)Math.Round(health),Speed=q.Air?q.Speed:q.Speed*plan.Pace,Shell=q.Air?0:(int)Math.Round((plan.Shell+(plan.FullShell-plan.Shell)*i/19)*(which==2?.5f:which==6?2:1)),SpawnInterval=q.Interval*.8f,Damage=q.Damage,Flying=q.Air,Giant=which==6,Armour=q.Air?0:(float)Math.Round((plan.Plate+(plan.FullPlate-plan.Plate)*i/19)*(which==2?.5f:1)),KillGold=gold,Count=1};}
                float hp=t.Health[i];var v=Creep(kind,hp,bounty);v.Count=count;v.ClearGold=old.ClearGold;v.WoodReward=old.WoodReward;
                if(kind==9){v.Brood=Creep(2,hp*.28f,0);v.Brood.Count=3;}
                // Company is as tough as the wave it walks in, whatever the wave is made of; next to a swarm or a giant it is measured against the middle.
                if(mate>=0){v.Escort=Creep(mate,hp*(mate==8?1.15f:kind==6?.35f:kind==2?1.8f:1),bounty);v.EscortEvery=plan.Horde[i,3];if(mate==9){v.Escort.Brood=Creep(2,hp*.5f,0);v.Escort.Brood.Count=3;}}
                if(i%5==4) {
                    int b=i/5,who=plan.Chiefs[b];var chief=v.Chief=new WaveSpec{Name=Bosses[who],Trait=plan.Tricks[b],Count=1,Health=t.Boss[b],Speed=new[]{1.45f,1.3f,1.2f,1.05f}[who],Armour=(float)Math.Round(plan.Plate+(plan.FullPlate-plan.Plate)*i/19),Damage=60+20*b,Toll=10,KillGold=Math.Max(20,old.ClearGold/2)};
                    if(chief.Trait==Trait.Matron){chief.Brood=Creep(2,t.Boss[b]*.012f,0);chief.Brood.Count=3;}
                    if(chief.Trait==Trait.Shatterer){chief.Brood=Creep(6,t.Boss[b]*.12f,0);chief.Brood.Count=3;chief.Brood.Toll=3;}
                }
                c.Waves[i]=v;
            }
            // Flyers come in frail swarms, where one heavy shot is mostly wasted: every dedicated anti-air tower fires fast and light.
            foreach(var d in c.Catalog)if(d.Spec.TargetsAir&&!d.Spec.TargetsGround)d.Spec.Interval=Math.Min(d.Spec.Interval,.5f);
            c.UpgradeDamage=2.15f;c.MixedAirDamage=plan.Mixed;c.SlowShare=plan.Slow;c.BlastShare=plan.Blast;Price(c,t.Climb);
            for(int f=0;f<c.Factions.Length;f++)foreach(int d in c.Factions[f].Designs){var s=c.Catalog[d].Spec;s.Damage=(float)Math.Round(s.Damage*(s.TargetsGround?t.Ground[f]:t.Air[f]),1);}
            return c;
        }
    }
}
