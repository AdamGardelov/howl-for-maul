using System;
namespace FrostMaze.Simulation
{
    [Serializable]
    public class TowerSpec
    {
        public int Width = 1, Height = 1;
        public float Fill = 0.86f, Health = 100, Damage = 8, Interval = 0.65f, Range = 3.6f;
        public float SplashRadius, SlowFraction, SlowDuration;
        public int ChainTargets;
        /// <summary>Added damage against bosses and giants, against unhurt creeps and against slowed ones.</summary>
        public float Giant, Fresh, Cold;
        /// <summary>Share of health under which a creep it hits falls at once, and share of a hit that burns on over three seconds.</summary>
        public float Finish, Burn;
        /// <summary>Further creeps shot at with every shot, and further layers taken off a shell.</summary>
        public int Extra, Cracks;
        /// <summary>Ignores armour, and does full damage to flyers although it also shoots at the ground.</summary>
        public bool Pierces, FullAir;
        public TowerSpec Copy() => (TowerSpec)MemberwiseClone();
        public bool TargetsGround = true, TargetsAir = true;
    }
    [Serializable] public sealed class TowerDesign
    {
        public string Name, Description;
        public int Cost, Refund, VisualStyle, WoodCost;
        public int[] Requires=new int[0];
        public TowerSpec Spec;
    }
    public sealed class ShotEvent
    {
        public long Serial;
        public int Design=-1;
        public V2 From, To;
        public float Splash;
        public bool Flying, Chained, FromFlying;
    }
    /// <summary>Whom a tower shoots first among everything in its reach.</summary>
    public enum Aim { First, Strongest, Weakest, Nearest, Flyers }
    public sealed class Tower
    {
        /// <summary>Stands on a rock ledge: reaches further, blocks nobody.</summary>
        public bool High;
        /// <summary>Stands beside glowing flowers: fires faster.</summary>
        public bool Fed;
        public int Id, Design, Level=1;
        /// <summary>Which of its two paths a level three tower took, 1 or 2. Zero until then.</summary>
        public int Path;
        // Wave after which this was placed; fresh towers refund in full.
        public int PlacedAfter=-2, Paid;
        public float CellX, CellY;
        public string Name="Bolt Spire";
        public TowerSpec Spec;
        public float Health, Cooldown;
        public int LastTarget;
        public Aim Aim;
        /// <summary>Damage and kills over its lifetime, and in the latest wave.</summary>
        public float Dealt, WaveDealt; public int Kills;
        /// <summary>Seconds it stays silent after a boss's howl.</summary>
        public float Stunned;
        /// <summary>Seconds it stays frosted, firing at half pace.</summary>
        public float Chilled;
        public V2 Center => new V2(CellX + Spec.Width * 0.5f, CellY + Spec.Height * 0.5f);
        public V2 Half => new V2(Spec.Width * 0.5f - (1 - Spec.Fill) * 0.5f, Spec.Height * 0.5f - (1 - Spec.Fill) * 0.5f);
    }
}
