using System.Collections.Generic;
using System.Threading.Tasks;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Everything of the world that is not a kaiju, the sea or the interface: light, ground, houses, trees, people and cars. Main makes one, hands it the events and draws it once a picture.</summary>
public partial class Stage : Node3D
{
    readonly World w; readonly float hour; LookStandIn look; TownView town; PlantsView plants; FoodView food; CrowdView crowd; HouseView houses; Vector3 stand;
    public Stage() { }
    public Stage(World world, float hourOfDay) { w = world; hour = hourOfDay; }
    public override void _Ready()
    {
        AddChild(look = new LookStandIn(hour)); AddChild(new IslandView(w.Island, w.Town)); if (w.Town != null) { AddChild(town = new TownView(w.Town)); if (w.Breaking != null) { AddChild(houses = HouseView.Of(w)); houses.Took = town.Open; } } if (w.Crowd != null) AddChild(crowd = new CrowdView(w)); AddChild(food = new FoodView(w.Food, w.Crowd != null)); AddChild(plants = new PlantsView(w));
        Levels.Changed += Apply; Apply(Levels.Now);
    }
    public override void _ExitTree() => Levels.Changed -= Apply;
    void Apply(PictureLevel l) { Levels.Apply(GetViewport()); look.Apply(l); town?.Range(l.Near); if (crowd != null) crowd.Reach = l.People; }
    public void Apply(List<SimEvent> events) { town?.Apply(events); food.Apply(events); plants.Apply(events); }
    public void Draw(float blend, ChaseCamera cam, Monster hero, float dt) { if (Main.Arg("open") != null && w.Breaking != null && w.Breaking.Houses.Count == 0) { System.Span<int> some = stackalloc int[64]; int n = ((IHouses)w.Town).Near(hero.X, hero.Z, 60, some); for (int i = 0; i < n; i++) w.Breaking.Houses[some[i]] = ((IHouses)w.Town).Open(some[i]); }   /* --open: untouched houses drawn as rooms, to compare with whole ones */ if (Main.Arg("hide") is string no) foreach (var c in GetChildren()) if (c is Node3D n && no.Contains(c.GetType().Name)) n.Visible = false; crowd?.Draw(blend, cam.GlobalPosition); town?.Draw(w.Time + (blend - 1) * World.Dt); houses?.Draw(blend, w.Time, Main.Arg("shot") != null); look.Fit(cam.Arm); plants.Draw(cam, hero, dt); }
    /// <summary>Draws the world once at every level from a few places, so that no drawing program is made in play. The caller covers the screen.</summary>
    public async Task Warm(ChaseCamera cam, Monster hero)
    {
        ulong from = Time.GetTicksMsec(); var was = Levels.Now.Name; var at = cam.GlobalTransform; float fz = w.Island.CoastAt(Mathf.Pi / 2); foreach (var l in Levels.All) { Levels.Set(l.Name); foreach (var (p, to) in new[] { (new Vector3(0, 9, fz - 5), new Vector3(0, 12, 0)), (new Vector3(4, 7, 40), new Vector3(0, 9, -80)), (new Vector3(60, 160, 260), new Vector3(0, 0, 0)), (new Vector3(20, 14, fz + 50), new Vector3(0, 0, fz - 30)) }) { cam.LookAtFromPosition(p, to); houses?.Sample(p + (to - p).Normalized() * 14, w.Time); Draw(1, cam, hero, 0); for (int i = 0; i < 2; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); } }
        houses?.EndSample(); if (Main.Arg("play") != null) GD.Print($"READY warm-up took {(Time.GetTicksMsec() - from) / 1000f:F1} s"); Levels.Set(was); cam.GlobalTransform = at;
    }
}
