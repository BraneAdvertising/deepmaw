using System;
using System.Collections.Generic;
using Godot;

namespace Deepmaw.Ui;

/// <summary>Talking with friends, as it stands on the screen: filled by game/Net/VoiceLine.cs, drawn by ChatHud. Nothing here knows who may see what: whoever must not be seen is not in it.</summary>
public sealed class ChatWords
{
    /// <summary>One line of text; Who "": the game itself says it. Age in seconds.</summary>
    public readonly record struct Said(string Who, string Text, bool Team, float Age);
    /// <summary>Somebody speaks; At: where the head stands in the picture (units of the screen), null: not in it.</summary>
    public readonly record struct Voice(string Who, bool Radio, Vector2? At);
    public readonly List<Said> Lines = new(); public readonly List<Voice> Voices = new();
    /// <summary>A line is being typed; Teams: there are sides in this match, Team: it goes to the own side only.</summary>
    public bool Typing, Teams, Team; public string Text = ""; /* small, over the field while the line goes to all */ public string Warn = "";
    /// <summary>The own microphone sends right now.</summary>
    public bool Mic;
    /// <summary>The wheel of short phrases, and the one that is pointed at.</summary>
    public bool Wheel; public int Pick = -1; public IReadOnlyList<string> Phrases = Array.Empty<string>();
    /// <summary>In the Maker the deed with what is in the hands stands in this corner: everything one row higher.</summary>
    public bool Raised;
    /// <summary>A match as a monster: the frenzy stands over this corner, there is room for three rows.</summary>
    public bool Tight;
    /// <summary>Lobby or last page: the lines stand over the page, two rows on a dark ground.</summary>
    public bool Page;
}

