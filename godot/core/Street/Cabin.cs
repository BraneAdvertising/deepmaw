namespace Deepmaw.Core;

/// <summary>The inside of a vehicle, for everybody who builds one: the cars of the town (game/Street/CarShapes.cs, shaders/street/car.gdshader, where it is only looked up behind the glass) and those that are made by words. So seats, wheel and heads stand
/// at the same places in both. All in metres from the HEAD of the driver (its middle: Head(x), y, z); x to the left, y up, z ahead.</summary>
public static class Cabin
{
    /// <summary>Driver and the one beside: so far left and right of the middle. Narrow cars (under 1.6 m) stay under it: share of the width.</summary>
    public const float Side = 0.37f, SideOfWidth = 0.205f;
    /// <summary>Seat: top of the cushion under the head, its half width, thickness and length; it begins so far behind the head.</summary>
    public const float Cushion = -0.72f, HalfWide = 0.24f, Thick = 0.14f, Long = 0.50f, Behind = -0.22f;
    /// <summary>Its back: up to here, so thick, leaning back so many degrees; the rest for the head: middle, half sizes.</summary>
    public const float BackTop = -0.10f, BackThick = 0.11f, Lean = 14, RestY = -0.01f, RestZ = -0.20f, RestHalfWide = 0.13f, RestHalfHigh = 0.09f;
    /// <summary>The wheel: middle under and before the head, radius, how far it leans towards the driver (0: upright).</summary>
    public const float WheelY = -0.43f, WheelZ = 0.42f, WheelR = 0.185f, WheelLean = 24;
    /// <summary>The board under the windscreen: its top edge, where it begins; the floor.</summary>
    public const float BoardTop = -0.36f, BoardZ = 0.56f, Floor = -1.02f;
    /// <summary>The next row of seats (one bench in a car), so far behind; in a bus every row.</summary>
    public const float Row = 0.86f, BusRow = 0.80f;
}
