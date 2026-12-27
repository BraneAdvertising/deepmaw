using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Deepmaw.Core.Body;
using Godot;

namespace Deepmaw;

/// <summary>Shows one monster: core/Body/Mover works out the pose from what the rules say, this puts it on the bones.</summary>
public partial class KaijuView : Node3D
{
    /// <summary>The ground of a match: the island, and roofs and rubble where it can stand on them (core/Body/WorldGround.cs).</summary>
    /// <summary>No match and no island known: level ground at the monster's own feet, so that it is always seen.</summary>
    sealed class Level : IGround { public float HeightAt(float x, float z, float y) => y; }
    readonly World given; /// <summary>Without a world (demos): as high as the monster itself. A body on no ground was never drawn.</summary>
    sealed class Flat : IGround { readonly Monster m; public Flat(Monster who) { m = who; } public float HeightAt(float x, float z, float y) => m.Y; }
    readonly RoundGround round = new(); Basis plain = Basis.Identity;
    /// <summary>For checks (tools/dev/fgame.sh far): how far the soles that stand are from the ball as it is drawn, in R: the highest, the lowest.</summary>
    public (float over, float under) Soles()
    {
        if (shown < 0) return default; var mv = movers[shown]; float up = -9, low = 9, r = Scale.X, k = Ball.K; for (int i = 0; i < mv.Rig.Limbs.Length && i < 4; i++)
        {
            var l = mv.Rig.Limbs[i]; if (!l.Walks || !mv.Feet[i].Down) continue; var v = mv.Pose.P[l.End] + System.Numerics.Vector3.Transform(l.Fore ? new System.Numerics.Vector3(0, -l.Home.Y, 0) : l.Ball, mv.Pose.Q[l.End]); var p = Transform * new Vector3(v.X, v.Y, v.Z);
            double x = p.X - Ball.At.X, z = p.Z - Ball.At.Y, y = p.Y - (ground?.HeightAt(m.X, m.Z, m.Y) ?? 0), h = k <= 0 ? y : System.Math.Sqrt(x * x + z * z + (y + 1.0 / k) * (y + 1.0 / k)) - 1.0 / k; float g = (float)(h / r); up = Mathf.Max(up, g); low = Mathf.Min(low, g);
        }
        return (up, low);
    }
    public Monster Whose => m;
    /// <summary>Every joint of the body that is shown, in the world: from them the interface knows where in the picture it stands (game/Ui/Outline.cs).</summary>
    public void Joints(List<Vector3> to) { if (shown < 0 || !IsVisibleInTree() || !bodies[shown].Node.Visible) return; var b = bodies[shown].Bones; var t = b.GlobalTransform; for (int i = b.GetBoneCount() - 1; i >= 0; i--) to.Add(t * b.GetBoneGlobalPose(i).Origin); }
    /// <summary>On the Earth as it is drawn, a ball (core/Body/RoundGround.cs).</summary>
    void Stand() { var (at, q) = round.Place(new System.Numerics.Vector3(placed.X, placed.Y, placed.Z)); Transform = new Transform3D(new Basis(new Quaternion(q.X, q.Y, q.Z, q.W)) * plain, new Vector3(at.X, at.Y, at.Z)); }
    FootShade foot; readonly Monster m; IGround ground; readonly Mover[] movers = new Mover[4]; readonly Body[] bodies = new Body[4]; int shown = -1; bool stumps; static readonly List<KaijuView> live = new();
    /// <summary>Its side of the fight; without it, that of the match.</summary>
    public Fighter Fighter;
    public Mover Mover => shown < 0 ? null : movers[shown];
    /// <summary>All monsters on show; and each bite that goes through something small: who, where, how large it was, what it was. For crumbs, sparks and sounds.</summary>
    public static IReadOnlyList<KaijuView> Live => live; public static event System.Action<Monster, Vector3, float, FoodKind> Chewed, Gulped; int chews, gulps;
    Entrance enter; float sulk; /* the body that comes ashore, while it does */ public Monster Coming => enter?.Ghost;
    /// <summary>The start of a match: it comes ashore in the picture (core/Body/Entrance.cs).</summary>
    public void Enter(World w) => enter = new Entrance(w, m);
    /// <summary>The body that is really shown for a monster: at the start of a match that is the one that comes ashore.</summary>
    public static Monster Seen(Monster m) { foreach (var v in live) if (v.m == m) return v.enter?.Ghost ?? m; return m; }
    /// <summary>1: the camera waits before it.</summary>
    public float Ahead => enter?.Ahead ?? 0;
    /// <summary>It roars of its own accord; a foot of it has come down while it only walks in the picture.</summary>
    public System.Action<Monster> Cried; public System.Action<Monster, Vector3> Trod;
    /// <summary>The match is over: the winner roars, who has lost without being swallowed hangs its head.</summary>
    public void Finale(bool won) { if (won) { Mover?.Cheer(2.8f); Cried?.Invoke(m); } else sulk = 1; }
    public Monster Of => m; Vector2 runs;
    /// <summary>Water still running down the hide (game/Fx/FxWet.cs): how much, 1 to 0. How wet it is and how high comes from the Mover.</summary>
    public void Run(float much, float dt)
    {
        var v = much > 0 ? new Vector2(much, runs.Y + dt) : Vector2.Zero; if (v == runs || shown < 0) return; runs = v; var it = bodies[shown]; foreach (var h in it.Hides) h.SetShaderParameter(Names.Of("runs"), v); if (it.Plain.TryGetValue("fur", out var coat)) coat.SetShaderParameter(Names.Of("runs"), v);
    }
    public KaijuView() { }
    public KaijuView(Monster monster) { m = monster; }
    /// <param name="g">what the feet stand on; without it the island of the match</param>
    public KaijuView(Monster monster, IGround g) { m = monster; ground = g; }
    /// <summary>For games that are not under Main (story, Survival, online, demos): the world it lives in.</summary>
    public KaijuView(Monster monster, World world) { m = monster; given = world; ground = new WorldGround(world.Island, world, monster); }
    /// <summary>For demos without a match: it stands on this island.</summary>
    public KaijuView(Monster monster, Island isle) { m = monster; ground = new WorldGround(isle); }
    /// <summary>One grown form of this monster in the scene, with the shapes of its face looked up once.</summary>
    sealed class Body { public Node3D Node; public Skeleton3D Bones; public KaijuPack Pack; public readonly List<ShaderMaterial> Hides = new(); public readonly Dictionary<string, ShaderMaterial> Plain = new(); public bool Own; public float Hurt, Edge; public readonly List<(int shape, MeshInstance3D mesh, int index)> Faces = new(); public float[] Sent; public readonly List<string> Plates = new(); public int Broken, Tip = -2, Tongue = -2; public bool Licks, Down; public Vector2 Water, Space; public float Lit; }
    public override void _Ready()
    {
        if (m.Species == Species.Ferrox) AddChild(jets = new FerroxJets());
        for (int i = m.Form; i < 4; i++) { var model = KaijuModel.Of(m.Species, i); movers[i] = new Mover(model.Rig, m.Species, (uint)m.Id + 1); bodies[i] = Make(model); }   // the grown forms too: nothing is loaded in play
        for (int i = 0; i < m.Form; i++) { movers[i] = movers[m.Form]; bodies[i] = bodies[m.Form]; }
    }
    Body Make(KaijuModel model)
    {
        var b = new Body(); b.Node = model.Body(out b.Bones, out b.Pack, b.Hides, b.Plain); b.Node.Visible = false; AddChild(b.Node); Fx.Body(b.Node); /* burnt ground is not painted on it */
        for (int k = 0; k < Mover.ShapeNames.Length; k++) foreach (var n in b.Pack.Pictures) { int i = n.FindBlendShapeByName(Mover.ShapeNames[k]); if (i >= 0) b.Faces.Add((k, n, i)); }
        foreach (var p in b.Pack.Parts) if (p.EndsWith("_broken")) b.Plates.Add(p[..^7]); b.Sent = new float[b.Faces.Count]; for (int i = 0; i < b.Sent.Length; i++) b.Sent[i] = b.Faces[i].Item2.GetBlendShapeValue(b.Faces[i].Item3); return b;
    }
    public override void _EnterTree() => live.Add(this);
    public override void _ExitTree() => live.Remove(this);
    /// <summary>It is to be seen: it lives, or is still on its way down the throat of the one that swallowed it (core/Body/Mover.Devour.cs).</summary>
    public bool Shows { get { if (m.Alive) { goneBy = null; return true; } if (goneBy == null) return false; if (IsInstanceValid(goneBy) && goneBy.m.Alive && goneBy.Mover is { } by && by.Dines(Mover)) return true; goneBy = null; return false; } }
    public Monster Who => m;
    KaijuView goneBy; static KaijuView ViewOf(Monster who) { foreach (var o in live) if (o.m == who) return o; return null; }
    /// <summary>Whoever is swallowed at once by the rules goes down in the picture all the same.</summary>
    public static void Gone(System.Collections.Generic.List<SimEvent> events, World w)
    {
        foreach (var e in events) { if (e.Kind != EventKind.Death || e.Actor < 0 || e.Target < 0 || e.Actor == e.Target || e.Actor >= w.Monsters.Count || e.Target >= w.Monsters.Count) continue; if (ViewOf(w.Monsters[e.Actor]) is { Mover: { } prey, shown: >= 0 } v && ViewOf(w.Monsters[e.Target]) is { Mover: { } eater, shown: >= 0 } by && v.enter == null && by.enter == null) { eater.Devours(prey); v.goneBy = by; } }
    }
    public void Draw(float blend, float dt)
    {
        ground ??= World() is World w ? new WorldGround(w.Island, w, m) : new Level();
        if (shown != m.Form) { if (shown >= 0) bodies[shown].Node.Visible = false; bodies[shown = m.Form].Node.Visible = true; }
        float r = Num.Lerp(m.PrevR, m.R, blend); var mv = movers[shown]; float nx = Num.Lerp(m.PrevX, m.X, blend), ny = Num.Lerp(m.PrevY, m.Y, blend), nz = Num.Lerp(m.PrevZ, m.Z, blend); Monster who = m; if (enter != null) { enter.Step(Mathf.Min(dt, 0.1f)); if (enter.Cries) { mv.Cheer(Entrance.Roars - 0.2f); Cried?.Invoke(m); } if (enter.Over) enter = null; else { who = enter.Ghost; (nx, ny, nz) = (who.X, who.Y, who.Z); } }
        ny += Buoy(ny, r, dt);
        /* a rival that is small in the picture gets a new pose only every second or fourth time; between them it is carried along as it is. Not while it fights, is held, falls or has just changed its form */
        owed += dt; if (!m.IsPlayer && enter == null && posed == shown && Saving && Every() is > 1 and var every && ++skipped < every) { placed += new Vector3(nx - lastX, ny - lastY, nz - lastZ); round.Set(Ball.K, Ball.Held, Ball.At.X, Ball.At.Y, nx, nz, r); Stand(); (lastX, lastY, lastZ) = (nx, ny, nz); return; }
        dt = owed; owed = 0; skipped = 0; posed = shown; (lastX, lastY, lastZ) = (nx, ny, nz); Posed++; Fighter ??= World()?.Fights is { } b ? b[m.Id] : null;
        if (Fighter is { Victim: >= 0 } f && f.Attack != Attack.None) foreach (var o in live) if (o.m.Id == f.Victim && o.Mover != null) mv.Bites(o.Mover, m, f, o.Fighter);   /* the jaws go to the place they bite, and who is bitten knows it (core/Body/Mover.Grip.cs) */
        { KaijuView by = null; if (Fighter is { Holder: >= 0 } g) foreach (var o in live) if (o.m.Id == g.Holder && o.Fighter != null) by = o; if (goneBy != null) by = goneBy; mv.Bitten(by?.Mover, Fighter, by?.Fighter); if (by?.Mover is { Biting: >= 0 } bites && by.Fighter is { Torn: false }) Mark(bites.Biting, bites.Scale / Mathf.Max(0.01f, r)); else marking = -1; }
        { KaijuView eyed = null; float near = 16 * r + 12; foreach (var o in live) if (o != this && o.m.Alive && o.Mover != null && !o.m.Unseen(m)) { float d = Mathf.Sqrt((o.m.X - m.X) * (o.m.X - m.X) + (o.m.Z - m.Z) * (o.m.Z - m.Z)) - 4 * o.m.R; if (Fighter?.Foe == o.m.Id) d *= 0.4f; if (d < near) { near = d; eyed = o; } } if (eyed != null) mv.Watch(eyed.Mover.PlaceOf(Part.Head)); }   // its eyes follow the nearest other one, its foe before all
        if (mv.Sea == null && World() is World wet) mv.Sea = (x, z) => wet.Sea.Height(x, z, wet.Time);
        if (m.IsPlayer && !mv.Dining && GetViewport().GetCamera3D() is { } lens0) { var here = new Vector3(nx, ny + r, nz); if (!lens0.IsPositionBehind(here)) { float right = lens0.UnprojectPosition(here).X < 0.5f * GetViewport().GetVisibleRect().Size.X ? 1 : -1; var way = lens0.GlobalBasis.X * right; mv.Free = way.X * Mathf.Cos(m.Yaw) - way.Z * Mathf.Sin(m.Yaw) >= 0 ? 1 : -1; } }   /* where there is more room beside it in the picture */
        mv.Droop = sulk; round.Flat = ground; round.Set(Ball.K, Ball.Held, Ball.At.X, Ball.At.Y, nx, nz, r); mv.Rolls = round.Rolls; mv.Update(who, round, nx, ny, nz, who.PrevYaw + Num.AngDiff(who.PrevYaw, who.Yaw) * blend, r, dt, Fighter); if (enter != null && mv.Landed != 0) Trod?.Invoke(m, new Vector3(nx, ny, nz));
        float left = Left(out var mouth); if (mv.Carried > 0) { left = 1; mouth = null; } var root = new Vector3(mv.Root.X, mv.Root.Y, mv.Root.Z); if (left < 1 && mouth is Vector3 into) root = root.Lerp(into - Vector3.Up * 0.6f * r * left, Num.Smooth(1, 0.45f, left));   // down the throat
        plain = new Basis(Vector3.Up, mv.Yaw).Scaled(Vector3.One * r * left); if (mv.Carried > 0) { var (q, p) = (mv.CarryTurn, mv.CarryAt); plain = new Basis(new Quaternion(q.X, q.Y, q.Z, q.W)).Scaled(Vector3.One * r); root = new Vector3(p.X, p.Y, p.Z); } placed = root; Stand(); if (foot == null) AddChild(foot = new FootShade(m)); foot.Follow(new Vector3(nx, ny, nz), mv.Yaw, FootShade.Need > 0 ? ground.HeightAt(nx, nz, ny + 0.2f * r) : ny);
        var it = bodies[shown]; var body = it.Bones; Dress(it, mv); Flesh(it, mv); Throat(it, mv); Marks(it, mv, dt); var turn = mv.Pose.Turn; for (int i = 0; i < turn.Length; i++) { var q = turn[i]; body.SetBonePoseRotation(i, new Quaternion(q.X, q.Y, q.Z, q.W)); }
        var h = mv.Pose.Hips; body.SetBonePosePosition(mv.Rig.Hips, new Vector3(h.X, h.Y, h.Z));
        if (mv.Species == Species.Ferrox) { var k = mv.Rig.Rest[mv.Rig.Neck1] + mv.Pose.NeckShift; body.SetBonePosePosition(mv.Rig.Neck1, new Vector3(k.X, k.Y, k.Z)); }
        if (mv.Shrunk != null || it.Down) { it.Down = mv.Shrunk != null; for (int i = 0; i < turn.Length; i++) body.SetBonePoseScale(i, Vector3.One * (mv.Shrunk?[i] ?? 1)); }   /* going down a throat (core/Body/Mover.Swallow.cs) */
        if (mv.Lick != 1 || it.Licks) { it.Licks = mv.Lick != 1; if (it.Tongue == -2) it.Tongue = body.FindBone("tongue_1"); if (it.Tongue >= 0) body.SetBonePoseScale(it.Tongue, new Vector3(1, 1, mv.Lick)); }
        if (mv.Chews != chews) { chews = mv.Chews; var q = mv.ChewAt; Chewed?.Invoke(m, new Vector3(q.X, q.Y, q.Z), mv.ChewSize, (FoodKind)mv.ChewKind); }
        if (mv.Downs != gulps) { gulps = mv.Downs; var q = mv.MouthAt; Gulped?.Invoke(m, new Vector3(q.X, q.Y, q.Z), r, (FoodKind)mv.GulpKind); }
        if (m.Species == Species.Ferrox) jets.Draw(mv, Fighter?.DashT > 0 || rises, m.SpeedNow / r, m.In.Run, dt, m.R >= Ladder.Stages[4].From);
        if (Fighter != null && (Fighter.Parts.Missing > 0 || stumps)) Stumps(body, mv.Rig);
    }
    /// <summary>Who lies beaten in deep water floats on it: flat on its back at the depth of a swimmer it was out of sight, and nobody saw it end. For the picture only; the rules keep it where it was.</summary>
    float Buoy(float y, float r, float dt)
    {
        bool lies = enter == null && m.Alive && m.Depth > 1.2f * r && m.Depth < 1e8f && Fighter is { } f && (f.Down > 0 || f.Holder >= 0 && World()?.Fights?[f.Holder] is { Finish: Finish.Gnaw or Finish.Harvest }); float to = lies ? Mathf.Clamp(-0.42f * r - y, 0, 0.9f * r) : 0;
        /* FERROX holds his prey at the length of his arm, and swimming the arm was under water: he stands up on his jets for it, and what he holds comes with him */ rises = false; if (enter == null && m.Alive && Fighter is { } own) { if (Burns(own)) { rises = true; to = 0.8f * r; } else if (own.Holder >= 0 && World()?.Fights?[own.Holder] is { } holder && Burns(holder)) to = 0.8f * holder.M.R; }
        return buoy = to == 0 && buoy < 0.002f * r ? 0 : Num.Damp(buoy, to, 5, dt);
    }
    static bool Burns(Fighter f) => f.Attack == Attack.Seize && f.Phase == Phase.Hold && f.Finish == Finish.Harvest && f.M.Depth > 1.2f * f.M.R && f.M.Depth < 1e8f;
    /// <summary>0 to 1: the hero and the one it fights stand so near each other that their outlines run into one. Only for these two.</summary>
    const float EdgeLight = 0.42f;
    float Edge()
    {
        if (GetViewport()?.GetCamera3D() is not ChaseCamera { Fight: { Other: { Alive: true } foe } fight } || World() is not World w) return 0; Monster hero = null; if (m == foe) { foreach (var o in w.Monsters) if (o.IsPlayer && o != foe && (hero == null || o.Id == 0)) hero = o; } else if (m.IsPlayer) hero = m; if (hero == null) return 0;
        float x = foe.X - hero.X, z = foe.Z - hero.Z; return fight.Weight * Num.Smooth(2.4f, 1.5f, Mathf.Sqrt(x * x + z * z) / (foe.R + hero.R));
    }
    float buoy; bool rises;
    /// <summary>In the jaws of somebody it gets less and less (fight lane, core/Combat/Finishers.cs).</summary>
    float Left(out Vector3? mouth)
    {
        mouth = null; if (Fighter is { Holder: >= 0 } f) foreach (var o in live) if (o.m.Id == f.Holder && o.Fighter != null && o.Fighter.Victim == m.Id) { if (o.Fighter.Finish is Finish.None or Finish.Gulp or Finish.Smash && o.Mover != null) { var q = o.Mover.MouthAt; mouth = new Vector3(q.X, q.Y, q.Z); } return o.Fighter.Finish is Finish.Gnaw or Finish.Harvest ? 1 /* it loses parts, it does not shrink: Mover.Meals.cs */ : Brawl.Left(o.Fighter); } return 1;
    }
    Vector3 placed; float owed, lastX, lastY, lastZ, seen; int skipped, posed = -1; public static bool Saving = Main.Arg("everypose") == null; /// <summary>For measuring: how many poses were worked out.</summary>
    public static long Posed;
    /// <summary>A new pose every so many pictures: 2 from a tenth of the picture's height down, 4 from a twentieth.</summary>
    /* Behind the lens, with its shadow: four at a time too; a turn of the camera finds a pose a fifteenth of a second old. What it does is decided by the rules, sounds and dust of its steps come from there. */
    static readonly Herd.Eye view = new(); static ulong viewed; bool Off()
    {
        if (viewed != Engine.GetProcessFrames()) { viewed = Engine.GetProcessFrames(); if (GetViewport().GetCamera3D() is { } cam) view.Look(cam, 1e6f); else return false; } return view.Out(placed + Vector3.Up * m.R, 4 * m.R);
    }
    int Every() => goneBy != null || (seen < 20 && !Off()) || Fighter is { } f && (f.Attack != Attack.None || f.Holder >= 0 || f.Down > 0 || f.Stun > 0 || f.SweepT >= 0 || f.RayTime > 0 || f.Flying) || m.Air ? 1 : seen < 40 && !Off() ? 2 : 4;
    /// <summary>Where the light on DEEPMAW's stalk hangs (after Draw); null for the others.</summary>
    public Vector3? Lure() { if (shown < 0 || m.Species != Species.Deepmaw) return null; var b = bodies[shown]; if (b.Tip == -2) b.Tip = b.Bones.FindBone("x_lure_3"); return b.Tip < 0 ? null : b.Bones.GlobalTransform * b.Bones.GetBoneGlobalPose(b.Tip).Origin; }
    /// <summary>Face, broken plates, glow and how finely it is drawn. Writes only what has changed.</summary>
    void Dress(Body b, Mover mv)
    {
        if (GetViewport().GetCamera3D() is Camera3D eye) { float far = eye.GlobalPosition.DistanceTo(GlobalPosition) / Scale.X * Mathf.Tan(Mathf.DegToRad(eye.Fov) / 2) * 1.75f; int want = far < (m.IsPlayer ? 17 : 8) * (1 - (level > 0 ? 0.15f : 0)) ? 0 : far < 70 * (1 - (level > 1 ? 0.15f : 0)) ? 1 : 2; if (want != level) level = want; seen = far; bool own = eye is ChaseCamera c && c.Who == m; if (own != b.Own) { b.Own = own; foreach (var h in b.Hides) h.SetShaderParameter(Names.Of("own"), own ? 1f : 0f); foreach (var h in b.Plain.Values) h.SetShaderParameter(Names.Of("own"), own ? 1f : 0f); } } b.Pack.Lod(level);   // the height in the picture decides: the second stage below a quarter of it for a rival, an eighth for a player's own monster
        if (level < 2) for (int i = 0; i < b.Faces.Count; i++) { var (shape, mesh, index) = b.Faces[i]; float w = mv.Face[shape]; if (Mathf.Abs(b.Sent[i] - w) > 0.012f && mesh.Visible) mesh.SetBlendShapeValue(index, b.Sent[i] = w); /* kept here: asking the engine for every face in every picture cost more than setting them */ }
        int broken = Mathf.FloorToInt(mv.Broken * (b.Plates.Count + 0.99f)); while (b.Broken < broken && b.Broken < b.Plates.Count) b.Pack.Break(b.Plates[b.Broken++], true); while (b.Broken > broken) b.Pack.Break(b.Plates[--b.Broken], false);
        if (Mathf.Abs(b.Lit - mv.Charge) > 0.01f || mv.Charge == 0 && b.Lit != 0) { b.Lit = mv.Charge; foreach (var h in b.Hides) h.SetShaderParameter(Names.Of("charge"), b.Lit); }
        var wet = new Vector2(Mathf.Snapped(mv.Wet, 0.02f), mv.WetLine); if (Mathf.Abs(b.Water.X - wet.X) > 0.015f || wet.X > 0.5f && Mathf.Abs(b.Water.Y - wet.Y) > 0.03f) { b.Water = wet; foreach (var h in b.Hides) h.SetShaderParameter(Names.Of("water"), wet); if (b.Plain.TryGetValue("fur", out var coat)) coat.SetShaderParameter(Names.Of("water"), wet); }
        { var far = Far(); if (Mathf.Abs(b.Space.X - far.X) > 0.004f || Mathf.Abs(b.Space.Y - far.Y) > 0.004f || far == Vector2.Zero && b.Space != far) { b.Space = far; foreach (var h in b.Hides) h.SetShaderParameter(Names.Of("space"), far); if (b.Plain.TryGetValue("fur", out var coat)) coat.SetShaderParameter(Names.Of("space"), far); } }
        { float e = Edge(); if (Mathf.Abs(e - b.Edge) > 0.03f || e == 0 && b.Edge != 0) { b.Edge = e; var hue = Fx.Hue(m.Species); foreach (var h in b.Hides) h.SetShaderParameter(Names.Of("grip_rim"), new Vector3(hue.R, hue.G, hue.B) * EdgeLight * e); } }
        if (Mathf.Abs(b.Hurt - mv.Wounds) > 0.006f || mv.Wounds == 0 && b.Hurt != 0) { b.Hurt = mv.Wounds; foreach (var h in b.Hides) h.SetShaderParameter(Names.Of("hurt"), b.Hurt); }
    }
    /// <summary>The form of space (shaders/kaiju_space.gdshaderinc): how far it is, from the size of a continent to where the air ends; how far the cracks have opened, near the end of the way and in the hero's last seconds.</summary>
    Vector2 Far()
    {
        if (Showing is { } set) return set; if (m.R < Ladder.Stages[3].From) return Vector2.Zero; float r = Mathf.Log(m.R); float Log(float x) => Mathf.Log(x); var w = World(); float to = Ladder.Stages[^1].To, end = Num.Smooth(Log(to * 0.12f), Log(to), r);
        if (w?.Isles?.Skies is { } sky && m.R >= Ladder.Stages[4].From) end = Mathf.Max(end, 0.8f * Num.Smooth(0.60f, 0.80f, sky.Eaten)); if (w?.Match?.Finale is { } f && f.Who == m) end = Mathf.Max(end, Num.Smooth(-0.5f, 1.6f, f.T));
        return new(Num.Smooth(Log(Ladder.Stages[3].From * 1.5f), Log(Ladder.Stages[4].From * 1.2f), r), 0.9f * end);
    }
    /// <summary>For the picture tools: this and nothing else.</summary>
    public static Vector2? Showing;
    readonly Vector4[] softAt = new Vector4[Mover.Softs], softBy = new Vector4[Mover.Softs], softLate = new Vector4[Mover.Softs]; bool soft;
    /// <summary>Belly, throat, thighs and flanks to the skin and the fur, while they move and are near enough to be seen.</summary>
    void Flesh(Body b, Mover mv)
    {
        bool on = mv.Wobble > 0.001f && level == 0; if (!on && !soft) return; soft = on; for (int i = 0; i < Mover.Softs; i++) { var a = mv.SoftAt[i]; var y = mv.SoftBy[i]; var z = mv.SoftLate[i]; softAt[i] = new(a.X, a.Y, a.Z, a.W); softBy[i] = new(y.X, y.Y, y.Z, y.W); softLate[i] = new(z.X, z.Y, z.Z, z.W); }
        using Variant at = softAt, by = softBy, late = softLate; /* wrapped once for all materials and let go at once: left to the finalizers these were nine tenths of all handles of a match */
        void Give(ShaderMaterial h) { h.SetShaderParameter(Names.Of("fleshy"), on ? 1f : 0f); if (!on) return; h.SetShaderParameter(Names.Of("flesh_at"), at); h.SetShaderParameter(Names.Of("flesh_by"), by); h.SetShaderParameter(Names.Of("flesh_late"), late); } foreach (var h in b.Hides) Give(h); if (b.Plain.TryGetValue("fur", out var fur)) Give(fur);
    }
    /// <summary>Where teeth have closed on it: at most three, the oldest gives way. Each follows its place of the skin and heals in a minute and a half.</summary>
    readonly (int Spot, float Size, float Age, int Form)[] marks = new (int, float, float, int)[3]; readonly Vector4[] markAt = new Vector4[3]; Vector3 markOn; int marking = -1, nextMark; bool marked;
    void Mark(int spot, float size) { if (marking >= 0) return; marking = nextMark++ % 3; marks[marking] = (spot, Mathf.Clamp(0.30f * size, 0.10f, 0.55f), 0.001f, shown); }
    void Marks(Body b, Mover mv, float dt)
    {
        bool any = false; for (int i = 0; i < 3; i++) { ref var q = ref marks[i]; if (q.Age <= 0) { markOn[i] = 0; continue; } q.Age += dt; if (q.Age > 90 || q.Form != shown || !m.Alive) { q.Age = 0; markOn[i] = 0; continue; } any = true; var p = mv.Spot(q.Spot); markAt[i] = new(p.X, p.Y, p.Z, 1 / q.Size); markOn[i] = Num.Smooth(0, 0.12f, q.Age) * (1 - Num.Smooth(50, 90, q.Age)); }
        if (!any && !marked || level > 1 && any == marked) return; marked = any; using Variant at = markAt; foreach (var h in b.Hides) { h.SetShaderParameter(Names.Of("teeth_on"), markOn); if (any) h.SetShaderParameter(Names.Of("teeth_at"), at); }
    }
    bool cut, swells;
    /// <summary>Cut off at the lips of the one that swallows it; the swelling in the throat of the one that swallows (shaders/kaiju_swallow.gdshaderinc).</summary>
    void Throat(Body b, Mover mv)
    {
        bool c = mv.Lips.W > 0, s = mv.Lump.W > 0; if (!c && !cut && !s && !swells) return; bool lips = c || cut, lump = s || swells; cut = c; swells = s; var l = new Vector4(mv.Lips.X, mv.Lips.Y, mv.Lips.Z, mv.Lips.W); var i = new Vector3(mv.Into.X, mv.Into.Y, mv.Into.Z); var u = new Vector4(mv.Lump.X, mv.Lump.Y, mv.Lump.Z, mv.Lump.W);
        void Give(ShaderMaterial h) { if (lips) { h.SetShaderParameter(Names.Of("lips"), l); h.SetShaderParameter(Names.Of("into"), i); } if (lump) h.SetShaderParameter(Names.Of("lump"), u); } foreach (var h in b.Hides) Give(h); foreach (var h in b.Plain.Values) Give(h); if (b.Pack.Shade != null) Give(b.Pack.Shade);
    }
    int level; FerroxJets jets;
    /// <summary>What is torn off is drawn in to a stump; it grows out again from there.</summary>
    void Stumps(Skeleton3D body, Rig rig)
    {
        var p = Fighter.Parts; stumps = p.Missing > 0; void Size(int bone, Part part) { if (bone < 0) return; float k = 1 - Num.Smooth(0, 0.95f, p.Lost(part)); body.SetBonePoseScale(bone, Vector3.One * Mathf.Max(0.02f, k)); }
        Size(rig.Neck2, Part.Head); Size(rig.Limbs[0].Lower, Part.LegL); Size(rig.Limbs[1].Lower, Part.LegR); Size(rig.Limbs[2].Lower, Part.ArmL); Size(rig.Limbs[3].Lower, Part.ArmR); if (rig.Tail.Length > 2) Size(rig.Tail[2], Part.Tail);
    }
    World World() { if (given != null) return given; for (Node n = GetParent(); n != null; n = n.GetParent()) if (n is Main main) return main.World; return null; }
}
