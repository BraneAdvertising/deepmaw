using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Deepmaw.Core.Sound;
using Godot;

namespace Deepmaw.Sounds;

/// <summary>What lasts and what nobody reports: rays and charges, houses that give way, the crowd and the traffic, sirens, how near the hunters are. Read from the world every picture; nothing here changes it.</summary>
public partial class SoundView
{
    /// <summary>The houses that break room by room; whoever owns them says so.</summary>
    public Breaking Houses;
    readonly List<Fall> falls = new(); Brawl brawl; float think, scare, honk; Vector3 crowdAt, trafficAt; float crowdNow, trafficNow; int turnP, turnC;

    void Listen(float dt)
    {
        var A = Around; brawl ??= world.Match?.Brawl as Brawl;
        if (brawl != null) foreach (var m in world.Monsters)
            {
                if (!m.Alive || brawl[m.Id] is not { } f) continue; Challenge(m, f); if (f.Beam.Lit) { Ray(m.Id, new Vector3(f.Beam.X, f.Beam.Y, f.Beam.Z), m.R, f.Beam.Level); if (f.Beam.Hit < 0) Burn(m, f.Beam); }
                if (f.Charge >= 0) { float u = Num.Clamp01(f.Charge / Tuning.AtomicCharge(m.R)); Hold("charge", m.Id, -30 + 12 * u, V(m), 2.5f, Mathf.Lerp(1, 0.6f, Hearing.Of(m.R)) * (0.85f + 0.3f * u), "Near", m.R); }
            }
        if (Houses != null)
        {
            foreach (var f in Houses.Falls) if (f.Rooms.Length >= 10 && !falls.Contains(f)) { falls.Add(f); Collapse(new Vector3(f.MidX, f.MidY, f.MidZ), f.Rooms.Length, false); }
            for (int i = falls.Count - 1; i >= 0; i--) { var f = falls[i]; if (!f.Landed && Houses.Falls.Contains(f)) continue; falls.RemoveAt(i); Collapse(new Vector3(f.MidX + 0.5f * f.DirX * f.Tall, f.Ground, f.MidZ + 0.5f * f.DirZ * f.Tall), f.Rooms.Length, true); }
        }
        if ((think -= dt) <= 0) { think = 0.2f; Neighbours(); }
        if (crowdNow > 0.03f && !A.Under) Hold("crowd", 0, -26 + Mathf.LinearToDb(MathF.Min(1, crowdNow)), crowdAt, 1.6f, 1, "Town"); if (trafficNow > 0.05f && !A.Under) Hold("engine", -1, -36 + Mathf.LinearToDb(MathF.Min(1, trafficNow)), trafficAt, 1.4f, 1.25f, "Town");
        Forces();
    }
    readonly int[] foes = new int[64]; readonly float[] roared = new float[64];
    /// <summary>Whoever goes for somebody says so, once and not again for a while; the winner of a fall as well.</summary>
    void Challenge(Monster m, Fighter f)
    {
        int i = m.Id & 63, foe = f.Foe + 1; if (foes[i] == foe) return; foes[i] = foe; if (foe > 0 && Who(f.Foe) is { Alive: true } o && MathF.Abs(o.X - m.X) + MathF.Abs(o.Z - m.Z) < 14 * MathF.Max(m.R, o.R)) Boast(m, 14);
    }
    void Boast(Monster m, float rest) { if (m == null || !m.Alive || roared[m.Id & 63] > now) return; roared[m.Id & 63] = now + rest * (0.8f + 0.5f * GD.Randf()); Roar(m); }
    /// <summary>The far end of a ray that meets a house or the ground: crumbs and the roar of what melts.</summary>
    void Burn(Monster m, in Beam b) { if (world.Town != null && world.Town.Paved(b.ToX, b.ToZ)) Play(impact, new Vector3(b.ToX, b.ToY, b.ToZ), MathF.Max(1, 0.4f * m.R), 0.35f); }

