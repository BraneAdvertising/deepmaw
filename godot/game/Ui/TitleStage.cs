using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw.Ui;

/// <summary>Behind the menu: the real island at the hour the clock on the wall shows and one of the four monsters, full grown, on the shore; a slow camera; every twenty seconds the next one.
/// Built a piece in each picture, so that the menu answers from the first moment; Shown says when it can be looked at. For pictures: --monster=gormaul stays with that one.</summary>
public partial class TitleStage : Node3D
{
    /// <summary>How each is best seen. Turn: from which side the camera looks, against its own front (radians); Far: distance, High: what the camera looks at, both in R; Low: how low the eye is.</summary>
    readonly record struct Show(Species Who, float Turn, float Far, float High, float Low);
    static readonly Show[] Shows = { new(Species.Deepmaw, 0.62f, 5.9f, 1.15f, 0.05f), new(Species.Gormaul, 0.55f, 5.9f, 1.15f, 0.05f), new(Species.Skritch, 0.62f, 5.0f, 0.95f, 0.08f), new(Species.Ferrox, 0.5f, 5.9f, 1.25f, 0.04f) };
    const float R = 18, Stay = 20, Dip = 0.7f;
    public float Hour = Clock24(); public Action Shown; World w; Monster m; KaijuView body; SeaView sea; PlantsView plants; Camera3D cam; ColorRect dark; readonly Queue<Action> todo = new(); double t, since; int wait = 3, at; bool going;
    static float Clock24() { var n = DateTime.Now; return n.Hour + n.Minute / 60f; }

    public override void _Ready()
    {
        at = Main.Arg("monster") is string s ? Math.Max(0, Array.FindIndex(Shows, x => x.Who.ToString().Equals(s, StringComparison.OrdinalIgnoreCase))) : 0; Ahead.Want(Shows[at].Who, 3);
        var making = System.Threading.Tasks.Task.Run(() => { var q = new World(new MatchSetup { Seed = 7, Hour = Hour }); Scatter.Fill(q, 600, 60, 2200); return q; });   // plain C#: beside the pictures
        todo.Enqueue(() => { if (!making.IsCompleted || IsInstanceValid(Quality.It) && Quality.It.IsInsideTree() /* an online match that was just left is still closing its line */) { Again(); return; } w = making.Result; AddChild(new LookStandIn(Hour)); AddChild(new Quality()); });   // the levels are drawn once here, behind the still picture, not at the first match
        todo.Enqueue(() => AddChild(new IslandView(w.Island))); todo.Enqueue(() => AddChild(sea = new SeaView(w.Island, w.Sea))); todo.Enqueue(() => AddChild(new FoodView(w.Food))); todo.Enqueue(() => AddChild(plants = new PlantsView(w)));
        todo.Enqueue(() => { if (!Ahead.Ready(Shows[at].Who, 3)) { Again(); return; } Enter(); }); todo.Enqueue(() => { AddChild(cam = new Camera3D { Fov = 42, Near = 0.5f, Far = 9000 }); Aim(); cam.MakeCurrent(); Lamp(); });
        var l = new CanvasLayer { Layer = 0 }; AddChild(l); l.AddChild(dark = new ColorRect { Color = new Color(0, 0.01f, 0.02f, 0), MouseFilter = Control.MouseFilterEnum.Ignore }); dark.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }
    /// <summary>A soft light from the front: against a low sun they would be black shapes.</summary>
    void Lamp()
    {
        float low = 1 - Math.Clamp(MathF.Sin((Hour - 6) / 12 * MathF.PI) * 1.8f, 0, 1); var fill = new DirectionalLight3D { LightColor = new Color(0.62f, 0.76f, 1), LightEnergy = 0.18f + 0.5f * low, ShadowEnabled = false, LightSpecular = 0.3f, SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly }; AddChild(fill); fill.LookAtFromPosition(Vector3.Zero, new Vector3(-MathF.Sin(m.Yaw + 1.1f), -0.5f, -MathF.Cos(m.Yaw + 1.1f)));
    }
    /// <summary>The one whose turn it is stands on the shore; the one before is gone.</summary>
    void Enter()
    {
        if (body != null) { body.QueueFree(); m.Alive = false; w.Monsters.Clear(); } float th = 1, d = w.Island.CoastAt(th) - 0.5f * R; m = w.Add(new Monster(Shows[at].Who, MathF.Cos(th) * d, MathF.Sin(th) * d, R, MathF.Atan2(MathF.Cos(th), MathF.Sin(th)) + 0.75f)); AddChild(body = new KaijuView(m, w)); since = 0; Ahead.Common();   /* once somebody stands there; the title itself comes first */
    }
    bool again; void Again() => again = true;
    public override void _Process(double dt)
    {
        if (todo.Count > 0) { again = false; try { todo.Peek()(); } catch (Exception e) { GD.PushError($"The living title is left out, the still picture stays: {e}"); todo.Clear(); SetProcess(false); return; } if (!again) todo.Dequeue(); return; }
        if (Quality.It == null) AddChild(new Quality()); /* a match that was given up before it stood had taken it over */ dt = Math.Min(dt, 0.1); if (!UiSettings.LessMotion) t += dt; since += dt; Turn(dt); w.Step(); w.Events.Clear(); Aim(); body.Draw(1, (float)dt); sea.Body(m, null, (float)dt); sea.Follow(cam.GlobalPosition, w.Time); plants.Draw(cam, m, (float)dt); if (Quality.It is { Warming: true }) return; if (wait > 0 && --wait == 0) Shown?.Invoke();
    }
    /// <summary>The next one is fetched while this one is still looked at; the change happens in the dark.</summary>
    void Turn(double dt)
    {
        if (wait > 0 || Main.Arg("monster") != null) { since = 0; return; } int next = (at + 1) % Shows.Length; if (since > Stay * 0.4) Ahead.Want(Shows[next].Who, 3); if (!going && since > Stay && Ahead.Ready(Shows[next].Who, 3)) going = true;
        float a = Mathf.MoveToward(dark.Color.A, going ? 1 : 0, (float)dt / Dip); dark.Color = new Color(dark.Color, a); if (going && a >= 1) { at = next; Enter(); going = false; }
    }
    /// <summary>It stands on the right of the picture, the menu on the left; the camera swings about it once in two minutes and comes a little nearer while one is shown.</summary>
    void Aim()
    {
        var q = Shows[at]; float s = (float)t * Mathf.Tau / 120, a = m.Yaw + q.Turn + 0.3f * MathF.Sin(s), far = R * (q.Far - (UiSettings.LessMotion ? 0 : 0.6f * (float)Math.Min(1, since / Stay))); var view = GetViewport().GetVisibleRect().Size; far *= Mathf.Clamp(1.78f * view.Y / Mathf.Max(1, view.X), 1, 1.8f);
        var mid = new Vector3(m.X - MathF.Sin(m.Yaw) * 0.5f * m.Behind, m.Y + q.High * R, m.Z - MathF.Cos(m.Yaw) * 0.5f * m.Behind); var eye = mid + new Vector3(MathF.Sin(a), q.Low, MathF.Cos(a)) * far; eye.Y = MathF.Max(eye.Y, MathF.Max(0.3f, w.Island.HeightAt(eye.X, eye.Z)) + 0.12f * R);
        var ahead = (mid - eye).Normalized(); cam.LookAtFromPosition(eye, mid - ahead.Cross(Vector3.Up).Normalized() * 1.35f * R);
    }
}
