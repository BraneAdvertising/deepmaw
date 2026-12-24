#!/bin/bash
# How Godot stores the monsters' pictures: compressed for the graphics card, with mipmaps. Run after tools/port/kaiju_maps.py and a first import, then import again: bash tools/port/kaiju_import.sh
cd "$(dirname "$0")/../../godot/assets/kaiju/hide" || exit 1
for f in *.webp.import; do n=0; case $f in *_torn.webp.import|*_relief.webp.import) n=1;; esac
  sed -i -e 's/^compress\/mode=.*/compress\/mode=2/' -e "s/^compress\/normal_map=.*/compress\/normal_map=$n/" -e 's/^mipmaps\/generate=.*/mipmaps\/generate=true/' -e 's/^detect_3d\/compress_to=.*/detect_3d\/compress_to=0/' "$f"; done
sed -i -e 's/^mipmaps\/preserve_alpha_test_coverage=.*/mipmaps\/preserve_alpha_test_coverage=true/' -e 's/^mipmaps\/alpha_test_threshold=.*/mipmaps\/alpha_test_threshold=0.42/' gormaul_f?_skin.webp.import   # its hair is cut out of the picture at 0.42 (KaijuModel.Plain): without this it gets bald with distance
