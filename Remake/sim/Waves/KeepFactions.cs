namespace FrostMaze.Simulation
{
    /// <summary>Kingsmaw's four orders, six towers each. Damage here is only a start: RemakeRules prices and tunes it.</summary>
    public static class KeepFactions
    {
        static TowerDesign D(string name,int cost,float damage,float interval,float range,int hits,float splash=0,float slow=0,int chain=0,float health=0)=>SunFactions.D(name,cost,damage,interval,range,hits,splash,slow,chain,health);
        public static void Apply(Scenario c)
        {
            c.Factions=new FactionSpec[4];string[] names={"Siegewrights","Moatkeepers","The Court of Fools","The Glass Chapel"};
            for(int f=0;f<4;f++){c.Factions[f]=new FactionSpec{Name=names[f],Description="",Designs=new int[6]};for(int i=0;i<6;i++)c.Factions[f].Designs[i]=f*6+i;}
            c.Catalog=new[]{
                // Siegewrights: timber, rope and iron. Slow to load, far to throw.
                D("Crossbow Post",14,13,.65f,4.4f,3),D("Palisade",5,0,1,0,0,health:280),D("Pitch Kettle",57,8,.9f,4.3f,1,slow:.36f),D("Mangonel",74,44,1.5f,5,1,1.5f),D("Ballista",60,18,.45f,6,2),D("The Great Trebuchet",230,120,2,6.2f,1,2.1f),
                // Moatkeepers: crocodiles on a leash, more or less. Short reach, terrible teeth.
                D("Snapping Hatchling",12,13,.6f,3.6f,3),D("Egg Mound",5,0,1,0,0,health:300),D("Mud Spitter",56,9,.9f,4.4f,3,slow:.35f),D("Tail Thresher",68,34,1.1f,3.6f,1,1.6f),D("Marsh Heron",58,16,.45f,5.4f,2),D("Old Mother Maw",215,130,1.3f,4.4f,3,.9f),
                // The Court of Fools: bangs, bubbles and knives. Nobody stands still for long.
                D("Juggler",13,10,.5f,4.2f,3),D("Toy Chest",5,0,1,0,0,health:210),D("Bubble Pipe",55,8,.8f,4.6f,3,slow:.33f),D("Jack-in-the-Box",70,36,1.25f,4.1f,1,1.4f),D("Firework Cart",60,20,.5f,5.8f,2),D("The Fool King",220,70,1.1f,5.2f,3,chain:4),
                // The Glass Chapel: coloured light. Splits, bends and never misses.
                D("Votive Candle",14,12,.6f,4.3f,3),D("Buttress",5,0,1,0,0,health:320),D("Choir Bell",58,9,1,4.8f,3,slow:.32f),D("Rose Window",72,20,.95f,4.7f,3,chain:3),D("Lancet",60,17,.42f,6,2),D("The Glass Saint",225,85,1.25f,5.6f,3,chain:3)};
        }
    }
}
