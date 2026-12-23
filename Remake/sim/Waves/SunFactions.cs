namespace FrostMaze.Simulation
{
    /// <summary>Sunscar's four orders, six towers each. Damage here is only a start: RemakeRules prices and tunes it.</summary>
    public static class SunFactions
    {
        internal static TowerDesign D(string name,int cost,float damage,float interval,float range,int hits,float splash=0,float slow=0,int chain=0,float health=0)
        {
            // hits: 0 wall, 1 ground, 2 air, 3 both
            var s=new TowerSpec{Damage=damage,Interval=interval,Range=range,TargetsAir=(hits&2)!=0,TargetsGround=(hits&1)!=0,SplashRadius=splash,SlowFraction=slow,SlowDuration=slow>0?2:0,ChainTargets=chain};if(health>0)s.Health=health;
            return new TowerDesign{Name=name,Description="",Cost=cost,Refund=cost*3/4,Spec=s};
        }
        public static void Apply(Scenario c)
        {
            c.Factions=new FactionSpec[4];string[] names={"Sunforged","Dunewalkers","Bloomkeepers","Tombwardens"};
            for(int f=0;f<4;f++){c.Factions[f]=new FactionSpec{Name=names[f],Description="",Designs=new int[6]};for(int i=0;i<6;i++)c.Factions[f].Designs[i]=f*6+i;}
            c.Catalog=new[]{
                // Sunforged: mirrors and light. The longest reach here, and the frailest walls.
                D("Sun Dial",14,11,.6f,4.5f,3),D("Mirror Wall",5,0,1,0,0,health:180),D("Burning Glass",50,40,1.1f,5.5f,1),D("Prism",70,22,1,4.6f,3,chain:2),D("Dawn Lance",60,16,.4f,6,2),D("Noon Colossus",220,95,1.4f,6,3,.9f),
                // Dunewalkers: wind and sand. Slows wide, hits crowds.
                D("Sling Post",12,10,.6f,4,3),D("Dune Wall",5,0,1,0,0,health:220),D("Sand Djinn",55,9,.9f,4.4f,3,slow:.32f),D("Dust Devil",75,34,1.2f,4.2f,1,1.5f),D("Kite Archer",60,15,.4f,5.6f,2),D("Simoom",210,60,1.3f,5,3,2,.2f),
                // Bloomkeepers: water and thorns. Sturdy walls and two ways to slow.
                D("Reed Spitter",13,12,.7f,4,3),D("Cactus Hedge",5,0,1,0,0,health:340),D("Oasis Font",60,8,.9f,4.5f,3,slow:.35f),D("Prickle Pod",65,38,1.4f,4,1,1.4f),D("Dragonfly Lily",58,16,.45f,5.2f,2),D("Mother Palm",200,70,1.2f,5.2f,3,1.1f),
                // Tombwardens: old bronze and older oaths. Slow, heavy single blows.
                D("Bone Bow",16,19,.95f,4.2f,3),D("Tomb Slab",5,0,1,0,0,health:300),D("Jackal Guard",55,55,1.3f,4.4f,1),D("Scarab Urn",72,18,.9f,4.2f,3,chain:3),D("Ibis Shrine",62,17,.45f,5.6f,2),D("Sphinx",240,170,1.8f,5.6f,3)
            };
            for(int i=0;i<c.Catalog.Length;i++)c.Catalog[i].VisualStyle=i/6;
        }
    }
}