/// <summary>Lines and signs of the talk, low on the left: who speaks, over it the last lines, while typing the field under them. Over whoever speaks and stands in the picture a small sign. Quiet: with nobody speaking and nothing written there is nothing.</summary>
public partial class ChatHud : Control
{
    public ChatWords V = new(); public const float Fades = 8; public const int Most = 5, Open = 8; static int Room(ChatWords v) => v.Page && !v.Typing ? 2 : v.Tight || v.Page ? 3 : v.Typing ? Open : Most; bool drew;
    public override void _Ready() { SetAnchorsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Process(double dt) { bool some = V.Typing || V.Mic || V.Wheel || V.Voices.Count > 0 || V.Lines.Count > 0; if (some || drew) QueueRedraw(); drew = some; }
    static float K(Vector2 z) => Mathf.Clamp(Mathf.Min(z.X / 980, z.Y / 530), 0.4f, 1);
    static float Wide(string s, int px, int weight) => UiStyle.Font(weight).GetStringSize(s, HorizontalAlignment.Left, -1, px).X;
    static int Px(float k) => Math.Max(10, (int)(Block.Px(15) * k));
    void Say(float x, float y, string s, int px, int weight, Color c) { var f = UiStyle.Font(weight); DrawStringOutline(f, new Vector2(x, y), s, HorizontalAlignment.Left, -1, px, Math.Max(3, px / 4), new Color(0, 0, 0, 0.6f * c.A)); DrawString(f, new Vector2(x, y), s, HorizontalAlignment.Left, -1, px, c); }
    /// <summary>A mouth with waves; over the radio a mast with waves on both sides.</summary>
    void Sign(Vector2 at, float r, bool radio, Color c)
    {
        DrawCircle(at, r, UiStyle.Night with { A = 0.85f }); float w = Math.Max(1.5f, 0.14f * r); if (radio) { DrawLine(at + new Vector2(0, -0.15f * r), at + new Vector2(0, 0.6f * r), c, w); DrawCircle(at + new Vector2(0, -0.15f * r), 0.14f * r, c); foreach (int s in new[] { 0, 1 }) DrawArc(at + new Vector2(0, -0.15f * r), 0.48f * r, s * Mathf.Pi - 0.8f, s * Mathf.Pi + 0.8f, 10, c, w); return; }
        DrawColoredPolygon(new[] { at + new Vector2(-0.6f, -0.2f) * r, at + new Vector2(-0.35f, -0.2f) * r, at + new Vector2(-0.02f, -0.48f) * r, at + new Vector2(-0.02f, 0.48f) * r, at + new Vector2(-0.35f, 0.2f) * r, at + new Vector2(-0.6f, 0.2f) * r }, c); foreach (float q in new[] { 0.3f, 0.58f }) DrawArc(at, q * r, -0.75f, 0.75f, 10, c, w);
    }
    /// <summary>Down to here from the foot of the picture the corner belongs to the talk.</summary>
    public static Rect2 At(Vector2 z, ChatWords v) { float k = K(z), h = (v.Typing ? 40 : 32) * k + Room(v) * 1.4f * Px(k), low = z.Y - (v.Page ? 10 : v.Raised ? 64 : 18) * k; return new Rect2(20 * k, low - h, Mathf.Clamp(z.X / 2 - 272 * k, 150 * k, 420 * k) /* the powers stand beside it */, h); }
    public override void _Draw()
    {
        var z = GetViewportRect().Size; float k = K(z); var box = At(z, V); float x = box.Position.X, y = box.End.Y; int px = Px(k);
        foreach (var q in V.Voices) if (q.At is { } p) Sign(new Vector2(Mathf.Clamp(p.X, 30 * k, z.X - 30 * k), Mathf.Clamp(p.Y, 60 * k, z.Y - 60 * k)), 16 * k, q.Radio, UiStyle.Lure);
        if (V.Wheel) Wheel(z, k);
        if (V.Typing) { Field(box, k, px); y -= 40 * k; if (V.Teams && !V.Team && V.Warn.Length > 0) { int s = Math.Max(9, (int)(0.85f * px)); Say(x, y, V.Warn, s, 700, UiStyle.Gold); y -= 1.4f * px; } }
        else if (V.Mic || V.Voices.Count > 0)
        {
            float at = x; void Chip(string s, bool radio, bool mine) { float w = Wide(s, px, 700) + 36 * k; if (at + w > 0.45f * z.X && at > x) return; DrawStyleBox(UiStyle.Box(UiStyle.Night, 4), new Rect2(at, y - 26 * k, w, 26 * k)); if (mine) DrawCircle(new Vector2(at + 13 * k, y - 13 * k), 5 * k, UiStyle.Red); else Sign(new Vector2(at + 14 * k, y - 13 * k), 11 * k, radio, UiStyle.Lure); DrawString(UiStyle.Font(700), new Vector2(at + 28 * k, y - 13 * k + 0.36f * px), s, HorizontalAlignment.Left, -1, px, UiStyle.Bone); at += w + 6 * k; }
            if (V.Mic) Chip("You", false, true); foreach (var q in V.Voices) Chip(q.Who, q.Radio, false); y -= 32 * k;
        }
        int most = Room(V) - (V.Typing && V.Teams && !V.Team && V.Warn.Length > 0 ? 1 : 0), shown = 0; if (V.Page && (V.Typing || V.Lines.Count > 0 && V.Lines[^1].Age < Fades)) DrawStyleBox(UiStyle.Box(UiStyle.Night with { A = 0.94f }, 4), new Rect2(x - 10 * k, y - (most + 0.1f) * 1.4f * px, box.Size.X + 20 * k, (most + 0.45f) * 1.4f * px)); for (int i = V.Lines.Count - 1; i >= 0 && shown < most; i--)
        {
            var l = V.Lines[i]; float a = V.Typing ? 1 : Mathf.Clamp(Fades - l.Age, 0, 1); if (a <= 0) break; string who = l.Who.Length == 0 ? "" : l.Who + (l.Team ? " (team)" : "") + ":  "; var rows = Rows(l.Text, px, box.Size.X, Wide(who, px, 800)); if (shown > 0 && shown + rows.Count > most) break;
            for (int r = rows.Count - 1; r >= 0; r--, shown++) { float from = x; if (r == 0 && who.Length > 0) { Say(x, y, who, px, 800, new Color(l.Team ? UiStyle.Lure : UiStyle.Gold, a)); from += Wide(who, px, 800); } Say(from, y, rows[r], px, 600, new Color(who.Length > 0 ? UiStyle.Bone : UiStyle.Dim, a)); y -= 1.4f * px; }
        }
    }
    /// <summary>A long line goes on under itself, three rows at most.</summary>
    static List<string> Rows(string s, int px, float room, float first)
    {
        var o = new List<string>(); string now = ""; foreach (string w in s.Split(' ')) { string next = now.Length == 0 ? w : now + " " + w; if (Wide(next, px, 600) <= room - (o.Count == 0 ? first : 0) || now.Length == 0) { now = next; continue; } if (o.Count == 2) { now += " \u2026"; break; } o.Add(now); now = w; } o.Add(now); while (Wide(o[^1], px, 600) > room && o[^1].Length > 4) o[^1] = o[^1][..^2] + "\u2026"; return o;
    }
    void Field(Rect2 box, float k, int px)
    {
        var f = new Rect2(box.Position.X, box.End.Y - 32 * k, box.Size.X, 32 * k); DrawStyleBox(UiStyle.Box(UiStyle.Night with { A = 0.92f }, 4, V.Team ? UiStyle.Lure : UiStyle.Gold, 2), f); string to = V.Teams ? V.Team ? "Team" : "All" : "All"; float x = f.Position.X + 10 * k, y = f.GetCenter().Y + 0.36f * px; DrawString(UiStyle.Font(850), new Vector2(x, y), to, HorizontalAlignment.Left, -1, px, V.Team ? UiStyle.Lure : UiStyle.Gold); x += Wide(to, px, 850) + 10 * k;
        float keys = V.Teams ? Glyph.Wide("Tab", (int)(0.8f * px)) + Wide(V.Team ? "All" : "Team", (int)(0.85f * px), 700) + 14 * k : 0, room = f.End.X - x - keys - 12 * k; string t = V.Text; while (t.Length > 0 && Wide(t, px, 600) > room) t = t[1..]; /* the end is what one looks at */ DrawString(UiStyle.Font(600), new Vector2(x, y), t, HorizontalAlignment.Left, -1, px, UiStyle.Bone); if (UiSettings.LessMotion || Time.GetTicksMsec() / 500 % 2 == 0) DrawRect(new Rect2(x + Wide(t, px, 600) + 2 * k, y - 0.8f * px, 2 * k, px), UiStyle.Bone);
        if (V.Teams) { float at = f.End.X - keys + 2 * k; int small = (int)(0.8f * px); Glyph.Draw(this, "Tab", at, f.GetCenter().Y, small); DrawString(UiStyle.Font(700), new Vector2(at + Glyph.Wide("Tab", small) + 5 * k, y), V.Team ? "All" : "Team", HorizontalAlignment.Left, -1, (int)(0.85f * px), UiStyle.Dim); }
    }
    void Wheel(Vector2 z, float k)
    {
        var o = new Vector2(z.X / 2, 0.52f * z.Y); var r = new Vector2(210 * k, Mathf.Min(140 * k, 0.27f * z.Y)); int n = V.Phrases.Count; for (int i = 0; i < n; i++)
        {
            var p = o + Vector2.FromAngle(Mathf.Tau * i / n - Mathf.Pi / 2) * r; bool on = i == V.Pick; int px = Math.Max(10, (int)((on ? 20 : 17) * k)); float w = Wide(V.Phrases[i], px, on ? 800 : 650); DrawStyleBox(UiStyle.Box(UiStyle.Night, 4, on ? UiStyle.Lure : new Color(UiStyle.Bone, 0.14f), on ? 2 : 1), new Rect2(p.X - w / 2 - 12 * k, p.Y - 17 * k, w + 24 * k, 34 * k)); DrawString(UiStyle.Font(on ? 800 : 650), new Vector2(p.X - w / 2, p.Y + 0.36f * px), V.Phrases[i], HorizontalAlignment.Left, -1, px, on ? Colors.White : UiStyle.Bone);
        }
        string t = V.Pick < 0 ? "Point at a phrase, then let go" : V.Teams && V.Team ? "To your team" : "To all"; int s = Math.Max(10, (int)(Block.Px(15) * k)); Say(o.X - Wide(t, s, 700) / 2, o.Y - r.Y - 34 * k, t, s, 700, UiStyle.Bone);
    }
}
