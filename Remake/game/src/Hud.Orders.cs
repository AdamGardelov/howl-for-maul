using System;
using FrostMaze.Simulation;
using Godot;
namespace Howl;
/// <summary>Lumber, the second purse: what it buys on this map, and the orders it brings to your side.</summary>
public sealed partial class Hud
{
    bool ordering; const float CardW = 238, CardH = 116;
    /// <summary>This map has lumber at all.</summary>
    bool Logs { get { if (World.Config.FactionWoodUnlocks) return true; foreach (var t in World.Config.Catalog) if (t.WoodCost > 0) return true; return false; } }
    int Joined { get { int n = 0; for (int f = 0; f < World.Config.Factions.Length; f++) if (World.FactionUnlocked(f)) n++; return n; } }
    /// <summary>There is another order to call in, or one to go back to.</summary>
    bool Allied => World.Config.FactionWoodUnlocks && World.ActivePlayer >= 0 && (World.Wood > 0 || Joined > 1);
    public bool Ordering => ordering && World != null && Allied && !Menu && !World.Finished && B.Selected < 0 && B.SelectedFoe < 0;
    public void CloseOrders() => ordering = false;
    public void ToggleOrders()
    {
        if (Ordering) { ordering = false; return; } if (!World.Config.FactionWoodUnlocks) return; if (!Allied) { Say(World.LumberWave > 0 ? $"Clear wave {World.LumberWave} to earn lumber. It brings another order to your side." : "No lumber to call another order with."); return; }
        B.Building = false; B.Selected = B.SelectedFoe = -1; B.Group.Clear(); ordering = true; Sound?.Play("open", default, .4f, true);
    }
    string Pile()
    {
        string use = World.Config.FactionWoodUnlocks ? Joined == World.Config.Factions.Length ? "Every order has joined you, so there is nothing left to spend it on." : "One lumber brings another order to your side, and you build with its towers too." : "Every champion takes one lumber besides its gold. Selling a champion returns it."; int n = World.LumberWave;
        return use + (n > 0 ? $"\nClear wave {n} to earn {World.LumberFor(n - 1, Math.Max(0, World.ActivePlayer))}." : "");
    }
    /// <summary>The button at the end of the build row, and the orders it opens above it.</summary>
    void Allies(Rect2 r)
    {
        bool spend = World.Wood > 0 && Joined < World.Config.Factions.Length; if (Icon(r, "ui_wood", Settings.Label("order"), true, Ordering, World.Wood > 0 ? World.Wood.ToString() : null)) ToggleOrders(); if (spend && !Ordering) Edge(r.Grow(1), .45f + .45f * MathF.Sin((float)now * 3.2f), Ember);
        if (r.HasPoint(Mouse)) { TipAt = r.Grow(6); Tip = ("Orders", spend ? "Bring another order to your side for one lumber. Its towers join yours, for the rest of the match." : "Switch between the orders on your side. Towers and plans stay as they are.", null); } if (!Ordering) return;
        int n = World.Config.Factions.Length, me = World.Players[World.ActivePlayer].Faction; float w = n * (CardW + 8) - 8, x = W / 2 - w / 2, y = BarY - 14 - CardH; var all = new Rect2(x - 8, y - 8, w + 16, CardH + 12); Block(all); Plate(all, .92f);
        for (int f = 0; f < n; f++)
        {
            var c = new Rect2(x + f * (CardW + 8), y, CardW, CardH - 4); bool mine = World.FactionUnlocked(f), on = f == me, can = mine || World.Wood > 0; string id = "ally" + f; bool h = Hover(c, id); float k = Warm(id, h && can || on); var tint = Cast.Tint[(int)Cast.ElementOf(G.Realm, f)]; var ink = can ? Ivory : Dim;
            Fade(c, new Color(.10f, .095f, .09f, .95f).Lerp(new(tint.Darkened(.62f), .97f), .35f + .5f * k), new(.03f, .032f, .036f, .97f)); Edge(c, .35f + .6f * k, on ? Ember : null); Gem(c.Position.X + 18, c.Position.Y + 20, 6, tint); Type(Cast.Order(G.Realm, f), c.Position.X + 32, c.Position.Y + 26, 17, ink, Head, 0, CardW - 62); Type((f + 1).ToString(), c.End.X - 12, c.Position.Y + 25, 15, Dim, Head, 2);
            var own = World.Config.Factions[f].Designs; float step = (CardW - 20) / own.Length; for (int i = 0; i < own.Length; i++) { var q = new Rect2(c.Position.X + 10 + i * step, c.Position.Y + 38, step - 4, step - 4); DrawTextureRect(Tex("icon_" + Cast.Model(G.Realm, own[i])), q, false, can ? Colors.White : new Color(.5f, .5f, .52f)); Edge(q, .4f); }
            float by = c.End.Y - 14; if (on) Type("Building with them now", c.Position.X + 12, by, 16, Ember); else if (mine) Type("On your side", c.Position.X + 12, by, 16, Good); else { Glyph("ui_wood", c.Position.X + 21, by - 5, 20); Type("1 lumber to join you", c.Position.X + 36, by, 16, World.Wood > 0 ? Gold : Bad); }
            if (h) { TipAt = all; string s = Cast.Brief(G.Realm, f); foreach (int d in own) s += "\n" + World.Config.Catalog[d].Name + ", " + World.Config.Catalog[d].Cost + " gold"; Tip = (Cast.Order(G.Realm, f), s, null); } if (Hit(h, can, c)) { G.Call(f); return; }
        }
    }
}
