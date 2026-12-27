using System;
using Deepmaw.Core;
using Deepmaw.Core.Body;
using Deepmaw.Core.Play;
using Deepmaw.Core.Progress;
using Deepmaw.Core.Story;
using static Deepmaw.Tests.T;

namespace Deepmaw.Tests;

static class SpaceChecks
{
    static void Arrival()
    {
        var w = new World(7);
        w.Isles = new Isles(w, true);
        var hero = w.Add(new Monster(Species.Deepmaw, 0, 0, 6e8f) { IsPlayer = true });
        var rival = w.Add(new Monster(Species.Abyssal, 2e9f, 0, 3e8f));
        w.Isles.Skies.Step(w);
        foreach (var m in new[] { hero, rival })
        {
            var rig = BodyChecks.Load($"{BodyChecks.Root()}/assets/kaiju/{m.Species.Model(m.Form)}.glb", m.Species);
            var pose = new Mover(rig, m.Species);
            pose.Update(m, new WorldGround(w.Island, w, m), m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt);
            float offset = (pose.Root.Y - m.Y) / m.R;
            Check($"{m.Species} stays in view on the first space frame",
                MathF.Abs(offset) < 1 && !m.Hidden && !m.Air, $"body offset {offset:F3} R");
        }
    }

    static void SolarFeast()
    {
        var w = new World(7);
        var story = new StoryRun(w, StoryMap.Find("solar"), new Profile { SeenIntro = true }, null, scenes: false);
        var chapter = story.Heavens;
        var orbs = w.Isles.Skies.Orbs;
        int Planet(int form) => orbs.Find(o => o.Kind == OrbKind.Planet && o.Form == form).Food;
        string line = "";
        chapter.Said += text => line = text;
        chapter.Ate(Planet(0), false);
        Check("A rival's planet gives no chapter credit or caption", chapter.Planets == 0 && line == "", line);

        chapter.Ate(Planet(4), true);
        string saturn = line;
        chapter.Ate(Planet(3), true);
        string jupiter = line;
        chapter.Ate(Planet(2), true);
        Check("Solar Feast describes Saturn, Jupiter and Mars in the order eaten",
            chapter.Planets == 3 && saturn.Contains("rings first") && jupiter.Contains("mostly gas") && line.Contains("red planet"),
            $"{chapter.Planets} planets. {saturn} {jupiter} {line}");

        chapter.Ate(orbs.Find(o => o.Kind == OrbKind.Sun).Food, true);
        line = "";
        chapter.Ate(Planet(1), true);
        Check("The chapter stops directing the player to a swallowed Sun",
            chapter.SunEaten && chapter.Planets == 4 && !line.Contains("Sun"), line);
    }

    static void Directions(World w, Monster m)
    {
        var sky = w.Isles.Skies;
        var mars = sky.Orbs.Find(o => o.Kind == OrbKind.Planet && o.Form == 2);
        var saturn = sky.Orbs.Find(o => o.Kind == OrbKind.Planet && o.Form == 4);
        for (int i = 0; i < Skies.NamedTo; i++)
        {
            int f = sky.Orbs[i].Food;
            if (f != mars.Food && f != saturn.Food) w.Food.Remove(f);
        }
        var lead = new Lead();
        m.R = mars.Size;
        bool first = lead.Outward(w, m) && lead.What == "Mars";
        m.R = saturn.Size;
        bool grew = lead.Outward(w, m) && lead.What == "Saturn";
        w.Food.Remove(saturn.Food);
        bool fallback = lead.Outward(w, m) && lead.What == "Mars";
        Check("The food marker follows growth and the loss of a larger planet immediately",
            first && grew && fallback, $"Mars {first}, Saturn {grew}, back to Mars {fallback}");

        m.R = 1.02f * mars.Size / Growth.EatMin;
        m.Mass = Growth.MassOf(m.R);
        bool cleared = !lead.Outward(w, m) && !lead.On;
        bool fresh = new Lead().Outward(w, m);
        m.In = default;
        m.X = w.Food.X[mars.Food];
        m.Z = w.Food.Z[mars.Food];
        w.Events.Clear();
        w.Step();
        bool crushed = w.Events.Exists(e => e.Kind == EventKind.Crush && e.Target == mars.Food);
        Check("A planet that would be crushed is no longer a meal on the HUD",
            cleared && !fresh && crushed, $"marker cleared {cleared}, new marker {fresh}, crushed {crushed}");
    }

    public static void Run()
    {
        Arrival();
        var w = new World(5);
        w.Isles = new Isles(w, true);
        var sky = w.Isles.Skies;
        var m = w.Add(new Monster(Species.Abyssal, 3e6f, 1e6f, 0.99f * Skies.Leaves));
        m.In.Down = true;
        w.Step();
        bool started = !sky.Out;
        m.R = 1.01f * Skies.Leaves;
        m.Mass = Growth.MassOf(m.R);
        for (int i = 0; i < 240; i++) w.Step();
        Check("Holding dive through departure keeps the monster above Earth",
            started && sky.Out && w.Food.Alive[sky.Earth] && !m.Hidden && MathF.Abs(m.Y) < 0.01f * m.R,
            $"height {m.Y / m.R:F3} R, hidden {m.Hidden}");
        m.R = 5.2e6f;
        m.Mass = Growth.MassOf(m.R);
        for (int i = 0; i < 120; i++) w.Step();
        Check("After swallowing Earth the monster can descend through its old position",
            !w.Food.Alive[sky.Earth] && !m.Hidden && m.Y < -0.5f * m.R,
            $"height {m.Y / m.R:F2} R, hidden {m.Hidden}");

        // Use the same movement as the game and client prediction, without eating along the way.
        foreach (float r in new[] { 2e6f, 3e8f })
        foreach (bool down in new[] { true, false })
        {
            var p = new Monster(Species.Deepmaw, sky.TopX + 3 * Isles.EarthR, sky.TopZ, r);
            w.Events.Clear();
            p.In.Down = down;
            p.In.Jump = !down;
            float far = 0, step = 0;
            bool visible = true;
            for (int i = 0; i < 480; i++)
            {
                if (i == 240) p.In = default;
                float y = p.Y;
                p.Move(w, World.Dt);
                visible &= !p.Hidden && !p.Air && p.Sunk == 0;
                far = MathF.Max(far, (down ? -p.Y : p.Y) / r);
                step = MathF.Max(step, MathF.Abs(p.Y - y) / r);
            }
            int events = w.Events.FindAll(e => e.Kind is EventKind.Jump or EventKind.Land or EventKind.Splash).Count;
            Check($"Space {(down ? "dive" : "jump")} at R {r:E0} drifts and settles without a splash",
                visible && events == 0 && far > 0.5f && far <= 3.1f && step < 0.06f && MathF.Abs(p.Y) < 0.15f * r,
                $"travel {far:F2} R, released {p.Y / r:F3} R, biggest step {step:F3} R, events {events}");
        }
        Directions(w, m);
        SolarFeast();
    }
}
