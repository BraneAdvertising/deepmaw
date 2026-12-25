using System;
using System.Numerics;

namespace Deepmaw.Core.Body;

/// <summary>One foot. While it stands it has a fixed place in the world, so it cannot slide; it moves only through the air.</summary>
public struct Foot
{
    public Vector3 At, From, To;          // the point under the ankle on the ground (world, metres): now, where it left, where it comes down
    public float Yaw, FromYaw, ToYaw;
    public float Air;                     // 0 stands, else 0..1 through the swing
    public float SwingTime, Share, Since;        // seconds the swing takes; seconds it has stood
    public float Lift, Roll;              // height over the ground (radii), heel up + / toes up - (radians)
    public float Curl, Side;              // toes under + / spread - (radians); out to the side (radii)
    public float Vary, Vary2;             // -1..1, new with every step: no two are the same
    public float SlopeX, SlopeZ;          // rise of the ground per metre, frame of the world
    public bool Down => Air <= 0;
}
