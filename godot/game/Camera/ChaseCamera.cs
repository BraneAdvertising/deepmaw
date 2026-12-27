using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Follows the hero from behind and above; the arm grows with it (web: updateCamera in js/game.js). Footsteps and landings shake it by their size.</summary>
public partial class ChaseCamera : Camera3D
{
    Monster who; readonly RandomNumberGenerator rnd = new();
    /// <summary>The angle of view for what is set as "Field of view" (62 without a word). See EyeArm.Tele.</summary>
    public static float Lens(float set) => set - 18;
    public float Yaw, Pitch = 0.2f, Zoom = 1; readonly Core.Play.EyeArm hold = new(); float arm, shake, room = 1, dip, think, swing, lift, toSwing, toLift, aside, hand = 1; public float Arm => arm; /* how much of the arm the walls leave, 0 to 1 */ public float Room => room; public Vector2 Turned => new(swing, lift); public Monster Who => who;
    /// <summary>0..1: it stands before the one it follows instead of behind (entrance, end of a match); steering is not touched. Round: which way it goes there, 1 or -1.</summary>
    public float Ahead, Round = 1; Vector3 target; bool first = true;
    /// <summary>Set by scenes other than Main (online).</summary>
    public Island Ground;
    /// <summary>The world and the fight, for the duel view, in scenes other than Main.</summary>
    public World Scene; public Core.Combat.Brawl Fights;
    /// <summary>The houses it must not stand in; Main's own without this.</summary>
    public Town Houses;
    /// <summary>What it must not stand in where that is more, or less, than the town's houses (story).</summary>
    public Func<float, float, float, bool> Shut; bool Solid(Town t, float x, float y, float z) => Shut != null ? Shut(x, y, z) : t.Solid(x, y, z);
    /// <summary>Monsters and cars that may stand in the way, in scenes other than Main.</summary>
    public World Around;
    /// <summary>Stands aside in a fight (fight lane).</summary>
    public readonly FightView Fight = new();
    float narrow = 1; Town fences;
    /// <summary>Houses give way before it.</summary>
    public bool Yielding { get; private set; }
    /// <summary>Where the eye stands, without the shaking of the ground: from here the heat ray is aimed (AimRing, fight lane).</summary>
    public Vector3 Eye { get; private set; } public bool Set => !first; public World Stage => (GetParent() as Main)?.World ?? Scene ?? Around; public Core.Combat.Brawl Fight0 => Fights ?? Stage?.Match?.Brawl as Core.Combat.Brawl ?? Stage?.Fights;
    public ChaseCamera() { }
    /// <summary>Follows somebody else from now on: whoever is out of an online match watches the others.</summary>
    public void On(Monster m) { if (m == null || m == who) return; who = m; first = true; }
    /// <summary>Goes over to somebody else without a cut.</summary>
    public void Over(Monster m) => who = m;
    /// <summary>The next picture stands where it belongs at once.</summary>
    public void Cut() => first = true;
    /// <summary>How often something of the sea has bitten the one it follows.</summary>
    public int Mauls { get; private set; }
    public ChaseCamera(Monster m) { who = m; Yaw = m.Yaw; Fov = Lens(62); ProcessPriority = 10; }

