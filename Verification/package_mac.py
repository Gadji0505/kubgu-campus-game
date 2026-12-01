"""Validate a real Unity Universal macOS build and ZIP it with Unix permissions."""
from pathlib import Path
import datetime
import hashlib
import json
import os
import plistlib
import stat
import struct
import zipfile

ROOT = Path(__file__).resolve().parents[1]
APP = ROOT / "BuildMac" / "KubGU_Campus3D.app"
OUTPUT = ROOT.parent / "KubGU_Mac.zip"
CPU_NAMES = {0x01000007: "x86_64", 0x0100000C: "arm64"}
MACHO_MAGICS = {b"\xcf\xfa\xed\xfe", b"\xce\xfa\xed\xfe",
                b"\xfe\xed\xfa\xcf", b"\xfe\xed\xfa\xce",
                b"\xca\xfe\xba\xbe", b"\xbe\xba\xfe\xca",
                b"\xca\xfe\xba\xbf", b"\xbf\xba\xfe\xca"}


def architectures(path):
    with path.open("rb") as stream:
        header = stream.read(4096)
    magic = header[:4]
    if magic not in MACHO_MAGICS:
        return set()
    if magic in {b"\xca\xfe\xba\xbe", b"\xbe\xba\xfe\xca",
                 b"\xca\xfe\xba\xbf", b"\xbf\xba\xfe\xca"}:
        endian = ">" if magic[0] == 0xCA else "<"
        count = struct.unpack_from(endian + "I", header, 4)[0]
        stride = 32 if magic in {b"\xca\xfe\xba\xbf", b"\xbf\xba\xfe\xca"} else 20
        if count < 1 or count > 32 or len(header) < 8 + count * stride:
            raise ValueError(f"Invalid Mach-O header: {path}")
        cpus = {struct.unpack_from(endian + "I", header, 8 + i * stride)[0]
                for i in range(count)}
    else:
        endian = "<" if magic[0] in {0xCF, 0xCE} else ">"
        cpus = {struct.unpack_from(endian + "I", header, 4)[0]}
    return {CPU_NAMES.get(cpu, hex(cpu)) for cpu in cpus}


def main():
    plist = plistlib.loads((APP / "Contents/Info.plist").read_bytes())
    executable = APP / "Contents/MacOS" / plist["CFBundleExecutable"]
    if architectures(executable) != {"x86_64", "arm64"}:
        raise ValueError("The main executable must contain Intel and Apple Silicon slices")
    managed = APP / "Contents/Resources/Data/Managed/Assembly-CSharp.dll"
    if not managed.is_file():
        raise FileNotFoundError(managed)
    release = (ROOT / "Evidence/mac-release.txt").read_text(encoding="utf-8-sig")
    if "Build succeeded. Target=StandaloneOSX" not in release:
        raise ValueError("No successful macOS build evidence")

    native = {}
    for path in sorted(APP.rglob("*")):
        if path.is_file() and not path.is_symlink():
            cpus = architectures(path)
            if cpus:
                native[path.relative_to(APP).as_posix()] = sorted(cpus)
    # Every bundled native component must be usable by either architecture.
    for name, cpus in native.items():
        if set(cpus) != {"x86_64", "arm64"}:
            raise ValueError(f"Non-universal native component: {name}: {cpus}")
    info = {
        "application": plist.get("CFBundleName"),
        "minimum_macos": plist.get("LSMinimumSystemVersion"),
        "architectures": ["arm64", "x86_64"],
        "unity_version": (ROOT / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0],
        "executable": executable.relative_to(APP).as_posix(),
        "managed_sha256": hashlib.sha256(managed.read_bytes()).hexdigest(),
        "native_components": native,
        "validation": "Unity build and bundle contents verified on Windows; execution on Mac not tested.",
        "signing": "No Developer ID signature or Apple notarization provided.",
    }
    info_text = json.dumps(info, ensure_ascii=False, indent=2) + "\n"
    (ROOT / "Evidence/mac-package-info.json").write_text(info_text, encoding="utf-8")

    pending = OUTPUT.with_suffix(".pending.zip")
    with zipfile.ZipFile(pending, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as archive:
        def add(path, name):
            entry = zipfile.ZipInfo("KubGU_Mac/" + name,
                                    datetime.datetime.fromtimestamp(path.stat().st_mtime).timetuple()[:6])
            entry.create_system = 3
            if path.is_symlink():
                entry.external_attr = (stat.S_IFLNK | 0o777) << 16
                data = os.readlink(path).encode("utf-8")
            elif path.is_dir():
                entry.filename += "/"
                entry.external_attr = ((stat.S_IFDIR | 0o755) << 16) | 0x10
                data = b""
            else:
                is_native = name.startswith("KubGU_Campus3D.app/") and bool(architectures(path))
                entry.external_attr = (stat.S_IFREG | (0o755 if is_native else 0o644)) << 16
                data = path.read_bytes()
            archive.writestr(entry, data, compress_type=zipfile.ZIP_DEFLATED)

        add(APP, APP.name)
        for path in sorted(APP.rglob("*")):
            add(path, APP.name + "/" + path.relative_to(APP).as_posix())
        add(ROOT / "MAC_README.txt", "ИНСТРУКЦИЯ_MAC.txt")
        archive.writestr("KubGU_Mac/BUILD_INFO.txt", info_text)
        for path in sorted((ROOT / "Docs").glob("*.docx")):
            add(path, "Docs/" + path.name)
        for folder in ("Assets", "Packages", "ProjectSettings"):
            for path in sorted((ROOT / folder).rglob("*")):
                if path.is_file():
                    add(path, "Project/" + path.relative_to(ROOT).as_posix())
        for path in (Path(__file__), ROOT / "MAC_README.txt", ROOT / "Evidence/mac-release.txt"):
            add(path, "Project/" + path.relative_to(ROOT).as_posix())

    with zipfile.ZipFile(pending) as archive:
        damaged = archive.testzip()
        if damaged:
            raise ValueError(f"ZIP CRC error: {damaged}")
        main_name = "KubGU_Mac/" + APP.name + "/" + executable.relative_to(APP).as_posix()
        for name in native:
            entry = archive.getinfo("KubGU_Mac/" + APP.name + "/" + name)
            if entry.create_system != 3 or not (entry.external_attr >> 16) & 0o111:
                raise ValueError(f"Lost executable permissions: {entry.filename}")
        assert archive.getinfo(main_name).file_size == executable.stat().st_size
        entries = len(archive.infolist())
    pending.replace(OUTPUT)
    digest = hashlib.sha256(OUTPUT.read_bytes()).hexdigest()
    OUTPUT.with_suffix(".zip.sha256").write_text(digest + "  " + OUTPUT.name + "\n", encoding="ascii")
    print(f"Verified: {OUTPUT}; {OUTPUT.stat().st_size} bytes; {entries} entries; macOS {info['minimum_macos']}+; arm64 + x86_64")


if __name__ == "__main__":
    main()
