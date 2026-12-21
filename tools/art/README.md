Monster art on white (docs/art/monsters/*.png, 2048x2048), rendered from the game's own GLB models (form 3) in in-game poses.

Commands used (from this folder, H_ROOT = repo root, any free H_PORT, NODE_PATH=/opt/node22/lib/node_modules):
  SP=deepmaw OUT=raw MODE=deepmaw:swipe ROAR=7 LOOK=-0.1 SIZE=2800 YAW=deepmaw:40 node render_poses.js
  SP=skritch OUT=raw MODE=skritch:swipe ROAR=4 LOOK=-0.1 SIZE=2800 YAW=skritch:45 node render_poses.js
  SP=ferrox,gormaul OUT=raw ROAR=10 LOOK=0.15 SIZE=2800 YAW=ferrox:25,gormaul:22 node render_poses.js
  python3 crop.py raw/<sp>.png ../../docs/art/monsters/<sp>.png 2048
MODE: roar (default), stalk, swipe. ROAR: frames into the pose. YAW: camera degrees off the face. LOOK: camera height (negative = above).
