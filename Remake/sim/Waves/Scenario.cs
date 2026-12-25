using System;
namespace FrostMaze.Simulation
{
    [Serializable]
    public sealed class WaveSpec
    {
        public string Name = "Ground patrol";
        public int Count = 25;
        public int KillGold = -1, ClearGold = -1, WoodReward;
        public float SpawnInterval = 0.4f, Health = 50, Speed = 1.9f, Radius = 0.2f, Damage = 12, AttackInterval = 0.6f;
        public bool Flying;
        /// <summary>Too big for a crocodile to do much about.</summary>
        public bool Giant;
        public Trait Trait;
        /// <summary>Taken off every hit, though a fifth of it always gets through.</summary>
        public float Armour;
        /// <summary>How many direct hits it takes to crack the shell. Until then nothing gets through, however hard the hit.</summary>
        public int Shell;
        /// <summary>Lives lost when it reaches the gate.</summary>
        public int Toll = 1;
        /// <summary>Every nth creep of the wave is this one instead.</summary>
        public WaveSpec Escort; public int EscortEvery;
        /// <summary>What it leaves behind or calls to its side; Count is how many at a time.</summary>
        public WaveSpec Brood;
        /// <summary>A single boss that walks one road once half the wave is out.</summary>
        public WaveSpec Chief;
        public bool Boss => Trait >= Trait.Charger;
        public WaveSpec Scaled(float health, float damage)
        {
            var c = (WaveSpec)MemberwiseClone(); c.Health *= health; c.Damage *= damage;
            c.Escort = Escort?.Scaled(health, damage); c.Brood = Brood?.Scaled(health, damage); c.Chief = Chief?.Scaled(health, damage); return c;
        }
    }
    /// <summary>What sets a creep apart from a plain walker. Drummer to Bomber each belong to one map; from Charger on they are bosses.</summary>
    public enum Trait { None, Mender, Splitter, Unslowed, Hide, Drummer, Chiller, Burrower, Hermit, Shade, Bomber, Charger, Matron, Shielded, Howler, Shatterer, Digger, Surger, Undying, Devourer }
    [Serializable]
    public sealed class Scenario
    {
        public FactionSpec[] Factions = new FactionSpec[0];
        public bool SelectableMap;
        // Towers placed since the last wave sell for exactly what they cost.
        public bool FreeRevision;
        public float RelaxedHealth=.7f,HardHealth=1.4f;
        public float[] CrewHealth={1,1,1,1};  // creep health for one to four builders, who split one purse
        public float MixedAirDamage=1; // share of its damage a ground-and-air tower does to flyers
        /// <summary>What sets a map's whole host apart: how much of a slow takes hold, and how much of a blast or chain reaches those it was not aimed at.</summary>
        public float SlowShare=1,BlastShare=1;
        public float UpgradeDamage=1.6f; // damage factor of each tower level
        public float MasterDamage=1.75f; // and of the last one, where a path adds the rest
        /// <summary>Whether towers part ways at level three, and whether fallen bosses leave boons.</summary>
        public bool Paths,Boons;
        // Drop walkers' intermediate waypoints: every creep takes the shortest open road to the gate,
        // so towers alone shape the maze and no wall can shorten a road by covering a waypoint.
        public Scenario DirectRoads()
        {
            // A fenced loop is the road itself, so its stops stay.
            if(Fences.Length==0)foreach(var lane in Lanes)lane.GroundRoute=new[]{lane.GroundRoute[lane.GroundRoute.Length-1]};
            return this;
        }
        public string Theme="winter", WalkableSymbols="";
        public float LayoutCellSize=1;
        public string[] LayoutRows=new string[0];
        public string[] StartNames = new string[0];
        public V2[] BuilderStarts = new V2[0];
        public V2 SoloBuilderStart = new V2(18,14);
        public LaneSpec[] Lanes = new LaneSpec[0];
        /// <summary>Waves, counted from 0, that find the shallows ("~") dry. Past the campaign it is every third.</summary>
        public int[] LowTides = new int[0];
        public bool LowTide(int wave)=>LowTides.Length>0&&(wave<Waves.Length?Array.IndexOf(LowTides,wave)>=0:wave%3==1);
        /// <summary>Where crocodiles lie in the moat.</summary>
        public V2[] Dens = new V2[0];
        public Fence[] Fences = new Fence[0];
        /// <summary>Stretches no creep walks at low tide.</summary>
        public TerrainBlock[] Gates = new TerrainBlock[0];
        public TerrainBlock[] Terrain = new TerrainBlock[0];
        public string Name = "Maze Lab";
        public bool Economy, BuilderEnabled;
        public bool FactionWoodUnlocks;
        public int StartingGold = 300, TowerCost = 20, SaleRefund = 15, KillReward = 2, WaveReward = 30, StartingLives = 30;
        public float BuilderSpeed = 9, BuildRange = 3;
        public int Width = 30, Height = 20;
        public float NavigationStep = 0.5f, BreachCost = 12, Separation = 1.4f, Acceleration = 9, AttackReach = 0.16f, CheckpointRadius = 0.2f;
        public V2 Spawn = new V2(1.5f, 10.5f);
        public V2[] GroundRoute = { new V2(28.5f, 10.5f) };
        public V2[] FlightRoute = { new V2(10.5f, 5.5f), new V2(20.5f, 15.5f), new V2(28.5f, 10.5f) };
        public TowerDesign[] Catalog = new TowerDesign[0];
        public TowerSpec Tower = new TowerSpec();
        public WaveSpec[] Waves = { new WaveSpec(), new WaveSpec { Count = 35, Health = 65 }, new WaveSpec { Count = 45, Health = 80 }, new WaveSpec { Count = 60, Health = 100 }, new WaveSpec { Name = "Sky drifters", Flying = true, Count = 35, Health = 60, Speed = 2.2f } };
        public static Scenario SharedDefense()
        {
            var c = new Scenario {
                Name="Frostfall Maul", Width=36, Height=40, Economy=true, BuilderEnabled=true,
                StartingGold=1200, WaveReward=120,
                Spawn=new V2(4.5f,38.5f),
                GroundRoute=new[]{new V2(18,19),new V2(18,12),new V2(18,1.5f)},
                FlightRoute=new[]{new V2(18,18),new V2(18,1.5f)},
                Tower=new TowerSpec {Damage=14,Range=4,Interval=.65f},
                Catalog=new[]{
                    new TowerDesign{Name="Bolt Spire",Description="Reliable ground and air damage",Cost=20,Refund=15,Spec=new TowerSpec{Damage=14,Range=4,Interval=.65f}},
                    new TowerDesign{Name="Barricade",Description="Cheap maze walls. No weapon",Cost=5,Refund=3,Spec=new TowerSpec{Damage=0,Health=180,TargetsAir=false,TargetsGround=false}},
                    new TowerDesign{Name="Ember Cannon",Description="Ground splash. Cannot hit flying enemies",Cost=60,Refund=45,Spec=new TowerSpec{Damage=32,Interval=1.3f,Range=4.5f,SplashRadius=1.25f,TargetsAir=false}}
                },
                Lanes=new LaneSpec[4], BuilderStarts=new V2[8], StartNames=new[]{"Upper 1","Upper 2","Upper 3","Upper 4","Junction L","Junction R","Last stand L","Last stand R"}, Waves=new WaveSpec[10],
                Terrain=new[]{
                    new TerrainBlock{X=8,Y=21,Width=1,Height=19},
                    new TerrainBlock{X=17,Y=21,Width=1,Height=19},
                    new TerrainBlock{X=26,Y=21,Width=1,Height=19},
                    new TerrainBlock{X=0,Y=16,Width=12,Height=2},
                    new TerrainBlock{X=24,Y=16,Width=12,Height=2},
                    new TerrainBlock{X=0,Y=0,Width=12,Height=10},
                    new TerrainBlock{X=24,Y=0,Width=12,Height=10}
                }
            };
            for(int lane=0;lane<4;lane++) {
                float x=4.5f+9*lane;
                c.BuilderStarts[lane]=new V2(x,30);
                c.Lanes[lane]=new LaneSpec {Spawn=new V2(x,38.5f),
                    GroundRoute=new[]{new V2(x,22.5f),new V2(18,19),new V2(18,12),new V2(18,1.5f)},
                    FlightRoute=new[]{new V2(x,25),new V2(18,18),new V2(18,1.5f)}};
            }
            c.BuilderStarts[4]=new V2(14,19);c.BuilderStarts[5]=new V2(22,19);c.BuilderStarts[6]=new V2(14,7);c.BuilderStarts[7]=new V2(22,7);
            for(int i=0;i<10;i++)c.Waves[i]=new WaveSpec {
                Name=(i+1)%5==0 ? "Sky drifters" : "Frostbound patrol",
                Count=8+i*2,Health=35+i*12,Speed=(i+1)%5==0?2.2f:1.9f,
                SpawnInterval=.8f,Flying=(i+1)%5==0};
            return c;
        }
        public void Validate()
        {
            if (Width < 4 || Height < 4 || NavigationStep <= 0 || NavigationStep > 1 || GroundRoute == null || GroundRoute.Length == 0 || FlightRoute == null || FlightRoute.Length == 0 || Waves == null || Waves.Length == 0)
                throw new ArgumentException("Invalid map, routes or waves.");
            foreach (var wave in Waves)
                if (wave.KillGold < -1 || wave.ClearGold < -1 || wave.WoodReward < 0 || wave.Radius <= 0 || wave.Radius >= 0.5f || wave.Speed <= 0 || wave.SpawnInterval <= 0 || wave.AttackInterval <= 0 || wave.Count < 1 || wave.Health <= 0)
                    throw new ArgumentException("Invalid wave settings.");
            if (StartingGold < 0 || TowerCost <= 0 || SaleRefund < 0 || SaleRefund > TowerCost || KillReward < 0 || WaveReward < 0 || StartingLives < 1 || BuilderSpeed <= 0 || BuildRange <= 0)
                throw new ArgumentException("Invalid economy or builder settings.");
            float clearance = 0;
            foreach (var wave in Waves)
                clearance = Math.Max(clearance, wave.Radius);
            var bounds = new MazeGrid(Width, Height);
            foreach(var block in Terrain) {
                if(block.Width<=0||block.Height<=0||block.X<0||block.Y<0||block.X+block.Width>Width||block.Y+block.Height>Height)throw new ArgumentException("Invalid terrain block.");
                bounds.AddTerrain(block);
            }
            if(Lanes.Length>0&&BuilderStarts.Length<4)throw new ArgumentException("Maps require four selectable builder starts.");
            if(Lanes.Length>0&&StartNames.Length!=BuilderStarts.Length)throw new ArgumentException("Builder starts need matching names.");
            foreach(var start in BuilderStarts)if(!bounds.InBounds(start,.25f))throw new ArgumentException("Builder start outside map.");
            foreach(var design in Catalog)if(design.WoodCost<0||design.Cost<1||design.Refund<0||design.Refund>design.Cost||design.Spec==null)throw new ArgumentException("Invalid tower catalog.");
            foreach(var lane in Lanes) {
                if(lane.GroundRoute==null||lane.GroundRoute.Length==0||lane.FlightRoute==null||lane.FlightRoute.Length==0||!bounds.TerrainClear(lane.Spawn,lane.Spawn,clearance))throw new ArgumentException("Invalid lane.");
                foreach(var p in lane.GroundRoute)if(!bounds.TerrainClear(p,p,clearance))throw new ArgumentException("Ground checkpoint intersects terrain.");
                foreach(var p in lane.FlightRoute)if(!bounds.InBounds(p,clearance))throw new ArgumentException("Flight checkpoint outside map.");
            }
            if (!bounds.InBounds(Spawn, clearance))
                throw new ArgumentException("Spawn outside map clearance.");
            foreach (var p in GroundRoute)
                if (!bounds.InBounds(p, clearance))
                    throw new ArgumentException("Ground checkpoint outside map clearance.");
            foreach (var p in FlightRoute)
                if (!bounds.InBounds(p, clearance))
                    throw new ArgumentException("Flight checkpoint outside map clearance.");
        }
    }
}
