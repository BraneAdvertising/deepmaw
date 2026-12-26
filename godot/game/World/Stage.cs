using System.Collections.Generic;
using System.Threading.Tasks;
using Deepmaw.Core;
using Godot;

namespace Deepmaw;

/// <summary>Everything of the world that is not a kaiju, the sea or the interface: light, ground, houses, trees, people and cars. Main makes one, hands it the events and draws it once a picture.</summary>
public partial class Stage : Node3D
{
    readonly World w; readonly float hour; Look look; public Look Look => look; readonly string weather; TownView town; PlantsView plants; FoodView food; CrowdView crowd; FurnitureView things; AnimalsView pets; BoatsView boats; public AnimalsView Pets => pets; HouseView houses; HeadLamps beams; Vector3 stand;
    /// <summary>Blasts, rays, fire, dust; what the army looks like; what lies about. Every scene has them through the stage.</summary>
    public Fx Fx { get; private set; } /* the water thrown up by whatever falls into it; Splash.Sea: the sea that takes its foam */ public Splashes Splash { get; private set; }
    /// <summary>The fights and the army to draw; without them those of the world, a match or the story (online has its own, core/Net).</summary>
    public Core.Combat.Brawl Fights; public Core.Combat.Army Troops; Core.Combat.Army Force => Troops ?? w.Troops;
    float jolt; Vector3 jar; ArmyView army; SoldierView soldiers; DebrisView debris;
    /// <summary>What goes with the first island when a kaiju swallows it whole.</summary>
    public readonly List<Node3D> OfHome = new(); bool gone; public void NoTown() => gone = true;
    public Stage() { }
    public Stage(World world, float hourOfDay, string weatherNow = null /* as the match was set up */) { w = world; hour = hourOfDay; weather = weatherNow ?? world.Setup.Weather.ToString().ToLowerInvariant(); lawns = System.Threading.Tasks.Task.Run(() => GrassMap.Of(world)); } System.Threading.Tasks.Task<float[]> lawns;
    public override void _Ready()
    {
        Ball.Again(); Deck.Off = false;   /* the Earth of the last match may have been left behind */ DebrisView.On = Fx.TellsFalls = true; Lap.Load("before the stage"); AddChild(look = new Look(hour, weather)); if (w.Poles != null) look.Light(Lamps.Of(w), i => w.Food.Alive[w.Poles.All[i].Food], i => w.Food.Felled[w.Poles.All[i].Food] ? w.Food.FallYaw[w.Poles.All[i].Food] : float.NaN); Lap.Load("sky, light"); IslandView ground; AddChild(ground = new IslandView(w.Island, w.Town)); Lap.Load("ground"); if (w.Town != null) { AddChild(town = new TownView(w.Town)); AddChild(new SkyShare(w)); Lap.Load("town"); if (w.Breaking != null) { AddChild(houses = HouseView.Of(w)); houses.Took = i => { if (i < w.Town.Here) town.Open(i); else FarOpen?.Invoke(i); }; houses.Cutter = (i, on) => { if (i < w.Town.Here) { town.Cut(i, on); town.Blind(i, !on); } else FarCut?.Invoke(i, on); }; Lap.Load("broken houses"); } } if (w.Crowd != null) { AddChild(crowd = new CrowdView(w)); AddChild(pets = new AnimalsView(w)); if (w.Crowd.Bx.Length > 0) AddChild(boats = new BoatsView(w)); if (w.Furniture != null) AddChild(things = new FurnitureView(w)); AddChild(beams = new HeadLamps(w)); Lap.Load("people and cars"); } AddChild(food = new FoodView(w.Food, w.Crowd != null)); Lap.Load("food"); AddChild(plants = new PlantsView(w, lawns)); Lap.Load("plants");
        foreach (var n in new Node3D[] { ground, town, houses?.Home, crowd, things, pets, boats, beams, food, plants }) if (n != null) OfHome.Add(n);
        AddChild(Fx = new Fx { Ground = (x, z) => Mathf.Max(0, w.Island.HeightAt(x, z)) }); if (things != null) things.Struck = Fx.Crushed; AddChild(army = new ArmyView(w, Fx)); AddChild(soldiers = new SoldierView()); AddChild(debris = new DebrisView(w, Fx)); AddChild(Splash = new Splashes(w)); Fx.Water = (x, z, s, k) => Splash.Burst(x, z, s, k); Fx.Tremor = (at, k) => { jolt = Mathf.Max(jolt, k); jar = at; };
        KaijuView.Chewed += Fx.Crumbs; Quality.Changed += Reach; Quality.Higher += Higher; Reach();
    }
    public override void _ExitTree() { Preparing = false; Quality.Changed -= Reach; Quality.Higher -= Higher; if (Fx != null) KaijuView.Chewed -= Fx.Crumbs; }
    /// <summary>How far the fine versions reach at the level at work (game/Look/Quality.cs).</summary>
    /// <summary>Who draws people and cars; Survival gives it its own (game/Street/Guests.cs).</summary>
    public CrowdView Crowd => crowd;
    /// <summary>Houses of far towns that HouseView draws from now on, and how far their fine houses reach (Scale/IslesView.cs).</summary>
    public System.Action<int> FarOpen; public System.Action<int, bool> FarCut; System.Action<float> FarRange;
    public void Far(IslesView i) { i.Stir?.With(Fx, Splash); if (houses != null) houses.Here = w.Town.Here; FarOpen = i.Open; FarCut = i.Cut; if (i.Bitten != null) i.Bitten.Broke = (at, size, what) => { var c = what switch { Ground.Ice => new Color(0.86f, 0.9f, 0.94f), Ground.Forest => new Color(0.24f, 0.22f, 0.15f), Ground.City => new Color(0.42f, 0.4f, 0.38f), _ => new Color(0.36f, 0.29f, 0.22f) }; Fx?.Crumbs(at, size); Fx?.Dust(at + Vector3.Up * 0.1f * size, 0.45f * size, Vector3.Up * 0.3f * size, c * 0.38f /* lit by the bare sun up there it was as pale as cloud */); Splash?.Sea?.Foam(at.X, at.Z, 1.1f * size, 0.9f); }; FarRange = i.Range; Reach(); }
    void Reach() { var l = Quality.Now; town?.Range(350 * l.Near); FarRange?.Invoke(350 * l.Near); houses?.Range(350 * l.Near * TownView.Small); if (crowd != null) { crowd.Reach = 420 * l.Things; crowd.Fine = l.Things; } if (things != null) things.Fine = l.Things; }
    /// <summary>One house out of the picture, or back (TownView.Away).</summary>
    public void Away(int house, bool away) { if (house < w.Town.Here && !w.Town.Opened.ContainsKey(house) && w.Town.Buildings[house].Down <= 0) town?.Away(house, away); }
    public void Apply(List<SimEvent> events) { if (FarPeople.Told.Count > 0 && ReferenceEquals(events, w.Events)) { events.AddRange(FarPeople.Told); FarPeople.Told.Clear(); } if (Main.Arg("shells") != null) Shells(events); Lap.Mark("town events"); food.Apply(events); Lap.Mark("food events"); plants.Apply(events); Lap.Mark("plant events"); Fx.Apply(events, w, Force); army.Apply(events, Force); debris.Apply(events); Splash.Apply(events); Lap.Mark("effect events"); }
    /// <summary>--shells: for pictures in any mode, a camera on the shore and a shell into the sea before it every 0.4 s.</summary>
    Camera3D shore; void Shells(List<SimEvent> events)
    {
        const float a = 3.0f; float c = w.Island.CoastAt(a); Vector3 At(float d, float y) => new(Mathf.Cos(a) * (c + d), y, Mathf.Sin(a) * (c + d)); if (shore == null) { AddChild(shore = new Camera3D { Fov = 55, Far = 6000 }); shore.LookAtFromPosition(At(-4, 4.5f), At(40, 0)); } shore.CallDeferred(Camera3D.MethodName.MakeCurrent);
        if (w.Tick % 24 != 0) return; int k = (int)(w.Tick / 24); var p = At(22 + 7 * (k % 4), 0) + new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * (k * 7 % 5 - 2) * 6; events.Add(new SimEvent(EventKind.Impact, p.X, 0, p.Z, 2.2f, -1, -1));
    }
    /// <summary>Moves the effects on by dt. Draw does it; a picture that plays ahead without drawing calls it for each step.</summary>
    public void Effects(float blend, float dt) { var eye = GetViewport().GetCamera3D(); if (eye == null) return; Fx.Night = look.LampLight; Fx.Wetness = look.Now.Rain; (Fx.Amount, Fx.Puffs.Goal, Fx.Most) = Quality.Now.Id switch { "low" => (0.55f, 1.8f, 1.9f), "medium" => (0.8f, 2.3f, 2.5f), _ => (1f, 2.8f, 3f) }; Fx.Rays(w, Fights ?? w.Fights, blend, dt); army.Draw(Force, eye, blend, dt); soldiers.Draw(Force, eye, blend, dt, look.ShadowReach); debris.Draw(eye, dt); Splash.Draw(dt); Fx.Draw(eye, dt); Lap.Mark("effects"); }
    public void Draw(float blend, ChaseCamera cam, Monster hero, float dt, Vector4? watched = null /* PlantsView.Draw: whom the camera follows, if not the hero */) { if (Skyfall.Moves(w.Setup.Weather) && !look.Warming && weather == w.Setup.Weather.ToString().ToLowerInvariant()) look.Take(Skyfall.At(w.Setup.Weather, w.Setup.Seed, w.Time)); ClearView.Set(w, hero, watched); if (Main.Arg("open") != null && w.Breaking != null && w.Breaking.Houses.Count == 0) { System.Span<int> some = stackalloc int[64]; int n = ((IHouses)w.Town).Near(hero.X, hero.Z, 60, some); for (int i = 0; i < n; i++) w.Breaking.Houses[some[i]] = ((IHouses)w.Town).Open(some[i]); }   /* --open: untouched houses drawn as rooms, to compare with whole ones */ if (Main.Arg("hide") is string no) foreach (var c in GetChildren()) if (c is Node3D n && no.Contains(c.GetType().Name)) n.Visible = false; Ball.Follow(new Vector3(Num.Lerp(hero.PrevX, hero.X, blend), 0, Num.Lerp(hero.PrevZ, hero.Z, blend)), cam.Steady); if (jolt > 0) { cam.Jolt(jolt * Mathf.Clamp(1.4f - cam.GlobalPosition.DistanceTo(jar) / 160, 0, 1)); jolt = 0; } look.Fit(cam.Arm, FarLook.K(hero.R)); look.Feet(hero, blend); Effects(blend, dt); if (gone) { houses?.Draw(blend, w.Time, Main.Arg("shot") != null); Windows(cam, blend, dt); return; } if (Main.Arg("open") != null && w.Breaking != null && w.Breaking.Houses.Count == 0) { System.Span<int> some = stackalloc int[64]; int n = ((IHouses)w.Town).Near(hero.X, hero.Z, 60, some); for (int i = 0; i < n; i++) w.Breaking.Houses[some[i]] = ((IHouses)w.Town).Open(some[i]); }   /* --open: untouched houses drawn as rooms, to compare with whole ones */ beams?.Draw(blend, cam.GlobalPosition, look.LampLight); Lap.Mark("light"); if (crowd != null) crowd.Rain = look.Now.Rain; crowd?.Draw(blend, cam, look.ShadowReach); things?.Draw(cam, look.ShadowReach); pets?.Draw(blend, cam, look.ShadowReach); boats?.Draw(cam, look.ShadowReach, blend); Lap.Mark("people and cars"); town?.Draw(cam, look.ShadowReach); houses?.Draw(blend, w.Time, Main.Arg("shot") != null); Windows(cam, blend, dt); Lap.Mark("town, houses"); plants.Draw(cam, hero, dt, watched, shadow: look.ShadowReach); Lap.Mark("plants"); }
    /* houses between the eye and whom it follows get a window (City/HouseWindows.cs); a camera of another kind that stands elsewhere looks at them as they are */
    /// <summary>Somebody on foot is followed, not a monster: where, and how large; the houses before the eye open for it.</summary>
    public (Vector3 At, float R)? Afoot;
    void Windows(ChaseCamera cam, float blend, float dt) { if (houses != null && Afoot is { } f) { houses.Look(cam.GlobalPosition, f.At, f.R, dt, cam.Current && Main.Arg("nowindow") == null && !look.Warming, Main.Arg("film") != null); return; } if (houses == null || cam?.Who is not { } m) return; float r = Num.Lerp(m.PrevR, m.R, blend); var mid = new Vector3(Num.Lerp(m.PrevX, m.X, blend), Num.Lerp(m.PrevY, m.Y, blend) + 1.1f * r, Num.Lerp(m.PrevZ, m.Z, blend)); float wide = r;
        if (cam.Fight.Other is { } o) { var to = new Vector3(o.X, o.Y + 1.1f * o.R, o.Z) - mid; float l = to.Length(); if (l < 7 * r) { mid += to * 0.5f * cam.Fight.Weight; wide += 0.3f * l * cam.Fight.Weight; } }   /* a duel: the opponent is not to vanish behind a wall either */
        houses.Look(cam.GlobalPosition, mid, wide, dt, cam.Current && cam.Yielding && Main.Arg("nowindow") == null && !look.Warming, Main.Arg("shot") != null); }
    /// <summary>Waits for the trial of the first start, then draws the world once at every level from a few places, so that no drawing program is made in play. The caller covers the screen.</summary>
    static bool toured;
    long tick, built;
    /// <summary>--tour: what each stop of the loading tour took and how many drawing programs it built.</summary>
    void Tell(LookLevel l) { if (Main.Arg("tour") == null) return; long t = (long)Time.GetTicksMsec(), n = Look.Compiled(); if (tick > 0) GD.Print($"TOUR {l.Id} {t - tick} ms, {n - built} programs"); tick = t; built = n; }
    /// <summary>The player asks for a higher level than loading has prepared: a page with a bar while its programs are built, or the first pictures of the match would wait for them. The game stands still behind the settings; where it does not (online) the level changes at once.</summary>
    /// <summary>The page "Preparing the pictures" is up.</summary>
    public static bool Preparing { get; private set; }
    System.Func<Task> again; async void Higher(LookLevel l)
    {
        var q = Quality.It; if (again == null || !GetTree().Paused || look.Warming) { q.Set(l); return; }
        var page = new CanvasLayer { Layer = 100, ProcessMode = ProcessModeEnum.Always }; AddChild(page); var back = new ColorRect { Color = new Color(0.008f, 0.03f, 0.04f), MouseFilter = Control.MouseFilterEnum.Stop }; page.AddChild(back); back.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var text = Ui.UiStyle.Text("Preparing the pictures", 30, 900, Colors.White); back.AddChild(text); text.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center); text.GrowHorizontal = Control.GrowDirection.Both; text.GrowVertical = Control.GrowDirection.Both; var bar = Readying.Bar(back, 28); var word = Readying.Word(back, 56); var tree = GetTree(); void Move() { if (IsInstanceValid(bar)) bar.Value = Readying.Share; } tree.ProcessFrame += Move; Preparing = true;
        ulong from = Time.GetTicksMsec(); long had = Look.Compiled(); try { q.Set(l); word.Visible = Readying.FirstTime; await again(); } catch (System.Exception e) { GD.PushError($"The level could not be prepared: {e}"); } finally { Preparing = false; tree.ProcessFrame -= Move; if (IsInstanceValid(page)) page.QueueFree(); } GD.Print($"LEVEL {l.Id} prepared in {Time.GetTicksMsec() - from} ms, {Look.Compiled() - had} programs");
    }
    public async Task Warm(ChaseCamera cam, Monster hero, System.Action also)
    {
        again = () => Warm(cam, hero, also); if (Readying.Share is 0 or 1) Readying.Begin(); int stops = 0;
        EmptyGuard.Loading = true; var q = Quality.It; if (q.Warming || q.Picking) { cam.LookAtFromPosition(new Vector3(4, 7, 40), new Vector3(0, 9, -80)); Draw(1, cam, hero, 0); also(); }   /* the first start measures in the street, not on the empty beach */ if (!await Patience.Until(this, () => !q.Warming && !q.Picking, 60, "the choice of the graphics level")) q.GiveUp(); ulong from = Time.GetTicksMsec(); if (Main.Arg("tour") != null) GD.Print($"TOUR begins at {from} ms, {Look.Compiled()} programs"); var was = Quality.Now; look.Warming = true; var at = cam.GlobalTransform; float fz = w.Island.CoastAt(Mathf.Pi / 2); float hr = look.Hour; var sky = look.Now; /* the drawing programs of a level depend only on whether the sun has two shadow rings or four: one level of each kind is enough, and of the second kind only the stops that ever built any (--tour, --tour=all) */
        bool fine = false; try
        {
        var tour = new List<LookLevel> { was }; if (!toured) foreach (var l in Quality.Levels) if (Quality.Wanted(l)) if (Main.Arg("tour") == "all" ? l != was : !tour.Exists(o => o.FourSplits == l.FourSplits)) tour.Add(l);
        Unveil.Stops(tour.Count * 6 - (Main.Arg("tour") == "all" ? 0 : 2 * (tour.Count - 1))); foreach (var l in tour) { q.Set(l); look.Hour = hr; look.Now = sky; int stop = 0; foreach (var (p, to) in new[] { (new Vector3(0, 9, fz - 5), new Vector3(0, 12, 0)), (new Vector3(4, 7, 40), new Vector3(0, 9, -80)), (new Vector3(60, 160, 260), new Vector3(0, 0, 0)), (new Vector3(20, 14, fz + 50), new Vector3(0, 0, fz - 30)), (new Vector3(0, -3, fz + 45), new Vector3(0, -7, fz + 90)) }) { stop++; Readying.Stop(stops++, 6 * tour.Count); if (l != was && Main.Arg("tour") != "all" && stop is 2 or 3) continue; Tell(l); cam.LookAtFromPosition(p, to); houses?.Sample(p + (to - p).Normalized() * 14, w.Time); Draw(1, cam, hero, 0); also(); for (int i = 0; i < 2; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); Unveil.Stop(); }
            /* night and rain: lamps, drops and mirrors have programs of their own */
            Readying.Stop(stops++, 6 * tour.Count); Tell(l); look.Hour = 22; look.Now = LookWeather.Of("rain"); cam.LookAtFromPosition(new Vector3(4, 7, 40), new Vector3(0, 5, -80)); houses?.Sample(new Vector3(4, 7, 26), w.Time); Draw(1, cam, hero, 0); also(); for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); Unveil.Stop(); }
        Tell(was); houses?.EndSample(); if (Main.Arg("play") != null) GD.Print($"READY warm-up took {(Time.GetTicksMsec() - from) / 1000f:F1} s"); Safety.Break("tour"); toured = fine = true;
        }
        finally { if (!fine) EmptyGuard.Loading = false; if (IsInstanceValid(this) && IsInsideTree()) { houses?.EndSample(); look.Warming = false; look.Hour = hr; look.Now = sky; look.Dry(sky); q.Set(was); cam.GlobalTransform = at; } }   /* also when something went wrong: the match may not stay in the rain of the tour */
        q.Prepared(was); SeaModels.SeaAnimal.First(); await Shapes2D.Show(this); await Look.Built(this); EmptyGuard.Loading = false;
    }
}
