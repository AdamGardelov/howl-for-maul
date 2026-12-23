namespace FrostMaze.Simulation
{
    /// <summary>Saltmere's four orders, six towers each. Damage here is only a start: RemakeRules prices and tunes it.</summary>
    public static class SaltFactions
    {
        static TowerDesign D(string name,int cost,float damage,float interval,float range,int hits,float splash=0,float slow=0,int chain=0,float health=0)=>SunFactions.D(name,cost,damage,interval,range,hits,splash,slow,chain,health);
        public static void Apply(Scenario c)
        {
            c.Factions=new FactionSpec[4];string[] names={"Tidecallers","Wreckers","Lightkeepers","Reefwardens"};
            for(int f=0;f<4;f++){c.Factions[f]=new FactionSpec{Name=names[f],Description="",Designs=new int[6]};for(int i=0;i<6;i++)c.Factions[f].Designs[i]=f*6+i;}
            c.Catalog=new[]{
                // Tidecallers: the sea itself. Slows wide and breaks crowds.
                D("Spring Jet",14,11,.6f,4.2f,3),D("Breakwater",5,0,1,0,0,health:280),D("Whirlpool",60,9,.9f,4.4f,3,slow:.35f),D("Wave Drum",72,36,1.3f,4.2f,1,1.5f),D("Gull Perch",58,15,.4f,5.6f,2),D("Tide Mother",210,64,1.3f,5,3,1.8f,.2f),
                // Wreckers: guns off drowned ships. Few shots, heavy ones.
                D("Harpoon Post",15,19,.95f,4.4f,3),D("Hull Wall",5,0,1,0,0,health:240),D("Anchor Crane",55,58,1.4f,4.2f,1),D("Deck Cannon",70,40,1.5f,4.8f,1,1.3f),D("Swivel Gun",60,16,.4f,5.8f,2),D("Ghost Figurehead",235,165,1.8f,5.6f,3),
                // Lightkeepers: lamps, glass and captured storms. Long reach, thin walls.
                D("Signal Lamp",14,12,.65f,4.6f,3),D("Storm Wall",5,0,1,0,0,health:180),D("Fog Horn",58,8,.9f,4.8f,3,slow:.32f),D("Storm Glass",72,20,.95f,4.5f,3,chain:3),D("Flare Mast",60,16,.4f,6,2),D("Great Light",220,92,1.3f,6,3,.9f),
                // Reefwardens: things that grew there. The sturdiest walls and cheap teeth.
                D("Urchin",12,10,.6f,4,3),D("Coral Hedge",5,0,1,0,0,health:340),D("Giant Clam",52,50,1.25f,4.3f,1),D("Anemone",62,9,.9f,4.3f,3,slow:.34f),D("Kelp Caster",59,16,.45f,5.4f,2),D("Reef Hydra",205,66,1.2f,5.2f,3,chain:3)
            };
            for(int i=0;i<c.Catalog.Length;i++)c.Catalog[i].VisualStyle=i/6;
        }
    }
}
