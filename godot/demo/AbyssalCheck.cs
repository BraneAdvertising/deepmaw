using System;
using System.Linq;
using Deepmaw.Core;
using Deepmaw.Core.Combat;
using Deepmaw.Core.Modes;
using Deepmaw.Ui;
using Godot;

namespace Deepmaw;

// Runs without a graphics device. Use the same picker, imported scenes, skin
// and poses as a match, including two independent instances of the same GLB.
public partial class AbyssalCheck : Node3D
{
    static void Require(bool ok, string what)
    {
        if (!ok) throw new InvalidOperationException(what);
        GD.Print("PASS  " + what);
    }

    public override void _Ready()
    {
        try { Check(); GD.Print("ABYSSAL PASS"); GetTree().Quit(); }
        catch (Exception e) { GD.PrintErr("FAIL  " + e); GetTree().Quit(1); }
    }

    void Check()
    {
        const Species sp = Species.Abyssal;
        var duel = new Picks(ModeKind.Duel) { Hero = sp.Id(), Rival = sp.Id() }.Make();
        Require(Picks.All.Contains(sp.Id()) && duel.Hero == sp && duel.Rules.Rivals.Single().Species == sp,
            "Abyssal is selectable on both sides");
        Require(UiStyle.Portrait(sp.Id()) != null &&
            GD.Load<AudioStreamMP3>("res://assets/sound/abyssal_roar.mp3").GetLength() > 2.8,
            "portrait and roar load");

        var w = new World(7);
        var brawl = new Brawl();
        w.Systems.Add(brawl);
        var hero = w.Add(new Monster(sp, 0, 0, 0.4f) { IsPlayer = true });
        brawl.Enter(hero, Skill.Of(Level.Normal), false);
        var view = new KaijuView(hero) { Fighter = brawl[hero.Id] };
        AddChild(view);
        view.Draw(1, World.Dt);
        var pose = view.Mover;
        Require(pose.Rig.Limbs.All(l => l.Walks) && pose.Rig.Tail.Length == 10 &&
            MathF.Abs(pose.Rig.Mouth.Z - 0.67977f) < 0.001f, "imported skeleton and mouth marker");
        foreach (float r in new[] { 3f, 8f, 20f })
        {
            hero.R = hero.PrevR = r;
            hero.Form = Growth.Form(r);
            view.Draw(1, World.Dt);
            Require(view.Mover == pose && view.FindChildren("*", "Skeleton3D", true, false).Count == 1 && float.IsFinite(pose.MouthAt.Y),
                $"one continuous pose through form {hero.Form}");
        }
        var jaw = pose.MouthAt;
        Require(KaijuView.BreathOrigin(hero, Vector3.Zero).IsEqualApprox(new Vector3(jaw.X, jaw.Y, jaw.Z)),
            "rays start at the animated mouth");
        var meshes = view.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>().ToArray();
        Require(meshes.Length == 3 && meshes.Count(x => x.Visible) == 1 &&
            meshes.All(x => x.Mesh.GetSurfaceCount() == 2), "three detail levels, one visible");
        var hide = (ShaderMaterial)meshes[0].GetActiveMaterial(0);
        Require(hide.GetShaderParameter("scales").AsGodotObject() is Texture2D &&
            ((ShaderMaterial)meshes[0].GetActiveMaterial(1)).GetShaderParameter("luminous").AsBool(),
            "scale map and luminous surface");
        var other = new KaijuView(new Monster(sp, 80, 0, 8));
        AddChild(other);
        other.Draw(1, World.Dt);
        var otherMesh = (MeshInstance3D)other.FindChildren("*", "MeshInstance3D", true, false)[0];
        view.Fighter.Beam.Lit = true;
        for (int i = 0; i < 30; i++) view.Draw(1, World.Dt);
        Require(hide.GetShaderParameter("charge").AsSingle() > 0.8f &&
            ((ShaderMaterial)otherMesh.GetActiveMaterial(0)).GetShaderParameter("charge").AsSingle() == 0,
            "charging one Abyssal leaves its rival unlit");
    }
}
