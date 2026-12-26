namespace FrostMaze.Simulation
{
    public sealed class Enemy
    {
        public int DetourTicks;
        public V2 DetourDirection;
        public float SlowFraction,SlowRemaining;
        /// <summary>Health lost per second to fire, for how long, and to which tower.</summary>
        public float Burning,BurnTime;public int BurnBy;
        // Share of speed lost to the maze itself, 0 on open road.
        public float MazeDrag;
        public int Id, Checkpoint, BlockerId, Lane;
        /// <summary>Which half of the map it takes when the roads through both are equally long: -1 left, 1 right, 0 whichever.</summary>
        public int Lean;
        public V2 Position, Velocity, IntendedDirection;
        // Presentation observes actual melee strikes; these fields do not drive movement or damage.
        public long LastAttackTick=-100;
        public V2 AttackDirection;
        public WaveSpec Spec;
        public float Health, AttackCooldown;
        public bool Blocked, Exited;
        /// <summary>Swallowed whole by a crocodile.</summary>
        public bool Eaten;
        public V2 Destination;
        /// <summary>Road left to the gate, for towers that shoot whoever is furthest along.</summary>
        public float Remaining = float.MaxValue;
        public float Shield, ShieldTime, Haste;
        /// <summary>Direct hits left before the shell gives.</summary>
        public int Shell;
        public int Deeds, NextDeed;
        /// <summary>Ticks left out of every tower's sight, lying still, withdrawn into its shell, and marching to a drum.</summary>
        public int Under, Down, Tucked, Drummed;
        // When it last used its gift, for the presentation.
        public long LastDeedTick = -1000;
        /// <summary>Health given back by Bogwives. It never passes one full life, so no fight can stall on healing.</summary>
        public float Mended;
        /// <summary>Ticks left of squeezing past others, after three seconds without headway. Where it stood when last measured.</summary>
        public int Slip,Watched; public V2 Anchor;
    }
}
