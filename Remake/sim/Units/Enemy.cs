namespace FrostMaze.Simulation
{
    public sealed class Enemy
    {
        public int DetourTicks;
        public V2 DetourDirection;
        public float SlowFraction,SlowRemaining;
        // Share of speed lost to the maze itself, 0 on open road.
        public float MazeDrag;
        public int Id, Checkpoint, BlockerId, Lane;
        public V2 Position, Velocity, IntendedDirection;
        // Presentation observes actual melee strikes; these fields do not drive movement or damage.
        public long LastAttackTick=-100;
        public V2 AttackDirection;
        public WaveSpec Spec;
        public float Health, AttackCooldown;
        public bool Blocked, Exited;
        public V2 Destination;
        /// <summary>Road left to the gate, for towers that shoot whoever is furthest along.</summary>
        public float Remaining = float.MaxValue;
        public float Shield, ShieldTime, Haste;
        public int Deeds, NextDeed;
        // When it last used its gift, for the presentation.
        public long LastDeedTick = -1000;
        /// <summary>Health given back by Bogwives. It never passes one full life, so no fight can stall on healing.</summary>
        public float Mended;
        /// <summary>Ticks left of squeezing past others, after three seconds without headway. Where it stood when last measured.</summary>
        public int Slip,Watched; public V2 Anchor;
    }
}
