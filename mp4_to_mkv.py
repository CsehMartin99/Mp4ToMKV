#!/usr/bin/env python3
"""MP4 -> MKV átcsomagolás ffmpeggel, újrakódolás (és minőségromlás) nélkül.

Használat:
    python mp4_to_mkv.py                     az aktuális mappa összes mp4 fájlja
    python mp4_to_mkv.py film.mp4            egy fájl
    python mp4_to_mkv.py D:/Videok -r        egy mappa, almappákkal együtt
    python mp4_to_mkv.py D:/Videok -o D:/mkv kimenet másik mappába
"""

import argparse
import shutil
import subprocess
import sys
from pathlib import Path


def find_mp4s(paths, recursive):
    """(fájl, gyökérmappa) párok; a gyökér az -o alatti almappák megtartásához kell."""
    found = {}
    for path in paths:
        if path.is_dir():
            pattern = path.rglob("*") if recursive else path.glob("*")
            for f in sorted(pattern):
                if f.is_file() and f.suffix.lower() == ".mp4":
                    found.setdefault(f.resolve(), path.resolve())
        elif path.is_file() and path.suffix.lower() == ".mp4":
            found.setdefault(path.resolve(), path.resolve().parent)
        else:
            print(f"[!] Nem mp4 fájl vagy mappa: {path}", file=sys.stderr)
    return list(found.items())


def convert(src, dst):
    """Hibaüzenettel tér vissza, vagy None-nal, ha sikerült."""
    dst.parent.mkdir(parents=True, exist_ok=True)
    # Ideiglenes névre ír, így megszakítás után nem marad félkész .mkv.
    tmp = dst.with_name(dst.name + ".part")
    cmd = [
        "ffmpeg", "-hide_banner", "-loglevel", "error", "-nostdin", "-y",
        "-i", str(src),
        # Minden kép-, hang- és feliratsáv; az mp4 adatsávjait az mkv nem támogatja.
        "-map", "0:v?", "-map", "0:a?", "-map", "0:s?",
        "-c", "copy",
        "-c:s", "srt",  # az mp4 mov_text felirata mkv-ba csak átalakítva kerülhet
        "-f", "matroska", str(tmp),
    ]
    try:
        result = subprocess.run(
            cmd, capture_output=True, text=True, encoding="utf-8", errors="replace"
        )
        if result.returncode != 0:
            return result.stderr.strip() or f"ffmpeg hibakód: {result.returncode}"
        tmp.replace(dst)
        return None
    finally:
        tmp.unlink(missing_ok=True)


def main():
    parser = argparse.ArgumentParser(
        description="MP4 -> MKV átcsomagolás újrakódolás nélkül."
    )
    parser.add_argument("paths", nargs="*", type=Path, default=[Path(".")],
                        help="mp4 fájl(ok) vagy mappa (alapértelmezés: aktuális mappa)")
    parser.add_argument("-o", "--output", type=Path, help="kimeneti mappa")
    parser.add_argument("-r", "--recursive", action="store_true", help="almappák is")
    parser.add_argument("-f", "--force", action="store_true",
                        help="meglévő mkv felülírása")
    args = parser.parse_args()

    if shutil.which("ffmpeg") is None:
        sys.exit("Az ffmpeg nem található. Telepítsd, és legyen benne a PATH-ban.")

    files = find_mp4s(args.paths, args.recursive)
    if not files:
        sys.exit("Nincs átalakítható mp4 fájl.")

    done = skipped = failed = 0
    for i, (src, root) in enumerate(files, 1):
        dst = src.with_suffix(".mkv")
        if args.output:
            dst = args.output.resolve() / dst.relative_to(root)

        prefix = f"[{i}/{len(files)}] {src.name}"
        if dst.exists() and not args.force:
            print(f"{prefix}: kihagyva, már létezik")
            skipped += 1
            continue

        error = convert(src, dst)
        if error:
            print(f"{prefix}: HIBA\n    {error}", file=sys.stderr)
            failed += 1
        else:
            print(f"{prefix}: kész")
            done += 1

    print(f"\nKész: {done}, kihagyva: {skipped}, hibás: {failed}")
    return 1 if failed else 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except KeyboardInterrupt:
        sys.exit("\nMegszakítva.")
