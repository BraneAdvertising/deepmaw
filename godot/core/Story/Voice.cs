using System; using System.Collections.Generic; using System.Text.Json;
namespace Deepmaw.Core.Story;

/// <summary>One recorded line: where it lies in its file (seconds) and what the subtitle says. Way: how it sounds (reel, radio, pa, tinny, near, air or nothing: the narrator as recorded).</summary>
public sealed record Line(string Id, string Who, string Text, string Caption, string File, float Off, float Dur, string Way);

/// <summary>The recorded lines (snd/vo/lines.json of the web version, web: js/vo.js). A text that was never recorded is shown for as long as it takes to read.</summary>
public sealed class Voice
{
    static readonly Dictionary<string, string> Names = new() { ["narrator"] = "", ["dispatch"] = "Dispatch", ["officer_a"] = "Officer", ["officer_b"] = "Officer", ["hospital"] = "St. Mercy", ["military"] = "Control", ["ferrox"] = "FERROX", ["news"] = "News", ["beach"] = "Beach" };
    readonly Dictionary<string, Line> byText = new(StringComparer.OrdinalIgnoreCase); public int Count => byText.Count;
    /// <summary>Without json: nothing is recorded, everything still runs.</summary>
    public Voice(string json = null)
    {
        if (json == null) return; using var doc = JsonDocument.Parse(json);
        foreach (var v in doc.RootElement.EnumerateObject())
        {
            if (v.Value.ValueKind != JsonValueKind.Array) continue; foreach (var e in v.Value.EnumerateArray())
            {
                string S(string k) => e.TryGetProperty(k, out var x) && x.ValueKind == JsonValueKind.String ? x.GetString() : ""; float N(string k) => e.TryGetProperty(k, out var x) && x.ValueKind == JsonValueKind.Number ? x.GetSingle() : 0; if (N("dur") <= 0) continue;
                string where = S("where"), who = where switch { "beach radio" => "Beach radio", "lifeguard" => "Lifeguard", "barker" => "Hot dog man", "mother" => "A mother", "man" => "A man", "observer" => "Observer", _ => Names.GetValueOrDefault(v.Name, v.Name) };
                string way = v.Name switch { "narrator" => S("ch") == "p" ? "reel" : "", "dispatch" or "officer_a" or "officer_b" => "radio", "military" => where == "base pa" ? "pa" : "radio", "hospital" => where == "pa" ? "pa" : "near", "news" => "air", "beach" => where == "beach radio" ? "tinny" : where == "lifeguard" ? "pa" : "near", _ => "" };
                var l = new Line(S("id"), who, S("text"), S("caption"), S("f"), N("off"), N("dur"), way); byText.TryAdd(l.Caption, l); byText.TryAdd(l.Text, l);
            }
        }
    }
    public Line Find(string text) => byText.GetValueOrDefault(text) ?? new Line("", "", text, text, "", 0, Reading(text), "");
    /// <summary>Seconds it takes to read a text.</summary>
    public static float Reading(string t) => Math.Clamp(1.2f + 0.045f * t.Length, 1.5f, 6.5f);
    public float Length(string text) => Find(text).Dur;
}
