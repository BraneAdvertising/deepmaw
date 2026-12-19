// Invoke the same narrow-band surface reconstruction used for the textured export,
// on a local Z-up decoder dump. Pass the library namespace as CORE at compile time.
#include "remesh_dc.h"
#include "tri_bvh.h"
#include "uv_bake.h"
#include <algorithm>
#include <cmath>
#include <cstdio>
#include <fstream>
#include <iostream>

int main(int argc, char** argv) {
    if (argc != 3) {
        std::cerr << "usage: shell decoded.bin model.bin\n";
        return 1;
    }
    std::ifstream in(argv[1], std::ios::binary);
    int32_t nv = 0, nf = 0;
    in.read(reinterpret_cast<char*>(&nv), 4);
    in.read(reinterpret_cast<char*>(&nf), 4);
    if (!in || nv < 3 || nf < 1 || nv > 10000000 || nf > 20000000) return 2;
    CORE::Mesh raw;
    raw.verts.resize(3 * nv);
    raw.faces.resize(3 * nf);
    in.read(reinterpret_cast<char*>(raw.verts.data()), 12 * nv);
    in.read(reinterpret_cast<char*>(raw.faces.data()), 12 * nf);
    if (!in || in.peek() != EOF) return 3;
    for (float v : raw.verts) if (!std::isfinite(v) || std::abs(v) > 1) return 4;
    for (auto i : raw.faces) if (i < 0 || i >= nv) return 5;
    constexpr int res = 512;
    CORE::weld_vertices(raw.verts, raw.faces, nullptr, 1.f / (res * 8));
    CORE::fill_small_holes(raw.faces);
    auto index = CORE::TriBvh::build(raw.verts.data(), raw.V(), raw.faces.data(), raw.F());
    auto shell = CORE::remesh_narrow_band_dc(raw.verts.data(), raw.V(), raw.faces.data(),
                                             raw.F(), index, res, 1);
    if (!shell.F()) return 6;
    CORE::clean_mesh(shell.V(), shell.faces);
    auto dropped = CORE::drop_small_components(shell.verts, shell.faces, .02f);
    nv = shell.V();
    nf = shell.F();
    std::cout << "dropped " << dropped << " components, V=" << nv << " F=" << nf << "\n";
    auto file = std::fopen(argv[2], "wbx");
    if (!file) return 7;
    bool ok = std::fwrite(&nv, 4, 1, file) && std::fwrite(&nf, 4, 1, file)
        && std::fwrite(shell.verts.data(), 12, nv, file) == size_t(nv)
        && std::fwrite(shell.faces.data(), 12, nf, file) == size_t(nf);
    return std::fclose(file) || !ok ? 8 : 0;
}
