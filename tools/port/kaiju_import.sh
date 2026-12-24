#!/bin/bash
# How Godot stores the monsters' pictures: compressed for the graphics card (a quarter of the memory or less). Run after new pictures came in, then import: bash tools/port/kaiju_import.sh
cd "$(dirname "$0")/../../godot/assets/kaiju" || exit 1
for f in *.webp.import; do n=0; case $f in *_normal.webp.import|*_torn.webp.import) n=1;; esac
  sed -i -e 's/^compress\/mode=.*/compress\/mode=2/' -e "s/^compress\/normal_map=.*/compress\/normal_map=$n/" -e 's/^mipmaps\/generate=.*/mipmaps\/generate=true/' -e 's/^detect_3d\/compress_to=.*/detect_3d\/compress_to=0/' "$f"; done
sed -i 's/^mipmaps\/preserve_alpha_test_coverage=.*/mipmaps\/preserve_alpha_test_coverage=true/' gormaul_f?_basecolor.webp.import   # its hair is cut out at 0.5: without this it gets bald with distance
