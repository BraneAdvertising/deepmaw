"""Check the support-painted black projects against the matched inlay kit."""

from hashlib import sha256
from pathlib import Path
import re
import sys
from zipfile import ZipFile

import lib3mf

from abyssal_print import DEFAULT


def check(folder, old, new, blocked, enforced, paint_digest):
    """Projects may differ only by title and support paint."""
    src, dst = (folder / f"{name}.3mf" for name in (old, new))
    model = lib3mf.get_wrapper().CreateModel()
    reader = model.QueryReader("3mf")
    reader.ReadFromFile(str(dst))
    # lib3mf 2.5.0 reports one unknown-attribute warning per painted face.
    # The comparison below also forbids changes to any other attributes.
    warnings = reader.GetWarningCount()
    assert warnings in (0, blocked + enforced)
    assert all(reader.GetWarning(i)[0] == 32935 for i in range(warnings))
    assert model.GetMeshObjectByID(1).IsManifoldAndOriented()
    with ZipFile(src) as baseline, ZipFile(dst) as painted:
        assert painted.testzip() is None
        assert set(baseline.namelist()) == set(painted.namelist())
        for name in baseline.namelist():
            b = painted.read(name)
            if name == "3D/3dmodel.model":
                assert b.count(b' paint_supports="8"') == blocked
                assert b.count(b' paint_supports="4"') == enforced
                # Pin the actual triangles checked in the Bambu slice, so
                # shifting a blocker without changing its area fails too.
                marks = re.findall(rb'<triangle [^>]+ paint_supports="[48]"/>', b)
                assert len(marks) == blocked + enforced
                assert sha256(b"".join(marks)).hexdigest() == paint_digest
                b = re.sub(rb' paint_supports="[48]"', b"", b)
            if name in ("3D/3dmodel.model", "Metadata/model_settings.config"):
                b = b.replace(
                    new.replace("-", " ").encode(), old.replace("-", " ").encode()
                )
            assert b == baseline.read(name), (dst, name)
    print(
        "PASS",
        new,
        "unchanged mesh and profile,",
        blocked,
        "blocked and",
        enforced,
        "enforced faces",
    )


if __name__ == "__main__":
    root = Path(sys.argv[1]) if len(sys.argv) > 1 else DEFAULT / "Glue-In"
    check(
        root,
        "13-Optional-Socket-Samples-A1",
        "15-Open-Slot-Samples-A1",
        11663,
        0,
        "3629459441c852efbcb4e1707636a97e555e75c6a765cca00a9c83efb6295580",
    )
    check(
        root,
        "11-Unbroken-Scales-A1",
        "14-Open-Inlay-Slots-A1",
        74390,
        1,
        "171878ad6d00f1908a3af3baaba7c8d50f12c93cad6496efb2336e7987a92f4b",
    )
