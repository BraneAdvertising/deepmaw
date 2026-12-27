using System;
using System.IO;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Core.Body;
using Deepmaw.Core.Combat;
using Deepmaw.Core.Modes;
using Deepmaw.Core.Progress;
using Deepmaw.Net;
using static Deepmaw.Tests.T;

namespace Deepmaw.Tests;

static class AbyssalChecks
{
    sealed class Flat : IGround { public float HeightAt(float x, float z, float y) => Island.Plate; }

    public static void Run()
    {
        const Species who = Species.Abyssal;
        Check("species: original save and network IDs stay in order", (int)who == 4 &&
            string.Join(",", Enum.GetValues<Species>().Take(4).Select(s => s.Id())) == "deepmaw,ferrox,gormaul,skritch", "");
        var save = Profile.FromText("""{"version":1,"hero":"Ferrox","species":["Ferrox"],"rivals":{"Ferrox":{"beat":3}}}""");
        Check("save: a four-species save has an empty Abyssal record", save.Hero == Species.Ferrox && save.Beat[1] == 3 && save.Beat[(int)who] == 0, "");
        save.Species.Add(who);
        save.Hero = who;
        save.LostTo[(int)who] = 2;
        var saved = Profile.FromText(save.ToText());
        Check("save: Abyssal hero and results survive reload", saved.Hero == who && saved.LostTo[4] == 2 && saved.Beat[1] == 3, "");

        var party = new WorldSim(new World(7), true, party: new PartySetup { Kind = PartyKind.Duel, Players = 2 });
        int first = party.Join(0, (int)who), second = party.Join(1, (int)Species.Skritch);
        party.Card(1, (int)who, "Player");
        party.Card(1, SpeciesInfo.Count, "Player");
        Check("online: join and switch to Abyssal, reject invalid ID", party.Actor(first).Species == (int)who &&
            party.Actor(second).Species == (int)who && party.Roster[1].Species == who, "");

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "assets/kaiju"))) dir = dir.Parent;
        var rig = BodyChecks.Load(Path.Combine(dir.FullName, "assets/kaiju", who.Model(0) + ".glb"), who);
        Check("Abyssal: single rig, four paws, ten tail joints and jaw anchor",
            Enumerable.Range(0, 4).All(i => who.Model(i) == "abyssal") &&
            rig.Limbs.All(l => l.Walks) && rig.Tail.Length == 10 && MathF.Abs(rig.Mouth.Z - 0.67977f) < 0.001f, "");
        var ground = new Flat();
        foreach (float r in new[] { 0.4f, 3, 8, 20 })
        {
            var w = new World(7);
            var m = w.Add(new Monster(who, 0, 0, r) { IsPlayer = true, Y = Island.Plate });
            var b = new Brawl();
            w.Systems.Add(b);
            b.Enter(m, Skill.Of(Level.Normal), false);
            var f = b[m.Id];
            m.Powers.SetLevel(Power.Atomic, 3);
            m.Powers.SetLevel(Power.Ray, 3);
            m.Powers.SetLevel(Power.Sweep, 3);
            var mover = new Mover(rig, who);
            bool ray = false, sweep = false, finite = true;
            for (int i = 0; i < 300; i++)
            {
                m.In = new Command { MoveZ = i < 50 ? 1 : 0, Breath = i >= 60 && i < 190, Sweep = i == 210 };
                w.Step();
                mover.Update(m, ground, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt, f);
                ray |= f.Beam.Lit && mover.Charge > 0.5f;
                sweep |= f.SweepT >= 0;
                finite &= float.IsFinite(mover.MouthAt.LengthSquared()) &&
                    float.IsFinite(mover.Pose.P[rig.Tail[^1]].LengthSquared());
            }
            if (r == 8)
            {
                // An atomic attack is deliberately blocked during sweep recovery.
                m.In = default;
                for (int i = 0; i < 120 && !b.CanAtomic(f); i++)
                {
                    w.Step();
                    mover.Update(m, ground, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt, f);
                }
                m.In = new Command { Atomic = true };
                float highest = 0;
                int blast = -1;
                float release = 0, lastLight = 0;
                for (int i = 0; i < 300; i++)
                {
                    w.Events.Clear();
                    w.Step();
                    mover.Update(m, ground, m.X, m.Y, m.Z, m.Yaw, m.R, World.Dt, f);
                    highest = MathF.Max(highest, mover.Pose.P[rig.Tail[^1]].Y);
                    if (w.Events.Any(e => e.Kind == EventKind.Blast)) blast = i;
                    if (blast >= 0 && i == blast + 15) release = mover.Charge;
                    if (blast >= 0 && i == blast + 60) lastLight = mover.Charge;
                }
                Check("Abyssal: the mouth stays lit through the last part of the beam",
                    blast >= 0 && lastLight > 0.9f, $"charge at one second={lastLight:F2}");
                Check("Abyssal: tail coils above the back and releases after atomic breath",
                    blast >= 0 && release > 0.9f && highest > 2 && mover.Pose.P[rig.Tail[^1]].Y < 1.5f && mover.Charge < 0.05f,
                    $"blast step={blast}, charge during release={release:F2}, tail peak={highest:F2}, rest={mover.Pose.P[rig.Tail[^1]].Y:F2}");
            }
            Check($"Abyssal: walk, ray and tail sweep at R {r}",
                finite && ray && sweep && f.Might > 0 && m.Form == Growth.Form(r),
                $"finite={finite}, ray={ray}, sweep={sweep}, form={m.Form}");
        }
    }
}
