using Godot;

namespace Deepmaw;

/// <summary>One of every kind of flat shape, drawn for a few pictures while a game loads, so faint that nobody sees it: the engine builds the drawing program of a kind of shape when the first of it is drawn (a soft arc is another than a rectangle), and a ring or a gauge that first shows in the middle of play makes that picture wait. Knows nothing of this game.</summary>
public partial class Shapes2D : Control
{
    /// <summary>Puts it over the picture of this node; ends after a few pictures, when it is gone again.</summary>
    public static async System.Threading.Tasks.Task Show(Node on, int pictures = 3)
    {
        var layer = new CanvasLayer { Layer = 99 }; on.AddChild(layer); var s = new Shapes2D { MouseFilter = MouseFilterEnum.Ignore, Size = new Vector2(64, 64) }; layer.AddChild(s);
        for (int i = 0; i < pictures; i++) { await on.ToSignal(on.GetTree(), SceneTree.SignalName.ProcessFrame); if (IsInstanceValid(s)) s.QueueRedraw(); } if (IsInstanceValid(layer)) layer.QueueFree();
    }
    public override void _Draw()
    {
        var c = new Color(1, 1, 1, 0.004f); var a = new Vector2(4, 4); var b = new Vector2(20, 12); var three = new[] { a, b, new Vector2(4, 20) }; var tints = new[] { c, c, c };
        DrawRect(new Rect2(a, b), c); DrawRect(new Rect2(a, b), c, false, 2); DrawRect(new Rect2(a, b), c, false, 2, true); DrawLine(a, b, c); DrawLine(a, b, c, 2); DrawLine(a, b, c, 2, true); DrawDashedLine(a, b, c, 2); DrawPolyline(three, c); DrawPolyline(three, c, 2); DrawPolyline(three, c, 2, true); DrawMultiline(new[] { a, b }, c);
        DrawArc(b, 6, 0, Mathf.Tau, 16, c); DrawArc(b, 6, 0, Mathf.Tau, 16, c, 2); DrawArc(b, 6, 0, Mathf.Tau, 16, c, 2, true); DrawCircle(b, 5, c); DrawCircle(b, 5, c, false, 2, true); DrawColoredPolygon(three, c); DrawPolygon(three, tints); DrawPrimitive(three, tints, three);
        DrawString(GetThemeDefaultFont(), new Vector2(4, 40), "Aa", modulate: c); DrawStringOutline(GetThemeDefaultFont(), new Vector2(4, 40), "Aa", size: 2, modulate: c); DrawStyleBox(new StyleBoxFlat { BgColor = c, BorderColor = c, BorderWidthLeft = 1, CornerRadiusTopLeft = 4, ShadowColor = c, ShadowSize = 2 }, new Rect2(a, b));
    }
}
