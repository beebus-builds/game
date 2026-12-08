"""Package the built players into ready-to-ship archives under Dist/."""

from __future__ import annotations

import os
import shutil
import sys
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
DIST = ROOT / "Dist"
BUILDS = ROOT / "Builds"

PLATFORM_README = """FORMULA RACER
=============

{title}

{launch}

Controls
--------
W / Up ............ accelerate
S / Down .......... brake / reverse
A D / Left Right .. steer
Space ............. handbrake
C ................. change camera
R ................. restart race
Esc / P ........... pause

Touch controls are enabled by default on Android and can be enabled from the
main menu on desktop.

The game builds its circuit, cars, textures and audio at runtime. Keep all
files in this folder together when moving the build.
"""


def is_executable(path: Path) -> bool:
    name = path.name
    if name.endswith(".x86_64") or name.endswith(".exe"):
        return True
    posix = path.as_posix()
    return "Contents/MacOS/" in posix or "Contents/Frameworks/" in posix


def add_tree(zf: zipfile.ZipFile, folder: Path, prefix: str) -> None:
    for path in sorted(folder.rglob("*")):
        rel = path.relative_to(folder)
        if path.is_file() and (path.suffix.lower() == ".log" or path.name.startswith("autoshot_")):
            continue
        arc = f"{prefix}/{rel.as_posix()}"
        if path.is_dir():
            info = zipfile.ZipInfo(arc + "/")
            info.external_attr = (0o40755 << 16) | 0x10
            zf.writestr(info, b"")
            continue
        mode = 0o755 if is_executable(path) else 0o644
        info = zipfile.ZipInfo(arc)
        info.external_attr = mode << 16
        info.compress_type = zipfile.ZIP_DEFLATED
        with path.open("rb") as src, zf.open(info, "w") as dst:
            shutil.copyfileobj(src, dst, 1024 * 1024)


def add_text(zf: zipfile.ZipFile, arc: str, text: str) -> None:
    info = zipfile.ZipInfo(arc)
    info.external_attr = 0o644 << 16
    info.compress_type = zipfile.ZIP_DEFLATED
    zf.writestr(info, text.encode("utf-8"))


def package(folder: Path, zip_name: str, prefix: str, title: str, launch: str) -> None:
    if not folder.exists():
        print(f"skip {zip_name}: {folder} not found")
        return
    target = DIST / zip_name
    print(f"packing {target} ...")
    with zipfile.ZipFile(target, "w", allowZip64=True) as zf:
        add_text(zf, f"{prefix}/README.txt", PLATFORM_README.format(title=title, launch=launch))
        add_tree(zf, folder, prefix)
    print(f"  {target.stat().st_size / (1024 * 1024):.1f} MB")


def main() -> int:
    DIST.mkdir(exist_ok=True)

    package(
        BUILDS / "Windows",
        "FormulaRacer-Windows.zip",
        "FormulaRacer-Windows",
        "Windows standalone build.",
        "Run FormulaRacer.exe.",
    )
    package(
        BUILDS / "Linux",
        "FormulaRacer-Linux.zip",
        "FormulaRacer-Linux",
        "Linux standalone build (x86_64).",
        "Run ./FormulaRacer.x86_64 in a terminal. If it is not executable, run:\n\n    chmod +x FormulaRacer.x86_64",
    )
    package(
        BUILDS / "macOS",
        "FormulaRacer-macOS.zip",
        "FormulaRacer-macOS",
        "macOS standalone app bundle.",
        "Open FormulaRacer.app. The build is unsigned: right-click the app, choose Open,\nand confirm the first launch.",
    )

    apk = BUILDS / "Android" / "FormulaRacer.apk"
    if apk.exists():
        target = DIST / "FormulaRacer-Android.apk"
        shutil.copy2(apk, target)
        print(f"copied {target} ({target.stat().st_size / (1024 * 1024):.1f} MB)")
    else:
        print("skip Android: APK not found")

    shots = DIST / "Screenshots"
    shots.mkdir(exist_ok=True)
    for png in (BUILDS / "Windows").glob("autoshot_*.png"):
        shutil.copy2(png, shots / png.name)
        print(f"copied screenshot {png.name}")

    return 0


if __name__ == "__main__":
    sys.exit(main())
