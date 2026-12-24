using System;
using System.Collections.Generic;
using Deepmaw.Core;
using Godot;

namespace Deepmaw.Ui;

/// <summary>Behind the menu: the real island at the hour the clock on the wall shows, one monster on the shore, a slow camera. Built a piece in each picture, so that the menu answers from the first moment; Shown says when it can be looked at.</summary>
public partial class TitleStage : Node3D
{
    public float Hour = Clock24(); public Action Shown; World w; Monster m; KaijuView body; SeaView sea; PlantsView plants; Camera3D cam; readonly Queue<Action> todo = new(); double t; int wait = 3; const float R = 7;
    static float Clock24() { var n = DateTime.Now; return n.Hour + n.Minute / 60f; }

    public override void _Ready()
    {
        Ahead.Want(Species.Deepmaw); var making = System.Threading.Tasks.Task.Run(() => { var q = new World(new MatchSetup { Seed = 7, Hour = Hour }); Scatter.Fill(q, 600, 60, 2200); return q; });   // plain C#: beside the pictures
        todo.Enqueue(() => { if (!making.IsCompleted) { Again(); return; } w = making.Result; float th = 1, d = w.Island.CoastAt(th) - 0.4f * R; m = w.Add(new Monster(Species.Deepmaw, MathF.Cos(th) * d, MathF.Sin(th) * d, R, MathF.Atan2(MathF.Cos(th), MathF.Sin(th)) + 0.75f)); AddChild(new LookStandIn(Hour)); AddChild(new Quality()); });   // the levels are drawn once here, behind the still picture, not at the first match
        todo.Enqueue(() => AddChild(new IslandView(w.Island))); todo.Enqueue(() => AddChild(sea = new SeaView(w.Island, w.Sea))); todo.Enqueue(() => AddChild(new FoodView(w.Food))); todo.Enqueue(() => AddChild(plants = new PlantsView(w)));
        todo.Enqueue(() => { if (!Ahead.Ready(Species.Deepmaw)) { Again(); return; } AddChild(body = new KaijuView(m, w)); }); todo.Enqueue(() => { AddChild(cam = new Camera3D { Fov = 42, Near = 0.3f, Far = 9000 }); Aim(); cam.MakeCurrent(); float low = 1 - Math.Clamp(MathF.Sin((Hour - 6) / 12 * MathF.PI) * 1.8f, 0, 1); var fill = new DirectionalLight3D { LightColor = new Color(0.55f, 0.72f, 1), LightEnergy = 0.1f + 0.45f * low, ShadowEnabled = false, LightSpecular = 0.3f, SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly }; AddChild(fill); fill.LookAtFromPosition(Vector3.Zero, new Vector3(-MathF.Sin(m.Yaw + 1.1f), -0.5f, -MathF.Cos(m.Yaw + 1.1f))); });   // a soft light from the front: against a low sun it would be a black shape
    }
    bool again; void Again() => again = true;
    public override void _Process(double dt)
    {
        if (todo.Count > 0) { again = false; todo.Peek()(); if (!again) todo.Dequeue(); return; }
        if (!UiSettings.LessMotion) t += Math.Min(dt, 0.1); w.Step(); w.Events.Clear(); Aim(); body.Draw(1, (float)dt); sea.Body(m, null, (float)dt); sea.Follow(cam.GlobalPosition, w.Time); plants.Draw(cam, m, (float)dt); if (Quality.It is { Warming: true }) return; if (wait > 0 && --wait == 0) Shown?.Invoke();
    }
    /// <summary>It stands on the right of the picture, the menu on the left; the camera swings about it once in two minutes.</summary>
    void Aim()
    {
        float s = (float)t * Mathf.Tau / 120, a = m.Yaw + 0.55f + 0.38f * MathF.Sin(s), far = R * (5.6f + 0.5f * MathF.Sin(1.7f * s)); var view = GetViewport().GetVisibleRect().Size; float narrow = Mathf.Clamp(1.78f * view.Y / Mathf.Max(1, view.X), 1, 1.8f); far *= narrow; var at = new Vector3(m.X, m.Y + 1.15f * R, m.Z); var eye = at + new Vector3(MathF.Sin(a), 0.02f + 0.05f * MathF.Sin(0.8f * s), MathF.Cos(a)) * far; eye.Y = MathF.Max(eye.Y, MathF.Max(0.3f, w.Island.HeightAt(eye.X, eye.Z)) + 0.35f * R);
        var ahead = (at - eye).Normalized(); cam.LookAtFromPosition(eye, at - ahead.Cross(Vector3.Up).Normalized() * 1.5f * R);
    }
}
