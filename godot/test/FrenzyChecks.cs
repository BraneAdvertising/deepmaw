using System; using System.Diagnostics; using Deepmaw.Core; using static Deepmaw.Tests.T;
namespace Deepmaw.Tests;

/// <summary>The frenzy meter.</summary>
static class FrenzyChecks
{
  public static void Run()
  {
    { var f = new Frenzy(); for (int i = 0; i < 12; i++) { f.Ate(0.08f, 1); f.Step(0.2f); } int up = f.Mult; double s = f.Score; var crumbs = new Frenzy(); for (int i = 0; i < 600; i++) { crumbs.Ate(0.0002f, 0.001f); crumbs.Step(World.Dt); } f.Step(4); bool over = f.Mult == 1 && f.Chain == 0; f.Swallowed(); Check("frenzy: quick meals multiply, crumbs do not, a pause ends it, a rival counts four", up >= 3 && crumbs.Mult == 1 && over && f.Chain == 4 && f.Mult == 2 && f.Score == s + Frenzy.RivalPoints, $"x{up}, {s:F0} points"); }
  }
}
