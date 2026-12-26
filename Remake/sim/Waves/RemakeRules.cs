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
            public float Relaxed=.55f,Hard=1.25f;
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
        public static readonly Tuning Iron=new Tuning{Hard=1.2f,
            Boss=new[]{3067f,15550f,22246f,46457f},Health=new[]{838f,822f,538f,405f,134f,1574f,967f,597f,922f,54f,1347f,1376f,801f,1821f,315f,2182f,12950f,1332f,10731f,567f},
            Ground=new[]{0.813f,0.983f,1.473f,1.119f,2.776f,0.404f,1.105f,0.835f},Air=new[]{0.881f,0.723f,1.739f,0.949f,2.395f,0.435f,2.338f,0.877f},Climb=new[]{0.307f,0.294f,0.029f,0.015f,-0.3f,0.307f,0.17f,0.35f}};
        public static readonly Tuning Winter=new Tuning{
            Boss=new[]{4138f,11608f,75946f,139040f},Health=new[]{114f,248f,148f,136f,160f,1233f,1002f,2648f,1783f,1325f,1800f,1157f,4072f,25749f,4755f,3486f,3874f,1146f,8232f,11564f},
            Ground=new[]{0.803f,1.324f,1.053f,0.951f},Air=new[]{1.009f,1.058f,0.786f,0.761f},Climb=new[]{0.412f,-0.004f,0.082f,-0.047f}};
        public static readonly Tuning Sun=new Tuning{Hard=1.17f,
            Boss=new[]{9900f,24782f,54211f,82635f},Health=new[]{330f,559f,348f,430f,530f,225f,1003f,728f,626f,491f,2331f,2385f,2616f,13411f,2598f,1174f,3455f,3140f,2272f,891f},
            Ground=new[]{1.292f,0.685f,0.972f,1.144f},Air=new[]{0.893f,1.047f,1.162f,0.922f},Climb=new[]{-0.097f,0.5f,0.288f,-0.244f}};
        public static readonly Tuning Salt=new Tuning{
            Boss=new[]{3975f,14578f,33292f,68520f},Health=new[]{717f,521f,2077f,468f,661f,255f,713f,852f,1053f,1372f,709f,1423f,819f,1179f,609f,2669f,1241f,8246f,941f,1538f},
            Ground=new[]{0.969f,1.25f,1.045f,0.95f},Air=new[]{1.098f,0.932f,1.421f,1.418f},Climb=new[]{0.404f,-0.157f,0.102f,0.265f}};
        public static readonly Tuning Gloam=new Tuning{
            Boss=new[]{6875f,11763f,16608f,63572f},Health=new[]{530f,322f,341f,1484f,389f,470f,341f,4826f,596f,1342f,776f,1745f,2620f,907f,3923f,1067f,3252f,1502f,4228f,1591f},
            Ground=new[]{1.139f,1.081f,0.756f,1.446f},Air=new[]{1.151f,1.152f,0.99f,1.249f},Climb=new[]{-0.016f,0.154f,0.276f,0.181f}};
        public static readonly Tuning Keep=new Tuning{
            Boss=new[]{4948f,16567f,28819f,44818f},Health=new[]{986f,1222f,3063f,1615f,2093f,1955f,497f,3333f,3119f,17481f,1273f,2281f,629f,4806f,5671f,4723f,14849f,2387f,1514f,28750f},
            Ground=new[]{0.65f,0.909f,1.303f,1.513f},Air=new[]{1.194f,1.05f,1.578f,1.188f},Climb=new[]{0.466f,0.155f,0.029f,-0.05f}};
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
            var t=tuning??For(c.Theme);c.FreeRevision=c.Paths=c.Boons=true;c.DirectRoads();c.RelaxedHealth=t.Relaxed;c.HardHealth=t.Hard;c.CrewHealth=new[]{1f,1f,.92f,.85f};var plan=Of(c.Theme);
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
