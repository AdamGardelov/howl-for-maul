using System;
namespace FrostMaze.Simulation
{
    [Serializable] public sealed class LaneSpec
    {
        public V2 Spawn;
        public V2[] GroundRoute, FlightRoute;
    }
    /// <summary>
    /// Keeps a loop one-way. A creep on its way to Goal never crosses the line from A to B, so a wall across the road
    /// closes it instead of turning everyone round to walk the loop backwards.
    /// </summary>
    [Serializable] public sealed class Fence
    {
        public V2 Goal,A,B;
        public bool Cuts(V2 p,V2 q)
        {
            float Side(V2 a,V2 b,V2 c)=>(b.X-a.X)*(c.Y-a.Y)-(b.Y-a.Y)*(c.X-a.X);
            return Side(A,B,p)>0!=Side(A,B,q)>0&&Side(p,q,A)>0!=Side(p,q,B)>0;
        }
    }
    [Serializable] public sealed class TerrainBlock
    {
        public float X,Y,Width,Height;
        public string Kind="#";
        public V2 Center => new V2(X+Width*.5f,Y+Height*.5f);
        public V2 Half => new V2(Width*.5f,Height*.5f);
    }
    public enum Difficulty { Relaxed, Normal, Hard }
    public sealed class MatchOptions
    {
        public int[] Factions={0,0,0,0};
        public int PlayerCount=1;
        public bool UseSelectedSoloStart;
        // False is reserved for historical balance/replay diagnostics, never offered in normal setup.
        public bool AutomaticWaves=true;
        public Difficulty Difficulty=Difficulty.Normal;
        public int[] StartingPositions={0,1,2,3};
        public void Validate(int startCount=4)
        {
            if(PlayerCount<1||PlayerCount>4||!Enum.IsDefined(typeof(Difficulty),Difficulty)) throw new ArgumentException("Invalid match settings.");
            if(Factions==null||Factions.Length<PlayerCount)throw new ArgumentException("Missing faction selections.");
            if(StartingPositions==null||StartingPositions.Length<PlayerCount)throw new ArgumentException("Missing starting positions.");
            for(int i=0;i<PlayerCount;i++) {
                if(StartingPositions[i]<0||StartingPositions[i]>=startCount)throw new ArgumentException("Invalid starting position.");
                for(int j=0;j<i;j++)if(StartingPositions[i]==StartingPositions[j])throw new ArgumentException("Starting positions must be unique.");
            }
        }
    }
    public sealed class BuildTask { public float X,Y; public int Design; }
    public sealed class PlayerState
    {
        public V2? Detour;
        // The way being walked, worked out again when the goal or the ground changes.
        public System.Collections.Generic.List<V2> Route;public V2 RouteGoal;public int RouteVersion;
        public readonly System.Collections.Generic.Queue<BuildTask> Queue=new System.Collections.Generic.Queue<BuildTask>();
        public int Faction;
        public int Gold, Wood, SelectedDesign, OrderedDesign;
        public int UnlockedFactions;
        /// <summary>Boons held, one bit each; those still to choose from, three by three; and coins since the war chest last paid.</summary>
        public int Boons,Tithe;public readonly System.Collections.Generic.List<int> Offers=new System.Collections.Generic.List<int>();
        public V2 Position,Destination,BuildOrder;
        public bool HasBuildOrder;
        public int Waited;
        public string Notice="Builder ready.";
    }
}
