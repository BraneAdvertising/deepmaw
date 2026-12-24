#!/usr/bin/env python3
# One material file for each shader of the game, so that the exporter sees them and puts them translated into the package (shader_baker looks only at materials that lie in files; ours are made in the program).
# python3 -I tools/port/bake.py   writes godot/shaders/baked/ (not in git); game.sh runs it before the export. The engine's plain materials that the program makes are in godot/shaders/plain (--savemats, Look/PlainMaterials.cs).
import glob, os, shutil
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../godot')); shutil.rmtree('shaders/baked', ignore_errors=True); os.makedirs('shaders/baked'); n = 0
for f in sorted(glob.glob('shaders/**/*.gdshader', recursive=True)):
    name = f[8:-9].replace('/', '_'); n += 1
    open(f'shaders/baked/{name}.tres', 'w').write(f'[gd_resource type="ShaderMaterial" load_steps=2 format=3]\n\n[ext_resource type="Shader" path="res://{f}" id="1"]\n\n[resource]\nshader = ExtResource("1")\n')
print(f'{n} shaders to be translated')
