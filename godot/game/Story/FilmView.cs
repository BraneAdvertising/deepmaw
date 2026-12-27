using System; using Deepmaw.Ui; using Godot;
namespace Deepmaw.Story;

/// <summary>What lies over the picture while a scene runs: the bars, the newsreel's black and white, black, the title card, and the word how to skip. Under the subtitles of the interface.</summary>
public partial class FilmView : CanvasLayer
{
    ColorRect film, black, top, low; ShaderMaterial look; Label title, sub, skip; VBoxContainer card; float bars, dark, darkTo, darkIn = 1, cardAge = 99, cardFor = 1, t, shown; public bool Film; public float Flash; public float Bar { get; private set; }
    public override void _Ready()
    {
        Layer = 5; ColorRect Full(Color c) { var r = this.Add(new ColorRect { Color = c, MouseFilter = Control.MouseFilterEnum.Ignore }); r.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); return r; }
        film = Full(Colors.White); film.Material = look = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/story/film.gdshader") }; black = Full(Colors.Black); black.Color = new Color(0, 0, 0, 0); top = this.Add(new ColorRect { Color = Colors.Black }); low = this.Add(new ColorRect { Color = Colors.Black });
        top.AnchorRight = 1; low.AnchorRight = 1; low.AnchorTop = low.AnchorBottom = 1; card = this.Add(new VBoxContainer { Alignment = BoxContainer.AlignmentMode.End }); card.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); card.AnchorLeft = 0.06f; card.AnchorBottom = 0.72f; card.AddThemeConstantOverride("separation", 2);
        sub = card.Add(UiStyle.Text("", 20, 700, UiStyle.Bone)); title = card.Add(UiStyle.Text("", 74, 900, Colors.White)); foreach (var l in new[] { sub, title }) { l.AddThemeConstantOverride("outline_size", 0); l.AddThemeConstantOverride("shadow_outline_size", 14); l.AddThemeColorOverride("font_shadow_color", new Color(0, 0, 0, 0.4f)); l.AddThemeConstantOverride("shadow_offset_y", 2); }
        skip = this.Add(UiStyle.Text("", 15, 650, UiStyle.Dim)); skip.AnchorLeft = skip.AnchorRight = skip.AnchorTop = skip.AnchorBottom = 1; skip.GrowHorizontal = Control.GrowDirection.Begin; skip.GrowVertical = Control.GrowDirection.Begin; skip.OffsetRight = -34; skip.OffsetBottom = -24; foreach (var c in new Control[] { top, low, card, title, sub, skip }) c.MouseFilter = Control.MouseFilterEnum.Ignore;
    }
    /// <summary>The scene is skipped: its title would lie over the play and its lines.</summary>
    public void Skipped() { cardAge = 99; mute = 0.7f; } float mute;
    public void Card(string words, string above, float secs) { if (mute > 0) return; title.Text = words; sub.Text = above ?? ""; cardFor = secs; cardAge = 0; }
    public void Fade(float to, float secs) { darkTo = to; darkIn = MathF.Max(0.001f, secs); if (secs <= 0) dark = to; else rate = MathF.Abs(to - dark) / darkIn; } float rate = 1;
    public void Step(float dt, bool scene, string key)
    {
        t += dt; mute -= dt; shown = scene ? shown + dt : 0; bars = Mathf.MoveToward(bars, scene ? 1 : 0, dt * 2.5f); if (!scene) { darkTo = 0; rate = 2; Film = false; } dark = Mathf.MoveToward(dark, darkTo, rate * dt); black.Color = new Color(0, 0, 0, dark);
        var size = GetViewport().GetVisibleRect().Size; float h = MathF.Max(0, (size.Y - size.X / 2.35f) / 2) * bars * bars * (3 - 2 * bars); top.OffsetBottom = h; low.OffsetTop = -h; Bar = h; film.Visible = Film; if (Film) { look.SetShaderParameter(Names.Of("clock"), t); look.SetShaderParameter(Names.Of("flash"), Flash); }
        cardAge += dt; card.Visible = cardAge < cardFor; card.Modulate = new Color(1, 1, 1, Math.Clamp(MathF.Min(cardAge / 0.45f, (cardFor - cardAge) / 0.5f), 0, 1)); skip.Visible = scene && shown > 1; skip.Text = key; skip.Modulate = new Color(1, 1, 1, Math.Clamp(shown - 1, 0, 1));
    }
}
