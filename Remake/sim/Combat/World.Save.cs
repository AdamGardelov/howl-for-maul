using System;
using System.IO;
namespace FrostMaze.Simulation
{
    /// <summary>
    /// A match between two waves, as bytes. Taken when a wave has ended, so there is never a creep to store:
    /// leaving during a wave means starting that wave again.
    /// </summary>
    public sealed partial class World
    {
        const int SaveVersion=3;
        public byte[] Save()
        {
            if(WaveActive||Finished)throw new InvalidOperationException("Save between waves.");
            using(var m=new MemoryStream())using(var w=new BinaryWriter(m)) {
                w.Write(SaveVersion);w.Write((int)Difficulty);w.Write(Players.Length);
                for(int i=0;i<4;i++)w.Write(i<options.Factions.Length?options.Factions[i]:0);for(int i=0;i<4;i++)w.Write(i<options.StartingPositions.Length?options.StartingPositions[i]:i);w.Write(options.UseSelectedSoloStart);w.Write(options.AutomaticWaves);
                w.Write(Tick);w.Write(WaveIndex);w.Write(rewardedWave);w.Write(Killed);w.Write(Leaked);w.Write(TotalGoldEarned);w.Write(rewardCursor);w.Write(nextEnemy);w.Write(Endless);w.Write(CountingDown?NextWaveTick-Tick:-1);w.Write(Restored);
                foreach(var p in Players) {
                    w.Write(p.Gold);w.Write(p.Wood);w.Write(p.Faction);w.Write(p.UnlockedFactions);w.Write(p.SelectedDesign);foreach(var v in new[]{p.Position,p.Destination,p.BuildOrder,p.Detour??new V2(-1,-1)}){w.Write(v.X);w.Write(v.Y);}w.Write(p.HasBuildOrder);w.Write(p.OrderedDesign);w.Write(p.Waited);w.Write(p.Boons);w.Write(p.Tithe);w.Write(p.Offers.Count);foreach(int b in p.Offers)w.Write(b);
                    w.Write(p.Queue.Count);foreach(var t in p.Queue){w.Write(t.X);w.Write(t.Y);w.Write(t.Design);}
                }
                w.Write(Grid.NextId);w.Write(Grid.Towers.Count);
                foreach(var t in Grid.Towers) {
                    w.Write(t.Id);w.Write(t.Design);w.Write(t.CellX);w.Write(t.CellY);w.Write(t.Level);w.Write(t.Path);w.Write(t.PlacedAfter);w.Write(t.Paid);w.Write(t.Health);w.Write((int)t.Aim);w.Write(t.Dealt);w.Write(t.WaveDealt);w.Write(t.Kills);w.Write(t.Cooldown);w.Write(t.Stunned);w.Write(t.Chilled);
                    w.Write(owners.TryGetValue(t.Id,out int o)?o:-1);w.Write(paidTowers.TryGetValue(t.Id,out int refund)?refund:-1);
                }
                w.Flush();return m.ToArray();
            }
        }
        public static World Resume(Scenario config,byte[] data)
        {
            using(var r=new BinaryReader(new MemoryStream(data))) {
                if(r.ReadInt32()!=SaveVersion)throw new InvalidDataException("Saved by another version.");
                var o=new MatchOptions{Difficulty=(Difficulty)r.ReadInt32(),PlayerCount=r.ReadInt32()};for(int i=0;i<4;i++)o.Factions[i]=r.ReadInt32();for(int i=0;i<4;i++)o.StartingPositions[i]=r.ReadInt32();o.UseSelectedSoloStart=r.ReadBoolean();o.AutomaticWaves=r.ReadBoolean();
                var w=new World(config,o){Tick=r.ReadInt64(),WaveIndex=r.ReadInt32()};w.rewardedWave=r.ReadInt32();w.Killed=r.ReadInt32();w.Leaked=r.ReadInt32();w.TotalGoldEarned=r.ReadInt32();w.rewardCursor=r.ReadInt32();w.nextEnemy=r.ReadInt32();w.Endless=r.ReadBoolean();long left=r.ReadInt64();w.NextWaveTick=left<0?-1:w.Tick+left;w.Restored=r.ReadInt32();
                foreach(var p in w.Players) {
                    p.Gold=r.ReadInt32();p.Wood=r.ReadInt32();p.Faction=r.ReadInt32();p.UnlockedFactions=r.ReadInt32();p.SelectedDesign=r.ReadInt32();p.Position=new V2(r.ReadSingle(),r.ReadSingle());p.Destination=new V2(r.ReadSingle(),r.ReadSingle());p.BuildOrder=new V2(r.ReadSingle(),r.ReadSingle());var detour=new V2(r.ReadSingle(),r.ReadSingle());if(detour.X>=0)p.Detour=detour;p.HasBuildOrder=r.ReadBoolean();p.OrderedDesign=r.ReadInt32();p.Waited=r.ReadInt32();p.Boons=r.ReadInt32();p.Tithe=r.ReadInt32();int open=r.ReadInt32();for(int i=0;i<open;i++)p.Offers.Add(r.ReadInt32());
                    int plans=r.ReadInt32();for(int i=0;i<plans;i++)p.Queue.Enqueue(new BuildTask{X=r.ReadSingle(),Y=r.ReadSingle(),Design=r.ReadInt32()});
                }
                int next=r.ReadInt32(),count=r.ReadInt32();
                for(int i=0;i<count;i++) {
                    int id=r.ReadInt32(),design=r.ReadInt32();float x=r.ReadSingle(),y=r.ReadSingle();int level=r.ReadInt32(),path=r.ReadInt32();var spec=(config.Catalog.Length==0?config.Tower:config.Catalog[design].Spec).Copy();
                    var t=w.Grid.Restore(id,x,y,spec);if(t==null)throw new InvalidDataException("Saved tower does not fit this map.");
                    t.Design=design;t.Level=level;t.Path=path;t.Name=config.Catalog.Length==0?"Bolt Spire":config.Catalog[design].Name;t.PlacedAfter=r.ReadInt32();t.Paid=r.ReadInt32();t.Health=r.ReadSingle();t.Aim=(Aim)r.ReadInt32();t.Dealt=r.ReadSingle();t.WaveDealt=r.ReadSingle();t.Kills=r.ReadInt32();t.Cooldown=r.ReadSingle();t.Stunned=r.ReadSingle();t.Chilled=r.ReadSingle();
                    int owner=r.ReadInt32(),refund=r.ReadInt32();if(owner>=0)w.owners[id]=owner;if(refund>=0)w.paidTowers[id]=refund;
                }
                foreach(var t in w.Grid.Towers)w.Refit(t);
                w.Grid.NextId=next;w.Grid.Tide(config.LowTide(w.WaveIndex+1));return w;
            }
        }
    }
}
