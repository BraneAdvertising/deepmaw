using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Deepmaw.Core.Body;
using Godot;

namespace Deepmaw;

/// <summary>Shows one monster: core/Body/Mover works out the pose from what the rules say, this puts it on the bones.</summary>
public partial class KaijuView : Node3D
{
    /// <summary>The ground of a match: the island and whatever can be stood on.</summary>
    sealed class MatchGround : IGround
    {
        readonly Island isle; public MatchGround(Island i) { isle = i; }
        public float HeightAt(float x, float z, float y) => isle.HeightAt(x, z);
    }
    /// <summary>No match and no island known: level ground at the monster's own feet, so that it is always seen.</summary>
    sealed class Level : IGround { public float HeightAt(float x, float z, float y) => y; }
    readonly World given; readonly Monster m; IGround ground; readonly Mover[] movers = new Mover[4]; readonly Skeleton3D[] bodies = new Skeleton3D[4]; int shown = -1; bool stumps; static readonly List<KaijuView> live = new();
    /// <summary>Its side of the fight; without it, that of the match.</summary>
    public Fighter Fighter;
    public Mover Mover => shown < 0 ? null : movers[shown];
    public KaijuView() { }
    public KaijuView(Monster monster) { m = monster; }
    /// <param name="g">what the feet stand on; without it the island of the match</param>
    public KaijuView(Monster monster, IGround g) { m = monster; ground = g; }
    /// <summary>For games that are not under Main (story, Survival, online, demos): the world it lives in.</summary>
    public KaijuView(Monster monster, World world) { m = monster; given = world; ground = new MatchGround(world.Island); }
    /// <summary>For demos without a match: it stands on this island.</summary>
    public KaijuView(Monster monster, Island isle) { m = monster; ground = new MatchGround(isle); }
    public override void _Ready()
    {
        for (int i = m.Form; i < 4; i++) { var model = KaijuModel.Of(m.Species, i); movers[i] = new Mover(model.Rig, m.Species, (uint)m.Id + 1); AddChild(bodies[i] = model.Skeleton()); bodies[i].Visible = false; }   // the grown forms too: nothing is loaded in play
        for (int i = 0; i < m.Form; i++) { movers[i] = movers[m.Form]; bodies[i] = bodies[m.Form]; }
    }
    public override void _EnterTree() => live.Add(this);
    public override void _ExitTree() => live.Remove(this);
    public void Draw(float blend, float dt)
    {
        ground ??= World() is World w ? new MatchGround(w.Island) : new Level();
        if (shown != m.Form) { if (shown >= 0) bodies[shown].Visible = false; bodies[shown = m.Form].Visible = true; }
        float r = Num.Lerp(m.PrevR, m.R, blend); var mv = movers[shown]; Fighter ??= World()?.Match?.Brawl is Brawl b ? b[m.Id] : null;
        if (Fighter is { Victim: >= 0 } f && f.Attack != Attack.None) foreach (var o in live) if (o.m.Id == f.Victim && o.Mover != null) mv.Aim(o.Mover.PlaceOf(f.Phase == Phase.Hold && f.Attack != Attack.Seize ? f.Site : Part.Trunk));   // the jaws go to the place they bite
        mv.Update(m, ground, Num.Lerp(m.PrevX, m.X, blend), Num.Lerp(m.PrevY, m.Y, blend), Num.Lerp(m.PrevZ, m.Z, blend), m.PrevYaw + Num.AngDiff(m.PrevYaw, m.Yaw) * blend, r, dt, Fighter);
        Transform = new Transform3D(new Basis(Vector3.Up, mv.Yaw).Scaled(Vector3.One * r), new Vector3(mv.Root.X, mv.Root.Y, mv.Root.Z));
        var body = bodies[shown]; var turn = mv.Pose.Turn; for (int i = 0; i < turn.Length; i++) { var q = turn[i]; body.SetBonePoseRotation(i, new Quaternion(q.X, q.Y, q.Z, q.W)); }
        var h = mv.Pose.Hips; body.SetBonePosePosition(mv.Rig.Hips, new Vector3(h.X, h.Y, h.Z));
        if (mv.Species == Species.Ferrox) { var k = mv.Rig.Rest[mv.Rig.Neck1] + mv.Pose.NeckShift; body.SetBonePosePosition(mv.Rig.Neck1, new Vector3(k.X, k.Y, k.Z)); }
        if (Fighter != null && (Fighter.Parts.Missing > 0 || stumps)) Stumps(body, mv.Rig);
    }
    /// <summary>What is torn off is drawn in to a stump; it grows out again from there.</summary>
    void Stumps(Skeleton3D body, Rig rig)
    {
        var p = Fighter.Parts; stumps = p.Missing > 0; void Size(int bone, Part part) { if (bone < 0) return; float k = 1 - Num.Smooth(0, 0.95f, p.Lost(part)); body.SetBonePoseScale(bone, Vector3.One * Mathf.Max(0.02f, k)); }
        Size(rig.Neck2, Part.Head); Size(rig.Limbs[0].Lower, Part.LegL); Size(rig.Limbs[1].Lower, Part.LegR); Size(rig.Limbs[2].Lower, Part.ArmL); Size(rig.Limbs[3].Lower, Part.ArmR); if (rig.Tail.Length > 2) Size(rig.Tail[2], Part.Tail);
    }
    World World() { if (given != null) return given; for (Node n = GetParent(); n != null; n = n.GetParent()) if (n is Main main) return main.World; return null; }
}