    public override void _ExitTree() => RenderingServer.GlobalShaderParameterSet(Names.Of("kaiju_arm"), 0f);
    public void Apply(List<SimEvent> events)
    {
        foreach (var e in events)
            if (e.Actor == who.Id && e.Kind == EventKind.Step && who.R > 2.5f) shake = Math.Max(shake, 0.012f * Num.Smooth(2.5f, 20, who.R) * Soft(who.R));   /* a giant treads softly for itself: the ground would jump by hundreds of metres */
            else if (e.Actor == who.Id && e.Kind == EventKind.Splash && e.Size > 1.25f * who.R) shake = Math.Max(shake, 0.022f * Math.Min(2, e.Size / who.R) * Soft(who.R));
            else if (e.Target == who.Id && e.Kind == EventKind.Maul) { shake = Math.Max(shake, 0.05f); Mauls++; }   // jaws from below
            else if (e.Actor == who.Id && e.Kind == EventKind.Land) shake = Math.Max(shake, 0.03f * Math.Min(1.5f, e.Size / who.R) * Soft(who.R));
    }
    /// <summary>How much of a shake is left for one of this size: all in the town, a tenth from R 150 on (at R 300 an island torn out moved the ground by 16 points), nothing from R 1500 on.</summary>
    static float Soft(float r) => (1 - 0.9f * Num.Smooth(60, 150, r)) * (1 - Num.Smooth(300, 1500, r));
    /// <summary>Where the eye stands without the shaking: the bend of the Earth and the height of the clouds go by it, or they would shake along.</summary>
    public Vector3 Steady => GlobalPosition - jar;
    /// <summary>The ground jumps (a tower comes down): 0 to 1.</summary>
    public void Jolt(float k) => shake = Math.Max(shake, 0.022f * k);
    /// <summary>For the test player, who has no mouse: looks slowly towards the nearest rival, or where the hero walks.</summary>
    public void Watch(World w, float dt)
    {
        Monster foe = null; float bd = 12 * who.R + 30; foreach (var m in w.Monsters) if (m != who && m.Alive) { float d = MathF.Sqrt((m.X - who.X) * (m.X - who.X) + (m.Z - who.Z) * (m.Z - who.Z)); if (d < bd) { bd = d; foe = m; } }
        Yaw += Num.AngDiff(Yaw, foe != null ? MathF.Atan2(foe.X - who.X, foe.Z - who.Z) : who.Yaw) * (1 - MathF.Exp(-2 * dt));
    }
    /// <summary>A giant among low houses: they stay as they are (HouseWindows.cs: cut open they look like black boxes), but the eye looks a little more steeply over their roofs, or they hid its legs and half its body. Slowly, over two seconds.</summary>
    float steep, overs; bool roofs; readonly int[] blocks = new int[48];
    void Over(Vector3 p, float r, float dt)
    {
        if ((overs -= dt) <= 0)
        {
            overs = 0.3f; roofs = false; if (r is > 10 and < 60 && Yielding && !who.Air && Stage?.Town is { } t) { float bx = -MathF.Sin(Yaw), bz = -MathF.Cos(Yaw); for (float k = 1.2f; k < 4 && !roofs; k += 0.9f) { int n = t.Near(p.X + bx * k * r, p.Z + bz * k * r, 0.8f * r, blocks); for (int i = 0; i < n && !roofs; i++) { var b = t.Buildings[blocks[i]]; float top = (b.Y + b.H - p.Y) / r; roofs = b.Down <= 0 && top > 0.35f && top < 1.6f; } } }
        }
        steep = first ? roofs ? 1 : 0 : Mathf.MoveToward(steep, roofs && Pitch > -0.05f ? 1 : 0, 0.5f * dt);
    }
    /// <summary>The eye at a meal (core/Play/MealEye.cs): round to the side to which the head turns with what it has in its jaws. Yaw, by which he walks, is not touched.</summary>
    readonly Core.Play.MealEye meal = new(); Core.Body.Mover body; Vector3 bite; public bool Tableside => meal.Out; static readonly bool plain = Main.Arg("mealeye") == "0"; /* for pictures without it */
    void Dine(float r, float dt)
    {
        body = null; var live = KaijuView.Live; for (int i = 0; i < live.Count && body == null; i++) if (live[i].Of == who) body = live[i].Mover; if (first) meal.Cut();
        bool may = body != null && !plain && !Ui.UiSettings.LessMotion && Shut == null && Ahead <= 0 && Fight.Weight < 0.02f && who.Alive && !who.Air && !who.Space && dip < 0.01f && !who.Powers.Active(Power.Ray); if (may && Stage is { } w) if (w.Time < 1) may = false; /* what it stood on when the match began */ else foreach (var m in w.Monsters) if (m != who && m.Alive && m.R > 0.4f * r) { float dx = m.X - who.X, dz = m.Z - who.Z, near = 14 * r + 6 * m.R; if (dx * dx + dz * dz < near * near) { may = false; break; } }
        float mx = who.X - who.PrevX, mz = who.Z - who.PrevZ; meal.Step(who.Meals, who.Ate.Kind, (FoodKind)who.Ate.Kind is FoodKind.Person or FoodKind.Car or FoodKind.Truck or FoodKind.Police or FoodKind.Tank or FoodKind.Tree or FoodKind.Lamp /* what is drawn in its hands and jaws */ ? who.Ate.Size / r : 0, body?.Free ?? 1, body is { Dining: true }, MathF.Sqrt(mx * mx + mz * mz) * 60 / r, Yaw, Num.AngDiff(Yaw, who.Yaw), may, dt);
        if (body != null) { var q = body.MouthAt; var m = new Vector3(q.X - who.X, q.Y - who.Y, q.Z - who.Z) / r; bite = meal.Middle > 0 ? bite.Lerp(m, 1 - MathF.Exp(-4 * dt)) : m; } /* the head nods and shakes: the eye does not */
    }
    public void Follow(float blend, float dt)
    {
        float r = Num.Lerp(who.PrevR, who.R, blend); var p = new Vector3(Num.Lerp(who.PrevX, who.X, blend), Num.Lerp(who.PrevY, who.Y, blend), Num.Lerp(who.PrevZ, who.Z, blend));
        /* houses between the two get a window (City/HouseWindows.cs): the eye goes through walls and never moves for one. Only a story that builds its own walls (Shut) still has the old way */ Yielding = Shut == null && HouseView.Yields(Stage); Fight.Walls = !Yielding;
        Fight.Follow((GetParent() as Main)?.World ?? Scene, Fights, who, Yaw, Core.Play.EyeArm.Frame(r) * Zoom, dt);
        Dine(r, dt); Over(p, r, dt); if (first) hold.Cut(); hold.Step(r, Zoom * meal.Zoom * (1 - 0.35f * Num.Smooth(0.25f, 1.1f, -Pitch)) /* looking steeply up: the player's own doing, like the zoom */ * (1 - 0.3f * dip) /* in the haze under water it was a shadow */, Fight.Far * (1 - (who.Species switch { Species.Deepmaw => 0.2f, Species.Skritch => 0.27f, _ => 0.32f }) * (Afloat(first ? 0 : Num.Damp(afloat, who.Depth > (afloat > 0.5f ? 0.8f : 1.1f) * r && who.Sunk < 0.3f * r && !who.Air && !who.Space ? 1 : 0, 1.5f, dt), r) /* a giant among islands wades, swims and leaps by turns: from 300 ft on the eye went in and out by a fifth at every shore */)) /* a swimmer shows only half of itself: nearer, as slowly as in a fight; as a zoom it pumped by 24 % a second along the shore */ * (1 - 0.24f * Fight.Close) * (1 + 0.4f * who.Burst) /* a leap out of the deep: it draws back to show all of it */, dt); arm = hold.Arm; float yaw = Yaw + meal.Swing + Fight.Swing * (1 - Ahead) + Round * 2.75f * Ahead, tilt = Num.Lerp(Math.Max(Pitch, -0.25f) /* only the ray looks up more steeply: then the eye stays low and turns, below */, 0.1f, Ahead) - 0.32f * Num.Smooth(0, 1, dip) * (1 - Ahead) + 0.13f * Num.Smooth(0, 1, steep) * (1 - aside) * (1 - Ahead) /* under water it stands a little lower than the monster and looks up: the light and the waves from below, and the monster dark against them, not black on black */; bool start = first;
        drift = first ? Fight.Shift : drift.MoveToward(Fight.Shift, 0.3f * r * dt); /* the point between two fighters lies up to 1.3 R ahead: when the fight ended it sprang back, and the world with it */ var goal = p + Vector3.Up * (1.35f + Fight.Lift * Fight.Ends /* what is heaved up at the end of a fight stands in the picture */) * r + drift + Fight.Punch; target = first ? goal : target.Lerp(goal, 1 - MathF.Exp(-12 * dt)); { var late = target - goal; float far = late.Length(); if (far > 0.3f * r) target = goal + late * (0.3f * r / far); /* a dash left it 0.7 R behind, and the hero shrank */ } first = false; fences = Houses ?? (GetParent() as Main)?.World.Town; var town = Yielding ? null : fences; Find(town, yaw, tilt, r, start ? 0 : dt); if (start) { swing = toSwing; lift = toLift; }
        var dir = Way(yaw + swing, tilt + lift);
        // a house between the hero and the eye: come closer at once, go back slowly
        float open = Free(town, target, dir), had = room; var seat = target + dir * arm * room; bool shut = InHouse(town, seat, r);
        /* a wall between the two, but the eye itself stands free: small corners pass, and the eye has time to go round or over (Find). Only when that does not help it comes nearer. An eye in a wall or a room comes out at once */
        cover = start || open >= room - 0.02f ? 0 : cover + dt; bool wait = !start && !shut && cover > 0 && cover < (toSwing != 0 || toLift != 0 ? 1.6f : 0.7f); float free = wait ? room : Math.Max(Least(r), open); hold.Walls(start ? free : MathF.Max(free, room * (1 - 0.15f * dt)) /* without haste: that it never stands in a wall is seen to below (slide) */, dt, start); room = hold.Room; var pos = target + dir * arm * room;
        // while it breathes fire the eye goes over a shoulder, and the point it looks at goes along: the ray is seen beside the head and one still aims the same way
        bool fire = who.Alive && who.Powers.Active(Power.Ray); aside = Num.Damp(aside, fire ? 1 : 0, fire ? 7 : 2, dt); if (aside > 0.01f) { var right = new Vector3(-MathF.Cos(yaw), 0, MathF.Sin(yaw)); if (town != null || Shut != null) { bool fresh = aside < 0.1f; if (fresh) { var q = pos + right * 3 * r; hand = Solid(town, q.X, q.Y, q.Z) ? -1 : 1; } float way = 1; for (float k = 3.2f; k > 0; k -= 0.4f) { var o = pos + right * hand * k * r + Vector3.Up * 0.8f * r; if (Solid(town, o.X, o.Y, o.Z)) way = MathF.Max(0, k - 0.6f) / 3.2f; } narrow = fresh ? way : Num.Damp(narrow, way, way < narrow ? 14 : 1.5f, dt); /* all the while: when the aim turns, houses come between */ /* a street too narrow: nearer to its back, never in a house */ } bool broad = who.Species is Species.Ferrox or Species.Gormaul; /* wide shoulders hid the ray and whom it hits (fight lane) */ var by = narrow * right * hand * (broad ? 3.1f : 2.2f) * r + Vector3.Up * (broad ? 1.1f : 0.8f) * r; look = aside * by; pos += look; pos = target + (pos - target).Normalized() * arm * room; /* round the hero, not away from it: the step aside made the way 23 % longer in a second */ } else look = Vector3.Zero;
        /* the last word: blows, falls, a dash and the way back from a fight are each limited, but add up (36 % in a second after a knock-down). Whatever it was, the hero goes away from the eye by 10 % a second at most; only the player's own zoom is free, and what the arm itself takes for his growth (hold.Base): held to metres, he swelled in the picture whenever he grew faster, and shrank after it */
        { var ahead = p + Vector3.Up * 1.35f * r - pos; float away = ahead.Length(); ahead /= Math.Max(away, 1e-3f); float own = hold.Key * hold.Base, most = deep * MathF.Exp(0.10f * dt) * own; if (!start && deep > 0 && away > most) { pos += ahead * (away - most); away = most; }
          float least = deep * MathF.Exp(-Core.Play.EyeArm.Nearer * dt) * own * Math.Min(1, room / had); if (!start && deep > 0 && away < least) { var back = pos - ahead * (least - away); if (!Solid0(town, back)) { pos = back; away = least; } } /* and nearer by 5 % at most, unless a wall stands there */ deep = MathF.Max(0.1f * r, away) / own; }
        float ground = (Ground ?? GetParent<Main>().World.Island).HeightAt(pos.X, pos.Z), over = 0.06f * arm + 0.1f; bool dives = who.Hidden || who.In.Down && who.Sunk > 0.2f * r && who.Depth > 2.2f * r; dip = start ? who.Hidden ? 1 : 0 : Num.Damp(dip, dives ? 1 : who.Sunk > 0.6f * r ? dip : 0, dives ? 4 : 4, dt); /* with him as he goes down, not after he is gone */ /* it follows a diver down, and stays over the water else */ float keep = Math.Max(ground, 0) + over, below = Math.Max(ground + over, Math.Min(pos.Y, -0.5f * r));
        loose = start ? who.Space ? 1 : 0 : Num.Damp(loose, who.Space ? 1 : 0, 1.5f, dt);   /* in space there is no ground and no sea to stay above; the change takes a second or two, or the eye would jump */
        pos.Y = Num.Lerp(Num.Lerp(Math.Max(pos.Y, keep), below, Num.Smooth(0, 1, dip)), pos.Y, loose);
        /* the last word on houses: out of a wall or a room by the shortest step there is, whichever way; what it was moved stays and lets go slowly. So it slides along a wall instead of flickering at its edge */
        if (start) slide = Vector3.Zero; else { slide *= MathF.Exp(-0.5f * dt); if (slide.Length() < 0.02f * r) slide = Vector3.Zero; }
        Vector3 Out(float wide, Vector3 on)
        {
            var from = pos + slide; if (!InHouse(town, from + on, r, wide)) return slide; var outward = (from - target).Normalized(); var right = outward.Cross(Vector3.Up).Normalized(); Vector3 best = slide; float least = 1e9f;
            for (int k = 1; k <= 24 && least > 1e8f; k++) for (int w = 0; w < 9; w++)
                {
                    var way = w switch { 0 => Vector3.Up, 1 => right, 2 => -right, 3 => (Vector3.Up + outward).Normalized(), 4 => (Vector3.Up + right).Normalized(), 5 => (Vector3.Up - right).Normalized(), 6 => outward, 7 => (Vector3.Up - outward).Normalized(), _ => -outward }; var q = from + way * (0.15f * k * r); float d = (q - target).Length();
                    if (d < 2.4f * r || InHouse(town, q + on, r, wide)) continue; float cost = MathF.Abs(MathF.Log(d / (from - target).Length())); if (cost < least) { least = cost; best = q - pos; }   /* of equally near ones that which keeps the distance */
                }
            return best;
        }
        /* in good time and softly, by where it will be in a third of a second and with room to spare; at once only when it would stand in the wall now */
        if (!start && (town != null || Shut != null)) slide = slide.MoveToward(Out(0.7f, new Vector3(who.Vx, 0, who.Vz) * 0.35f), 5 * r * dt); slide = Out(0.25f, Vector3.Zero);
        pos += slide;
        /* the monster stands in the middle of the height: under the captions, above the row of powers. Out of the sea it leaps upright, twice as tall: the eye looks higher then */ up = Num.Damp(up, Ahead > 0.01f ? 0 : 1, 3, start ? 10 : dt); leaps = Num.Damp(leaps, who.Air && who.Depth > 1.3f * r ? 1 : 0, 5, start ? 10 : dt); var under = Vector3.Up * 0.9f * r * leaps * up; /* and past its shoulder: from straight behind, its back hid what it goes for */ { beside = start ? 1 : Mathf.MoveToward(beside, 1 - Fight.Weight, 0.3f * dt) /* slowly: it changes the distance by itself, after the limits above */; float s = 1.1f * r * up * (1 - aside) * beside; var past = new Vector3(-MathF.Cos(yaw), 0, MathF.Sin(yaw)) * s; pos += past; under += past; if (dip < 0.01f && loose < 0.01f) pos.Y = Math.Max(pos.Y, Math.Max((Ground ?? GetParent<Main>().World.Island).HeightAt(pos.X, pos.Z), 0) + 0.5f * over); }
        if (dip > 0.01f) { float lift = Math.Clamp(-0.5f * r - pos.Y, 0, 1.0f * r) * Num.Smooth(0, 1, dip) * (1 - aside) * up; pos.Y += lift; under += Vector3.Up * 0.75f * lift; }   /* under water it looks over the tail: that swung through the middle of the picture */
        Eye = pos; var at = (target + look + under).Lerp(pos - Way(Yaw, Pitch) * arm, aside * (1 - Ahead)); /* breathing fire it looks exactly along Yaw and Pitch */
        if (meal.Middle > 0) { var along = (at - pos).Normalized(); var off = p + bite * r - pos; off = (off - along * off.Dot(along)) * 0.8f * meal.Middle; pos += off; at += off; }   /* the mouth in the middle third */
        shake = Num.Damp(shake, 0, 6, dt); jar = jar.Lerp(new Vector3(rnd.Randfn(), rnd.Randfn(), rnd.Randfn()) * shake * Ui.UiSettings.Shake * arm, 1 - MathF.Exp(-20 * dt)); pos += jar;   /* softly, and the point it looks at goes along (below): shaking the eye alone swung the whole view, 81 of 1080 points at R 300 */
        RenderingServer.GlobalShaderParameterSet(Names.Of("kaiju_arm"), Current ? arm : 0f);   /* who stands in the lens thins out: shaders/kaiju_lens.gdshaderinc */
        Near = Math.Max(Math.Clamp(0.05f * r, 0.03f, 2), 0.004f * r); Far = 9000 + 150 * r * (1 + 14 * Num.Smooth(6000, 90000, r)) /* above the air one sees as far as the planets */; LookAtFromPosition(pos, at + jar); if (Current) { var q = GlobalTransform.AffineInverse() * (p + Vector3.Up * 1.2f * r); float z = MathF.Max(0.1f * r, -q.Z); RenderingServer.GlobalShaderParameterSet(Names.Of("kaiju_mid"), new Vector4(q.X / z, q.Y / z, 0, 0)); Vector4 held = default; if (body is { Morsels: > 0 }) { int big = 0; for (int i = 1; i < body.Morsels; i++) if (body.Prey(i).Share > body.Prey(big).Share) big = i; ref readonly var e = ref body.Prey(big); var h = GlobalTransform.AffineInverse() * new Vector3(e.At.X, e.At.Y, e.At.Z); held = new Vector4(h.X, h.Y, h.Z, 1.5f * e.Size * MathF.Max(1, e.Big)); } RenderingServer.GlobalShaderParameterSet(Names.Of("kaiju_meal"), held); } if (((GetParent() as Main)?.World ?? Scene) is { } now) EyeLog.Put(this, who, now, blend);
    }
    /// <summary>The eye goes round the hero by so many radians a second at most: it raced at 11 and one lost one's bearings.</summary>
    const float Turn = 1.8f; float Afloat(float k, float r) => (afloat = k) * (1 - Num.Smooth(18, 45, r));
    float cover, chosen, up = 1, beside = 1, leaps, afloat; Vector3 slide; /* how far houses have moved the eye, metres */ public float Slid => slide.Length();
    /// <summary>In a wall or a room (Town.Within), or so near to one that the lens would look into it.</summary>
    bool InHouse(Town t, Vector3 q, float r, float wide = 0.25f) { if (Shut != null) return Shut(q.X, q.Y, q.Z); if (t == null) return false; float d = wide * MathF.Min(r, 6); return t.Within(q.X, q.Y, q.Z) || t.Within(q.X + d, q.Y, q.Z) || t.Within(q.X - d, q.Y, q.Z) || t.Within(q.X, q.Y, q.Z + d) || t.Within(q.X, q.Y, q.Z - d); }
    bool Solid0(Town t, Vector3 q) => (t != null || Shut != null) && Solid(t, q.X, q.Y, q.Z);
    float deep; Vector3 look, drift, jar; float loose;
    static Vector3 Way(float yaw, float pitch) { float c = MathF.Cos(pitch); return new Vector3(-MathF.Sin(yaw) * c, MathF.Sin(pitch), -MathF.Cos(yaw) * c); }
    /// <summary>The shortest arm that still stands outside the hero's own head and spikes.</summary>
    float Least(float r) => Math.Clamp(3.5f * r / arm, 0.3f, 0.8f);
    /* a hero in the middle of a house has walls on every side: those it stands in do not count */
    float Free(Town t, Vector3 from, Vector3 dir) { bool inside = InHouse(t, from, 0); if (t != null || Shut != null) for (int i = 1; i <= 16; i++) { var q = from + dir * arm * (i / 16f); if (!Solid(t, q.X, q.Y, q.Z)) inside = false; else if (!inside) return Math.Max(0, i - 1.6f) / 16f; } return 1; }
    /// <summary>0..1: how much another monster stands between the hero and an eye in that direction, or about the eye itself. A much smaller one does not count.</summary>
    float Crowded(Vector3 dir)
    {
        var w = (GetParent() as Main)?.World ?? Scene ?? Around; if (w == null) return 0; float most = 0;
        foreach (var o in w.Monsters)
        {
            if (o == who || !o.Alive || o.R < 0.25f * who.R || o.Hidden) continue; var q = new Vector3(o.X, o.Y + 1.15f * o.R, o.Z) - target; float at = q.Dot(dir), beside = (q - dir * arm).Length() / o.R; most = Math.Max(most, 0.4f * (1 - Num.Smooth(1.4f, 2.6f, beside))); /* right beside the lens it fills the picture, also when it hides nobody */ if (at < 0.25f * arm || at > arm + 1.5f * o.R) continue;
            float off = (q - dir * Math.Min(at, arm)).Length() / o.R; most = Math.Max(most, 1 - Num.Smooth(0.9f, 1.9f, off));
        }
        return most;
    }
    /// <summary>How much of a small body garden fences and large vehicles hide from an eye there: 1 if they stand before the feet, the middle and the head, 0 if at most one of them is hidden. They are too low, or too quick, to count as walls.</summary>
    float Boarded(Town t, Vector3 dir, float f, float r)
    {
        if (r > 2.5f) return 0; var eye = target + dir * arm * f; if (eye.Y > target.Y + 14) return 0; float reach = arm + 30; Span<bool> hid = stackalloc bool[3]; Vector3 Of(int k) => target + Vector3.Up * r * (k == 0 ? -0.9f : k == 1 ? -0.2f : 0.5f) - eye;
        /* buses, vans and lorries, standing or crawling: what drives past only thins out (shaders/street/lens.gdshaderinc), or the eye would swing with the traffic */
        var w = (GetParent() as Main)?.World ?? Scene ?? Around; if (w?.Crowd is { } g) for (int i = 0; i < g.Cars; i++)
            {
                byte kind = g.CarKind[i]; if (Crowd.Tall(kind) < 2 || MathF.Abs(g.Cv[i]) > 2.5f || MathF.Abs(g.Cx[i] - target.X) > reach || MathF.Abs(g.Cz[i] - target.Z) > reach || !w.Food.Alive[g.CarFood[i]]) continue; float s = MathF.Sin(g.Cyaw[i]), c = MathF.Cos(g.Cyaw[i]), half = Crowd.Half(kind) + 0.3f, wide = Crowd.Wide(kind) + 0.3f, top = g.Cy[i] + Crowd.Tall(kind) + 0.2f;
                for (int k = 0; k < 3; k++) { if (hid[k]) continue; var b = Of(k); for (int j = 0; j < 14; j++) { var q = eye + b * (j / 14f); if (q.Y > top) continue; float dx = q.X - g.Cx[i], dz = q.Z - g.Cz[i]; if (MathF.Abs(dx * s + dz * c) < half && MathF.Abs(dx * c - dz * s) < wide) { hid[k] = true; break; } } }
            }
        if (t != null) foreach (var q in t.Edge.Boards)
        {
            if (MathF.Abs(q.X0 - target.X) > reach || MathF.Abs(q.Z0 - target.Z) > reach || t.Buildings[q.House].Down > 0) continue; float top = t.Buildings[q.House].Y + Suburb.BoardsHigh, ex = q.X1 - q.X0, ez = q.Z1 - q.Z0;
            for (int k = 0; k < 3; k++) { if (hid[k]) continue; var b = Of(k); float n = b.X * ez - b.Z * ex; if (MathF.Abs(n) < 1e-5f) continue; float gx = q.X0 - eye.X, gz = q.Z0 - eye.Z, u = (gx * ez - gz * ex) / n, v = (gx * b.Z - gz * b.X) / n; if (u is > 0 and < 1 && v is > 0 and < 1 && eye.Y + b.Y * u < top) hid[k] = true; }
        }
        int all = (hid[0] ? 1 : 0) + (hid[1] ? 1 : 0) + (hid[2] ? 1 : 0); return all < 2 ? 0 : all / 3f;
    }
    /// <summary>Is the whole body seen from there, not only its middle?</summary>
    bool Sees(Town t, Vector3 dir, float f, float r) { if (t == null && Shut == null) return true; var eye = target + dir * arm * f; var side = dir.Cross(Vector3.Up).Normalized() * 1.2f * r; if (Solid(t, eye.X + side.X, eye.Y, eye.Z + side.Z) || Solid(t, eye.X - side.X, eye.Y, eye.Z - side.Z)) return false; /* right beside a wall, which would fill half the picture */ for (int k = -1; k <= 1; k += 2) for (int i = 1; i < 8; i++) { var q = (target + side * k).Lerp(eye, i / 8f); if (Solid(t, q.X, q.Y, q.Z)) return false; } return true; }
    /// <summary>With a wall close behind, coming closer would end inside the hero. Then the eye goes round to a side or up over the roofs, whichever is the smaller change, and comes back when there is room. Yaw, by which one steers and aims, is not touched.</summary>
    void Find(Town t, float yaw, float Pitch, float r, float dt)
    {
        if ((think -= dt) <= 0)
        {
            think = 0.15f; chosen -= 0.15f; float need = Math.Min(0.97f, Least(r) + Num.Lerp(0.34f, 0.24f, Num.Smooth(1.6f, 4, r))) /* a small one, with streets round it, looks for room sooner */, best = -1e9f, s0 = toSwing, l0 = toLift; var soon = target + new Vector3(who.Vx, 0, who.Vz) * 0.6f; /* where the hero will be: the way round begins before the house is there */ bool Bad(Vector3 d) => InHouse(t, target + d * arm, r) || InHouse(t, soon + d * arm, r); float Both(Vector3 d) => Math.Min(Free(t, target, d), Free(t, soon, d)); if (Both(Way(yaw, Pitch)) >= need && !Bad(Way(yaw, Pitch)) && Crowded(Way(yaw, Pitch)) < (s0 == 0 && l0 == 0 ? 0.25f : 0.1f) && Boarded(fences, Way(yaw, Pitch), 1, r) == 0) toSwing = toLift = 0;
            else for (int k = 0; k < 4; k++) for (int i = -3; i <= 3; i++)
                {
                    float s = i * 0.35f, l = Math.Clamp(Pitch + k * 0.34f, Pitch, Math.Max(Pitch, 1.35f)) - Pitch, f = Both(Way(yaw + s, Pitch + l)), v = (Bad(Way(yaw + s, Pitch + l)) ? -2 : 0) - 2.2f * Crowded(Way(yaw + s, Pitch + l)) - 2 * Boarded(fences, Way(yaw + s, Pitch + l), Math.Min(f, 1), r) + (f > 0.3f && Sees(t, Way(yaw + s, Pitch + l), Math.Min(f, 1), r) ? 0 : -1.5f) + 5 * Math.Min(f, need) + 0.4f * f - 0.55f * s * s - 1.3f * l * l /* a little of both rather than straight down */ - (chosen > 0 ? 1.4f : 0.35f) * (MathF.Abs(s - s0) + MathF.Abs(l - l0)) /* a side once taken is kept for a second, or it goes left, right and up in turn */; if (v > best) { best = v; toSwing = s; toLift = l; }
                }
            if (toSwing != s0 || toLift != l0) chosen = 1;
        }
        float quick = toSwing == 0 && toLift == 0 ? 1.8f : 5; 
        /* only another monster in the way makes it go round now, and that thins out before the lens: slowly, never faster than one can follow */ float most = Yielding ? 0.8f : Turn, turn = most * dt; swing += Math.Clamp(Num.Damp(swing, toSwing, quick, dt) - swing, -turn, turn); float rise = most * dt; lift += Math.Clamp(Num.Damp(lift, toLift, quick, dt) - lift, -rise, rise);
    }
}
