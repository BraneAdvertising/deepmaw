using System.Collections.Generic;
using System.Threading.Tasks;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Everything of the world that is not a kaiju, the sea or the interface: light, ground, houses, trees, people and cars. Main makes one, hands it the events and draws it once a picture.</summary>
public partial class Stage : Node3D
{
    readonly World w; readonly float hour; LookStandIn look; TownView town; TreeView trees; CrowdView crowd;
    public Stage() { }
    public Stage(World world, float hourOfDay) { w = world; hour = hourOfDay; }
    public override void _Ready()
    {
        AddChild(look = new LookStandIn(hour)); AddChild(new IslandView(w.Island, w.Town)); if (w.Town != null) { AddChild(town = new TownView(w.Town)); AddChild(trees = new TreeView(w.Town)); } if (w.Crowd != null) AddChild(crowd = new CrowdView(w));
        Levels.Changed += Apply; Apply(Levels.Now);
    }
    public override void _ExitTree() => Levels.Changed -= Apply;
    void Apply(Level l) { Levels.Apply(GetViewport()); look.Apply(l); town?.Range(l.Near); trees?.Range(l.Trees); if (crowd != null) crowd.Reach = l.People; }
    public void Apply(List<SimEvent> events) { town?.Apply(events); trees?.Apply(events); }
    /// <summary>arm: how far the camera stands from the hero.</summary>
    public void Draw(float blend, Vector3 eye, float arm) { crowd?.Draw(blend, eye); town?.Draw(w.Time + (blend - 1) * World.Dt); look.Fit(arm); }
    /// <summary>Draws the world once at every level from a few places, so that no drawing program is made in play. The caller covers the screen.</summary>
    public async Task Warm(Camera3D cam)
    {
        var was = Levels.Now.Name; var at = cam.GlobalTransform; float fz = w.Island.CoastAt(Mathf.Pi / 2); foreach (var l in Levels.All) { Levels.Set(l.Name); foreach (var (p, to) in new[] { (new Vector3(0, 9, fz - 5), new Vector3(0, 12, 0)), (new Vector3(4, 7, 40), new Vector3(0, 9, -80)), (new Vector3(60, 160, 260), new Vector3(0, 0, 0)), (new Vector3(20, 14, fz + 50), new Vector3(0, 0, fz - 30)) }) { cam.LookAtFromPosition(p, to); Draw(1, p, 20); for (int i = 0; i < 2; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); } }
        Levels.Set(was); cam.GlobalTransform = at;
    }
}