    /// <summary>Five times a second: who is afraid near the ear, which cars are held up, how close the hunters are, how much town is around.</summary>
    void Neighbours()
    {
        var A = Around; float far = 7 * arm, danger = 0; bool boss = false;
        foreach (var m in world.Monsters)
        {
            if (m == hero || hero == null || !hero.Alive || !m.Alive) continue; float d = MathF.Sqrt((m.X - hero.X) * (m.X - hero.X) + (m.Z - hero.Z) * (m.Z - hero.Z)), size = m.R / hero.R; if (size < 0.75f) continue;
            float near = 1 - Num.Smooth(12 * MathF.Max(m.R, hero.R), 40 * MathF.Max(m.R, hero.R), d); danger = MathF.Max(danger, near * Math.Clamp(0.4f + 0.5f * (size - 0.75f), 0.4f, 1)); boss |= size > 1.8f && near > 0.6f;
        }
        if (hero is { Alive: true })
        {
            if ((Army ?? world.Match?.Army) is { } army) { float guns = 0; foreach (var v in army.Units) if (v.Live && v.Target == hero.Id && v.Falling < 0) guns += v.Kind is Unit.Patrol or Unit.Eye ? 0.12f : 0.22f; danger = MathF.Max(danger, MathF.Min(0.85f, guns)); }
            if ((Sharks ?? world.Match?.Hunters) is { } sea) foreach (var h in sea.All) if (h.Live && h.Target == hero.Id && h.Mood != Chase.Flee) { danger = MathF.Max(danger, h.Mood is Chase.Tell or Chase.Rush ? 1 : 0.7f); boss |= h.Length > 16 * hero.R; }
            if (Police is { Level: > 0 } p) danger = MathF.Max(danger, MathF.Min(1, 0.25f + 0.13f * p.Level + (p.Eyes ? 0.2f : 0))); boss |= hero.R > 40 && Mood.Heat > 0.5f;   // a giant's fight is one of giants
        }
        if (hero != null) { A.Danger = danger; A.Boss = boss; } A.Stage = Ladder.StageOf(hero?.R ?? 1); A.Gale = world.Sea.Gale;
        if (world.Town is not { } town) { A.Town = A.Street = 0; crowdNow = trafficNow = 0; return; }
        int stand = 0, c0 = Town.ColAt(ear.X), r0 = Town.RowAt(ear.Z); for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) if (town.At(c0 + i, r0 + j) != 0) stand++; float up = ear.Y - MathF.Max(0, world.Island.HeightAt(ear.X, ear.Z)); A.Town = Num.Lerp(A.Town, stand / 9f, 0.15f); A.Street = Num.Lerp(A.Street, stand >= 5 ? 1 - Num.Smooth(18, 70, up) : 0, 0.3f);
        if (world.Crowd is not { } crowd) return;
        // people: a third of them each time
        Vector3 sum = default; float all = 0; int pick = -1; float best = 0; turnP = (turnP + 1) % 3; for (int i = turnP; i < crowd.People; i += 3)
        {
            if (crowd.Fear[i] < 0.35f || !world.Food.Alive[crowd.PersonFood[i]]) continue; float dx = crowd.X[i] - ear.X, dz = crowd.Z[i] - ear.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (d > far) continue; float w = crowd.Fear[i] / (1 + d / arm); sum += w * new Vector3(crowd.X[i], crowd.Y[i] + 1.6f, crowd.Z[i]); all += w; float s = w * GD.Randf(); if (s > best) { best = s; pick = i; }
        }
        crowdNow = Num.Lerp(crowdNow, Num.Smooth(3, 22, all), 0.3f); if (all > 0) crowdAt = crowdAt.Lerp(sum / all, 0.4f);
        if (pick >= 0 && now > scare) { scare = now + 0.5f + 1.6f * GD.Randf() / (0.3f + crowdNow); Scream(new Vector3(crowd.X[pick], crowd.Y[pick] + 1.6f, crowd.Z[pick]), 0.8f); }
        sum = default; all = 0; pick = -1; best = 0; turnC = (turnC + 1) % 2; for (int i = turnC; i < crowd.Cars; i += 2)
        {
            if (!world.Food.Alive[crowd.CarFood[i]]) continue; float dx = crowd.Cx[i] - ear.X, dz = crowd.Cz[i] - ear.Z, d = MathF.Sqrt(dx * dx + dz * dz); if (d > far) continue; float w = 1 / (1 + d / arm); sum += w * new Vector3(crowd.Cx[i], crowd.Cy[i] + 1, crowd.Cz[i]); all += w; if (crowd.Cv[i] < 1 && hero != null && hero.R > 0.55f && Near(crowd.Cx[i], crowd.Cz[i], 9 * hero.R + 12)) { float s = w * GD.Randf(); if (s > best) { best = s; pick = i; } }
        }
        trafficNow = Num.Lerp(trafficNow, Num.Smooth(0.2f, 5, all), 0.3f); if (all > 0) trafficAt = trafficAt.Lerp(sum / all, 0.4f); if (pick >= 0 && now > honk) { honk = now + 0.7f + 2.5f * GD.Randf(); Horn(new Vector3(crowd.Cx[pick], crowd.Cy[pick] + 1, crowd.Cz[pick])); }
    }
    bool Near(float x, float z, float r) => (x - hero.X) * (x - hero.X) + (z - hero.Z) * (z - hero.Z) < r * r;

    /// <summary>Police and army (core/Combat/Army.cs) and the police of the story; the scene sets them where the match does not.</summary>
    public Army Army; public Core.Story.Police Police; public Hunters Sharks; float raid = -99; readonly bool[] flown = new bool[32]; readonly bool[] blown = new bool[512]; readonly int[] pick = new int[2];
    void Forces()
    {
        var army = Army ?? world.Match?.Army; if (army != null)
        {
            var U = army.Units; for (int i = 0; i < U.Length; i++)
            {
                var v = U[i]; if (!v.Live) { flown[i & 31] = false; continue; } var at = new Vector3(v.X, v.Y + 1.5f, v.Z);
                if (v.Kind == Unit.Patrol && v.Target >= 0) Siren(i, at); if (v.Kind == Unit.Jet && !flown[i & 31] && at.DistanceTo(ear) < 420) { flown[i & 31] = true; Jet(at); }
            }
            for (int n = Nearest(U, true), k = 0; k < n; k++) { var v = U[pick[k]]; var at = new Vector3(v.X, v.Y, v.Z); Hold("heli", pick[k], v.Kind == Unit.Eye ? -23 : -20, at, 2, v.Falling >= 0 ? MathF.Max(0.5f, 1 - 0.12f * v.Falling) : v.Kind == Unit.Eye ? 1.12f : 0.94f, "Near"); }
            for (int n = Nearest(U, false), k = 0; k < n; k++) { var v = U[pick[k]]; Engine(pick[k], new Vector3(v.X, v.Y + 1, v.Z), Math.Clamp(v.Speed / 12, 0, 1)); }
        }
        if (now - raid < 24 && !Around.Under) AirRaid(new Vector3(0, 40, 0));
        if (Police != null) for (int i = 0; i < Police.Fleet.Length; i++) { var c = Police.Fleet[i]; if (c.State == Core.Story.Drive.Off || !c.Lights) continue; Siren(100 + i, new Vector3(c.X, MathF.Max(0, world.Island.HeightAt(c.X, c.Z)) + 1.5f, c.Z)); }
        if (world.Life is { } life && Around.Shore > 0.3f) for (int i = 0; i < life.All.Count && i < blown.Length; i++) { if (life.All[i].Kind != SeaLife.Kind.Whale) continue; bool up = life.Breath(i, world.Time) > 0.7f && world.Food.Alive[life.All[i].Food]; if (up && !blown[i] && now > 3) { var q = life.Place(i, world.Time); Play(steam, new Vector3(q.X, 1, q.Z), life.All[i].Size, 0.8f); } blown[i] = up; }
        if (hero is { Alive: true } h && h.Depth > 0.75f * h.R) { float fast = MathF.Sqrt(h.Vx * h.Vx + h.Vz * h.Vz + h.Vy * h.Vy) / MathF.Max(0.01f, Growth.Speed(h.R)); if (fast > 0.1f && !h.Air) Hold("swim", h.Id, -33 + 5 * MathF.Min(1, fast), V(h), 1.5f, Mathf.Lerp(1.25f, 0.55f, Hearing.Of(h.R)), Around.Under ? "Own" : "Near", h.R); }
    }
    /// <summary>The two nearest flying or rolling ones into pick.</summary>
    int Nearest(Vehicle[] U, bool flying)
    {
        int n = 0; float a = 1e9f, b = 1e9f; for (int i = 0; i < U.Length; i++) { var v = U[i]; if (!v.Live || v.Kind == Unit.Jet || v.Flies != flying) continue; float d = (v.X - ear.X) * (v.X - ear.X) + (v.Y - ear.Y) * (v.Y - ear.Y) + (v.Z - ear.Z) * (v.Z - ear.Z); if (d < a) { b = a; pick[1] = pick[0]; a = d; pick[0] = i; n = Math.Min(2, n + 1); } else if (d < b) { b = d; pick[1] = i; n = Math.Min(2, n + 1); } } return n;
    }
    /// <summary>Shots of the police of the story; once for every step that made some.</summary>
    public void Shots() { if (Police != null && step != null) foreach (var b in Police.Bangs) Play(pistol, new Vector3(b.X, b.Y, b.Z), 1); }

    /// <summary>What happened in the rules since the last picture. Call it before the events are cleared.</summary>
    public void Apply(List<SimEvent> events)
    {
        if (step == null) return;
        foreach (var e in events)
        {
            var at = new Vector3(e.X, e.Y, e.Z); var m = Who(e.Actor); var o = Who(e.Target); float r = m?.R ?? 1;
            if (e.Kind is EventKind.Siren or EventKind.Shot or EventKind.Impact or EventKind.Wreck or EventKind.Fin or EventKind.Lunge or EventKind.Maul or EventKind.Beaten) { Enemy(e, at); continue; }   // Actor counts vehicles or beasts here, not monsters
            switch (e.Kind)
            {
                case EventKind.Seize: Play(grab, at, r); Play(chomp, at, r, 0.7f); Hurt(o, 0.7f); break;
                case EventKind.Step: Footfall(m, at); break;
                case EventKind.Eat: Eaten(e, at, r); break;
                case EventKind.Crush: if (Food(e.Target) is FoodKind.Car or FoodKind.Truck) CarCrash(at); else if (r < 10) Play(pop, at, r, 0.25f); break;
                case EventKind.Fell: Play(tree, at, MathF.Max(1, e.Size), Math.Clamp(0.4f + 0.2f * e.Size, 0.4f, 1)); break;
                case EventKind.Jump: Play(jump, at, r); break;
                case EventKind.Land: Play(r > 6 && e.Size > r ? quake : thud, at, r, Math.Clamp(e.Size / MathF.Max(0.1f, r), 0.3f, 1.1f)); break;
                case EventKind.Splash: if (m is { Air: true, Vy: > 0 }) Play(breach, at, r); Play(r > 6 ? bigsplash : splash, at, r, Math.Clamp(0.4f + 0.5f * e.Size / MathF.Max(0.1f, r), 0.4f, 1.1f)); break;
                case EventKind.Grow: if (m == hero) Say(tier); Boast(m, 8); break;
                case EventKind.Unlock: if (m == hero) Say(unlock); break;
                // the fight: in Hurt, Tear, Down, Up and Free the actor is the one it happens to; everywhere else the one who does it
                case EventKind.Bite: Play(o != null ? chomp : bite, at, r); break;
                case EventKind.Blow: Play(hit, at, r); Hurt(o, 0.9f); break;
                case EventKind.Hurt: if (o != null) { Play(tear, at, r, 0.6f); Hurt(m); } else if (now - cried[(m?.Id ?? 0) & 63] > 2.2f) Hurt(m, 0.8f); break;   /* no attacker: a shell, whose blast is heard anyway */
                case EventKind.Tear: Play(tear, at, r); if (m?.Species == Species.Ferrox) Play(plate, at, r); else Play(bones, at, r); cried[(m?.Id ?? 0) & 63] = -9; Hurt(m, 1.1f); break;
                case EventKind.Clash: Play(chomp, at, e.Size); Play(hit, at, e.Size); if (m?.Species == Species.Ferrox || o?.Species == Species.Ferrox) Play(plate, at, e.Size); break;
                case EventKind.Down: if (m != null) { Play(down, at, r); if (m.Depth > 0.3f * r) Play(r > 6 ? bigsplash : splash, at, r); Boast(o, 5); } break;
                case EventKind.Up: if (m != null) { Play(getup, at, r); Play(muttering[(int)m.Species], at, r); } break;
                case EventKind.Sweep: Play(whirl, at, r); break;
                case EventKind.Throw: Play(whoosh, at, r); Play(grab, at, r, 0.7f); break;
                case EventKind.Free: Play(whoosh, at, r, 0.7f); Hurt(o, 0.7f); break;
                case EventKind.Miss: Play(whoosh, at, r, 0.6f); break;
                case EventKind.Dash: Play(dash, at, r); break;
                case EventKind.Quake: Play(quake, at, r); break;
                case EventKind.Blast: Play(nuke, at, r); Play(quake, at, r); break;
                case EventKind.Fizzle: Play(steam, at, r); break;
                case EventKind.Break: Broken(e, at); break;
                case EventKind.Boom: Play(e.Size > 6 ? blast : e.Size > 2.5f ? explode : boom, at, MathF.Max(1, e.Size), Math.Clamp(0.4f + 0.08f * e.Size, 0.4f, 1.1f)); break;
                case EventKind.Death: if (o != null) { Play(swallow, at, o.R); Roar(o); } break;
            }
        }
    }
    /// <summary>A person on foot (Survival): one step.</summary>
    public void PersonStep(Vector3 at, bool running, bool sneaking) { float v = sneaking ? 0.25f : running ? 0.9f : 0.6f; Play(step, at, 0.25f, 0.6f * v); Play(ground[(int)GroundOf(at)], at, 0.25f, v); }
    public void Explosion(Vector3 at, float r) => Play(blast, at, r); public void Hiss(Vector3 at) => Hold("molten", 7, -34, at, 1, 1.6f, "Near"); public void CarAlarm(Vector3 at) => Play(Bank.Cue("carAlarm", Kin.Town, 2, 1.5f, 1), at, 1); public void Splash(Vector3 at, float r) => Play(splash, at, r);
    void Enemy(in SimEvent e, Vector3 at)
    {
        switch (e.Kind)
        {
            case EventKind.Siren: raid = now; break;
            case EventKind.Shot: if (e.Size > 1.2f) Missile(at); else Gun(at); break;
            case EventKind.Impact: Play(e.Size > 4 ? explode : boom, at, e.Size, 0.8f); break;
            case EventKind.Wreck: Play(explode, at, MathF.Max(2, e.Size)); Play(steel, at, MathF.Max(2, e.Size), 0.8f); break;
            case EventKind.Fin: Play(groan, at with { Y = -0.4f * e.Size }, 0.17f * e.Size, 0.7f); break;   // something heavy turns in the water
            case EventKind.Lunge: Play(muttering[0], at, 0.2f * e.Size, 1.1f); Play(bigsplash, at with { Y = 0 }, 0.2f * e.Size, 0.8f); break;
            case EventKind.Maul: Play(chomp, at, 0.2f * e.Size); Play(tear, at, 0.2f * e.Size); Hurt(Who(e.Target)); break;
            case EventKind.Beaten: Play(hit, at, 0.2f * e.Size); Play(hurt[0], at, 0.2f * e.Size, 0.8f); break;
        }
    }
    Monster Who(int id) => id >= 0 && id < world.Monsters.Count ? world.Monsters[id] : null;
    FoodKind Food(int i) => (uint)i < (uint)world.Food.Count ? (FoodKind)world.Food.Kind[i] : FoodKind.Tree;
    void Eaten(in SimEvent e, Vector3 at, float r)
    {
        var k = Food(e.Target); bool big = e.Size > 0.35f * r; float v = Math.Clamp(e.Size / (1.25f * r), 0.3f, 1);
        if (k is FoodKind.Car or FoodKind.Truck) { Play(metal, at, r, big ? 0.9f : 0.4f); if (big) Play(crash, at, r, 0.6f); } else if (big || r < 14) Play(crunch, at, r, big ? v : 0.35f);
        if (big) Play(gulp, at, r, 0.8f); if (e.Size > 0.5f && r > 1 && k is FoodKind.Person or FoodKind.Animal) Play(bones, at, r, 0.7f); if (e.Size > 60) { Play(collapse, at, e.Size, 1); Play(quake, at, r, 0.8f); }
    }
    /// <summary>With a target a whole house went over (core/City/TownFall.cs); without one the size tells how many rooms a blow took out (core/City/Breaking.cs).</summary>
    void Broken(in SimEvent e, Vector3 at)
    {
        float n = MathF.Pow(2 * e.Size / House.Room, 3); bool glassy = GD.Randf() < 0.25f; if (world.Town is { } t) { if (e.Target >= 0 && e.Target < t.Buildings.Count) glassy = t.Buildings[e.Target].H > 34; else { Span<int> near = stackalloc int[4]; if (t.Near(e.X, e.Z, 1, near) > 0) glassy = t.Buildings[near[0]].H > 34 && GD.Randf() < 0.6f; } }
        if (e.Target >= 0) { Collapse(at, (int)n, true); if (glassy) Play(shatter, at, e.Size); } else Rooms(at, Math.Max(1, (int)n), glassy);
    }
}
