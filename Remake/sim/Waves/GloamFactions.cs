namespace FrostMaze.Simulation
{
    /// <summary>Gloamroot's four orders, six towers each. Damage here is only a start: RemakeRules prices and tunes it.</summary>
    public static class GloamFactions
    {
        static TowerDesign D(string name,int cost,float damage,float interval,float range,int hits,float splash=0,float slow=0,int chain=0,float health=0)=>SunFactions.D(name,cost,damage,interval,range,hits,splash,slow,chain,health);
        public static void Apply(Scenario c)
        {
            c.Factions=new FactionSpec[4];string[] names={"Sporewardens","The Night Watch","Silkbinders","Amberwrights"};
            for(int f=0;f<4;f++){c.Factions[f]=new FactionSpec{Name=names[f],Description="",Designs=new int[6]};for(int i=0;i<6;i++)c.Factions[f].Designs[i]=f*6+i;}
            c.Catalog=new[]{
                // Sporewardens: mushrooms. Clouds that hang where crowds walk.
                D("Puffcap",13,11,.65f,4,3),D("Toadstool Wall",5,0,1,0,0,health:260),D("Sleepy Cap",58,9,.9f,4.4f,3,slow:.34f),D("Burstcap",70,38,1.35f,4.2f,1,1.5f),D("Lantern Stalk",58,16,.45f,5.4f,2),D("Old Morel",210,66,1.3f,5,3,1.7f,.2f),
                // The Night Watch: owls and moonlight. Long reach and the best eyes for flyers.
                D("Owl Post",15,13,.65f,4.6f,3),D("Feather Fence",5,0,1,0,0,health:190),D("Moon Mirror",54,46,1.15f,5.4f,1),D("Star Net",70,20,1,4.5f,3,chain:2),D("Night Glass",60,17,.4f,6.2f,2),D("The Great Owl",230,100,1.35f,6,3,.8f),
                // Silkbinders: spiders on our side. Slow, chain and patience.
                D("Needle Loom",14,12,.6f,4.1f,3),D("Web Wall",5,0,1,0,0,health:240),D("Snare Spinner",56,8,.85f,4.6f,3,slow:.38f),D("Widow's Harp",74,20,.95f,4.3f,3,chain:3),D("Moth Trap",59,15,.42f,5.6f,2),D("Queen of Threads",215,62,1.2f,5.2f,3,chain:4),
                // Amberwrights: resin and old wood. Few blows, thick walls.
                D("Sap Slinger",16,19,.95f,4.3f,3),D("Resin Block",5,0,1,0,0,health:330),D("Knot Ram",55,58,1.4f,4.2f,1),D("Amber Kiln",72,42,1.5f,4.6f,1,1.3f),D("Wasp Nest",60,15,.4f,5.5f,2),D("Heartwood Giant",240,165,1.8f,5.5f,3)
            };
            for(int i=0;i<c.Catalog.Length;i++)c.Catalog[i].VisualStyle=i/6;
        }
    }
}
