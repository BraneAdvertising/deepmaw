# Abyssal · Stand to roar

[Open the local player](local/motion/index.html) · [Watch the textured shot](local/motion/Stand-to-roar.mp4) · [Check the bones](local/motion/Rig.mp4) · [Open the rigged scene](local/motion/Abyssal.blend)

The animation runs for 128 frames at 24 fps. Both videos are silent. In the player, switch views to inspect the same moment. Drag the slider, use the arrow keys, or slow playback to half or quarter speed. The textured camera moves closer as he roars. The rig camera stays fixed, with gold for the body, head and tail, cyan for the near legs and violet for the far legs.

| Frame | Action |
| --- | --- |
| 1 | The [open-jaw standing sculpt](local/portraits/Final/Open/Study.blend) at rest, with a 54° gape. |
| 29, 46, 65, 76 | Left hind, right fore, right hind and left fore paws land in turn. |
| 79 | His weight settles and the head dips. |
| 95 | The chest drives up and the head tips back. The tongue follows the lift. |
| 128 | The jaw settles to 79°. The limb joints and jaw hinge reach the [roar portrait](local/portraits/Final/Roar/Roar.blend) targets. |

The whole move uses the same head, feet, torso and tail. The earlier static roar study extended the tail, so the animated tip curls closer to the hips. Each link in the 28-bone tail keeps its standing length. No scale channels are animated. The skin deforms at the joints, and the tongue has a separate curl shape.

## Edit the performance

Open the scene in Blender 4.5. Select **Abyssal Rig** in the Outliner, turn on **Show Overlays** in the viewport header and choose **Pose Mode**. The timeline has named pose markers. The root moves the pelvis. The spine, neck, skull, jaw, tail and leg bones rotate. Each side's legs have a separate bone collection. The jaw follows the skull. The six eye inserts and teeth follow their corresponding bones. The tongue’s **Roar curl** shape key is on the Tongue mesh.

The leg solver baked the motion to editable rotations on each frame. For broad changes to the timing or paw placement, edit `KEYS` and `STEPS` in the builder and rebuild. There are no live foot targets. The rig uses the high-density portrait sculpt with packed textures. Real-time playback may skip frames on slower machines. The lighter game meshes are unchanged.

## Rebuild locally

Run from the repository root with the [portrait inputs](POSES.md), Blender 4.5, FFmpeg with libx264 and the project's Playwright installation with Chrome. The output folder must be new. Local scenes, images and video stay outside Git.

```zsh
set -e
BLENDER=/Applications/Blender.app/Contents/MacOS/Blender
FFMPEG=ffmpeg
blender_motion() {
  "$BLENDER" --background --factory-startup --disable-autoexec "$@"
}
BASE=art/Abyssal-study/local
export MOTION="$BASE/motion-$(date +%Y%m%d-%H%M%S)"
blender_motion "$BASE/portraits/Final/Open/Study.blend" --python-exit-code 1 --python tools/art/study/motion.py -- "$MOTION"
blender_motion "$MOTION/Abyssal.blend" --python-exit-code 1 --python tools/test/abyssal_motion.py
blender_motion "$MOTION/Abyssal.blend" -o "$PWD/$MOTION/frames/" -a
blender_motion "$MOTION/Abyssal.blend" --python-exit-code 1 --python tools/art/study/abyssal_bones.py -- "$MOTION/bones"
encode_motion() {
  "$FFMPEG" -hide_banner -loglevel error -framerate 24 -start_number 1 -i "$MOTION/$1/%04d.png" -c:v libx264 -crf 16 -pix_fmt yuv420p -profile:v high -preset fast -movflags +faststart -an -n "$MOTION/$2.mp4"
}
encode_motion frames Stand-to-roar
encode_motion bones Rig
cp tools/art/study/motion.html "$MOTION/index.html"
node tools/test/abyssal_player.cjs
```

The animation test reads the evaluated Blender scene at every frame. It checks bone lengths and scale, the rigid skull surface, eight foot contact intervals, tooth clearance, face attachments, camera framing, packed textures and end positions against the saved joint records. Maximum bone length error was 0.00000144 scene units or less. Maximum displacement of any planted paw sample was under 0.000005. The stage intersects the lowest claw tips by up to 0.0261 units, as in the standing scene. Opposing tooth surfaces had zero intersections. The test does not check every skin fold for self-intersection.
