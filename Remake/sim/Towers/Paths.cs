using System;
namespace FrostMaze.Simulation
{
    /// <summary>
    /// The last upgrade is a choice of two. What a tower may become follows from what it does, so every order has its own set:
    /// one path answers crowds, the other answers a few hard targets, and neither is right for every wave.
    /// </summary>
    public sealed class TowerPath
    {
        public readonly string Name,Text;public readonly Action<TowerSpec> Fit;
        TowerPath(string name,string text,Action<TowerSpec> fit){Name=name;Text=text;Fit=fit;}
        public const float BannerDamage=.12f,LookoutRange=.5f;
        static readonly TowerPath[]
            Walls={new TowerPath("War Banner","Towers touching it hit 12% harder.",s=>{}),new TowerPath("Lookout","Towers touching it reach half a step further.",s=>{})},
            Slows={new TowerPath("Iron Grip","Slows harder and longer, and catches two more creeps near the first.",s=>{s.SlowFraction=Math.Min(.6f,s.SlowFraction*1.3f);s.SlowDuration+=1;s.ChainTargets+=2;}),
                new TowerPath("No Mercy","Hits creeps that are already slowed 80% harder.",s=>s.Cold+=.8f)},
            Skies={new TowerPath("Flock","Shoots three flyers at once, each a little weaker.",s=>{s.Extra+=2;s.Damage*=.8f;}),
                new TowerPath("Skybreaker","Reaches a full step further and hits almost twice as hard.",s=>{s.Damage*=1.8f;s.Range+=1;})},
            Blasts={new TowerPath("Giantbreaker","One heavy blow and no blast. Bosses and giants take 40% more.",s=>{s.SplashRadius=0;s.Damage*=1.9f;s.Giant+=.4f;}),
                new TowerPath("Firestorm","A wider blast that sets everything in it on fire.",s=>{s.SplashRadius*=1.35f;s.Burn+=.5f;})},
            Chains={new TowerPath("Long Fork","Jumps on to three more creeps.",s=>s.ChainTargets+=3),
                new TowerPath("Thunderhead","No more jumps, but twice the bite, and half as much again on unhurt creeps.",s=>{s.ChainTargets=0;s.Damage*=2;s.Fresh+=.5f;})},
            Guns={new TowerPath("Twin Shot","Shoots at two creeps at once.",s=>{s.Extra+=1;s.Damage*=.9f;}),
                new TowerPath("Long Eye","Reaches a full step further, hits a third harder and ignores armour.",s=>{s.Range+=1;s.Damage*=1.35f;s.Pierces=true;})};
        /// <summary>The two paths open to a tower built from this design.</summary>
        public static TowerPath[] For(TowerSpec s)=>s.Damage<=0?Walls:s.TargetsAir&&!s.TargetsGround?Skies:s.SlowFraction>0?Slows:s.SplashRadius>0?Blasts:s.ChainTargets>0?Chains:Guns;
    }
}
