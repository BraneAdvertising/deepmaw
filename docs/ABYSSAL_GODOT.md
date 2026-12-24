# Abyssal in Godot

Open `godot/project.godot` with the **Godot 4.8 .NET** editor and the
**.NET 10 SDK**. Let the editor import the assets, build the C# project
and run it. In **Hunt**, choose **Duel**, **Feast** or **Free Play** and
select **Abyssal**. Duel also lets you pick Abyssal as the opponent.
Use the same build on all machines when playing together. The story
keeps its scripted cast and Survival still puts you on foot.

The browser game still starts from `index.html`. Both versions use
`kaiju/abyssal/abyssal.glb` as the source for all four sizes. The native
game keeps one skeleton active as Abyssal grows and switches between the
three mesh detail levels for distance. The separate hatchling study is
outside this in-game model. Abyssal uses its own roar and shares the
other deep-water sounds and bite tuning with Deepmaw.

## Updating and checking the assets

Run `python3 -I tools/port/abyssal.py` after changing the source model,
scale map, portrait or roar. The converter adds the native spine joints
and stores the charge data in UV2 and vertex alpha. Keep this model out
of the multipart `*_f?.glb` baking step, which discards those channels.
Reimport the changed assets in the editor.

From the repository root, `bash tools/test/abyssal_godot.sh` checks the
four generated assets and runs the focused simulation tests with one
build worker. Set `GODOT` to the Godot .NET executable to also check the
imported scene, picker, jaw, detail levels and independent glow on two
monsters. That check uses the headless renderer and needs the assets
imported first.
