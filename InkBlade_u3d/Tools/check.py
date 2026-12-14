"""Fast checks for the v1.5 project. No editor, imported Library or pip dependencies."""
import json
import os
from pathlib import Path
import re
import struct
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets"
COMBAT = ASSETS / "Scripts/Combat"
SPRITES = ASSETS / "Sprites/Practice"
SOURCE = ROOT / "ArtSource/Characters/Lingshuang"
WEAPONS = ("Longsword", "Broadsword", "DualBlades")


def require(ok, message):
    if not ok:
        raise ValueError(message)


def field(text, key):
    values = re.findall(rf"^ *{re.escape(key)}: (.+)$", text, re.M)
    require(len(values) == 1, f"Expected one {key}, found {len(values)}")
    return values[0].strip()


def project():
    settings = ROOT / "ProjectSettings"
    version = field((settings / "ProjectVersion.txt").read_text(encoding="utf-8"), "m_EditorVersion")
    require(version == "2022.3.62f3c1", f"Editor: {version}")
    packages = json.loads((ROOT / "Packages/manifest.json").read_text(encoding="utf-8"))["dependencies"]
    for package, expected in (("com.unity.inputsystem", "1.14.2"), ("com.unity.2d.sprite", "1.0.0")):
        require(packages.get(package) == expected, f"{package}: expected {expected}")
    build = (settings / "EditorBuildSettings.asset").read_text(encoding="utf-8")
    input_asset = ASSETS / "Input/InkBladeSettings.asset"
    input_guid = field(input_asset.with_suffix(".asset.meta").read_text(encoding="utf-8"), "guid")
    require(f"guid: {input_guid}," in field(build, "com.unity.input.settings")
            and field(input_asset.read_text(encoding="utf-8"), "m_UpdateMode") == "2",
            "P2-04: expected ProcessEventsInFixedUpdate on the active Input Settings asset")
    scenes = re.findall(r"- enabled: 1\n +path: (.+)", build)
    require(scenes == ["Assets/Scenes/Entry.unity", "Assets/Scenes/Practice.unity"], f"Scenes: {scenes}")
    for path in scenes:
        require((ROOT / path).is_file(), f"Missing {path}")
    step = float(field((settings / "TimeManager.asset").read_text(encoding="utf-8"), "Fixed Timestep"))
    require(abs(step - 1 / 60) < 1e-8, f"Fixed timestep: {step}")
    assembly = json.loads((COMBAT / "InkBlade.Combat.asmdef").read_text(encoding="utf-8"))
    require(assembly["noEngineReferences"] and not assembly["references"], "Check Combat dependencies")
    practice = (ROOT / scenes[1]).read_text(encoding="utf-8")
    for key, expected in (("dodgeDurationFrames", 11), ("dodgeInvulnerableFrames", 7), ("dodgeDistance", 1.2)):
        require(float(field(practice, key)) == expected, f"Practice: expected {key}={expected}")
    print(f"PASS P0  Unity {version}, packages, Entry -> Practice, 60 Hz, Combat boundary", flush=True)
    return version


# Read numeric timing and multiplier fields in the project's text-serialized WeaponTuning layout.
def profile(name, text):
    kind = WEAPONS.index(name)
    require(field(text, "kind") == str(kind) and field(text, "useCombatProfile") == "1", name)
    window = int(field(text, "comboWindow"))
    tiers = [int(n) for n in re.findall(r"^  - holdFrames: (\d+)$", text, re.M)]
    require(window == (30, 15, 8)[kind] and tiers == [[30, 60, 90], [36, 72, 108], [24, 48, 72]][kind],
            f"{name}: comboWindow={window}, holdFrames={tiers}")
    timings = re.findall(r"^  (?:- |  )startup: (\d+)\n    active: (\d+)\n    recovery: (\d+)$", text, re.M)
    moves = [tuple(map(int, t)) for t in timings]
    names = re.findall(r"^  (airNormal|parry|counter|chargeRelease):$", text, re.M)
    require(names == ["airNormal", "parry", "counter", "chargeRelease"] and len(moves) >= 5,
            f"{name}: unexpected timing layout")
    normals, (_, parry, counter, _) = moves[:-4], moves[-4:]
    expected = ([(10, 36), (10, 32), (16, 48)], [(10, 26), (12, 30)],
                [(4, 12), (3, 10), (4, 14), (5, 16), (6, 20)])[kind]
    require([(s, s + a + r) for s, a, r in normals] == expected and
            normals[0][1:] == ((6, 20), (4, 12), (2, 6))[kind], f"{name}: normals {normals}")
    require(parry[1] == (10, 8, 12)[kind] and counter[2] == (8, 14, 4)[kind], f"{name}: parry/counter")
    followups = re.search(r"^  followupMultipliers:\n((?:  - [\d.]+\n)+)", text, re.M)
    require(followups, f"{name}: missing followupMultipliers")
    multipliers = [float(field(text, "firstNormalAttackMultiplier"))]
    multipliers.extend(float(line.split()[-1]) for line in followups[1].splitlines())
    require(multipliers == ([1, 1, 1.5], [1.3, 2], [.6, .6, .8, .8, 1.2])[kind]
            and float(field(text, "counterMultiplier")) == (1.2, 2, .8)[kind],
            f"{name}: check normal and counter multipliers")
    return [kind, window, *tiers, len(normals), *(n for timing in moves for n in timing)]


def rules(version, weapons):
    default = (Path("C:/Program Files/Unity/Hub/Editor") / version / "Editor/Data" if os.name == "nt"
               else Path("/Applications/Unity/Hub/Editor") / version / "Unity.app/Contents")
    runtime = Path(os.environ.get("UNITY_MONO_ROOT", default / "MonoBleedingEdge"))
    mono = runtime / "bin" / ("mono.exe" if os.name == "nt" else "mono")
    compiler = runtime / "lib/mono/4.5/csc.exe"
    require(mono.is_file() and compiler.is_file(), "Set UNITY_MONO_ROOT to Unity's MonoBleedingEdge directory")
    args = [str(n) for name in WEAPONS for n in profile(name, weapons[name])]
    with tempfile.TemporaryDirectory(prefix="inkblade-check-") as tmp:
        exe = Path(tmp) / "Regression.exe"
        sources = sorted(COMBAT.rglob("*.cs"))
        subprocess.run([mono, compiler, "-nologo", "-r:System.Numerics.dll", f"-out:{exe}",
                        *sources, ROOT / "Tools/Regression.cs"], check=True, cwd=tmp)
        subprocess.run([mono, exe, *args], check=True, cwd=tmp)


# Top-left pixel Y from the approved P3-01 runtime alignment, including the two airborne poses.
DUAL_Y = {
    755: "cross-load right-load", 757: "spin-link thrust-step", 760: "light-drive",
    761: "spin-turn", 762: "light-cut light-flight", 763: "left-cut",
    764: "cross-cut cross-link left-link light-charge light-check light-land ready right-link thrust-follow thrust-point",
    765: "right-cut spin-back", 766: "spin-open",
}


def sprite(path, source, width, height, ppu, x, y):
    data = path.read_bytes()
    require(len(data) >= 33 and data[:8] == b"\x89PNG\r\n\x1a\n" and struct.unpack(">II", data[16:24]) == (width, height)
            and data[12:16] == b"IHDR" and data[25] == 6, f"{path}: expected {width}x{height} RGBA PNG")
    if source:
        require(data == source.read_bytes(), f"{path}: differs from {source}")
    meta = path.with_suffix(".png.meta").read_text(encoding="utf-8")
    for key, value in (("textureType", 8), ("spriteMode", 1), ("alignment", 9), ("spritePixelsToUnits", ppu)):
        require(float(field(meta, key)) == value, f"{path}: expected {key}={value}")
    pivot = re.fullmatch(r"\{x: ([\d.]+), y: ([\d.]+)\}", field(meta, "spritePivot"))
    require(pivot and abs(float(pivot[1])*width-x) < .01 and abs((1-float(pivot[2]))*height-y) < .01,
            f"{path}: expected top-left pivot ({x},{y})")
    return field(meta, "guid")


def art(weapons):
    scene = (ASSETS / "Scenes/Practice.unity").read_text(encoding="utf-8")
    dual = {key: y for y, keys in DUAL_Y.items() for key in keys.split()}
    for name in WEAPONS[1:]:
        heavy = name == "Broadsword"
        folder = SOURCE / ("Broadsword/V3" if heavy else "DualBlades") / "Frames"
        frames = sorted(folder.glob("*.png")) + sorted((SOURCE / "ChargeAttacks/Frames").glob(
            "heavy-*.png" if heavy else "light-*.png"))
        guids = set()
        for src in frames:
            path = SPRITES / "LingshuangWeapons" / name / src.name
            guid = sprite(path, src, 1024, 896, 193 if heavy else 170, 520, 760 if heavy else dual[src.stem])
            guids.add(guid)
        bindings = re.findall(r"fileID: 21300000, guid: ([a-f0-9]{32})", weapons[name])
        require(len(guids) == (19 if heavy else 22) and guids == set(bindings)
                and "sprite: {fileID: 0}" not in weapons[name], f"{name}: check pose GUIDs")
        print(f"PASS ART-01 {name}: {len(guids)} source PNGs, import settings and GUID set")
    # Ground pose arrays are serialized on PracticeAttack. Seven half-size inbetweens are runtime only.
    for key, slots in (("strikeFrames", 18), ("reverseFrames", 16), ("chopFrames", 24), ("chargeReleaseFrames", 24)):
        block = re.search(rf"^  {key}:\n((?:  - .*\n)+)", scene, re.M)
        require(block and len(block[1].splitlines()) == slots and block[1].count("fileID: 21300000") == slots,
                f"Practice: {key} expected {slots} sprite slots")
    frames = sorted(SPRITES.glob("LingshuangLongsword*/*.png"))
    frames += sorted((SPRITES / "LingshuangReactions").glob("*.png"))
    frames = [f for f in frames if f.name != "sword-qi.png"]
    require(len(frames) == 39, f"Longsword: expected 39 poses, found {len(frames)}")
    longsword_guids = set()
    for path in frames:
        small = path.stem in {"slash-01", "slash-02", "slash-08", "slash-09", "slash-11", "slash-12", "slash-13"}
        src = SOURCE / "Longsword/Frames" / path.name
        if not src.exists():
            src = SOURCE / "Longsword/Followups/Frames" / path.name
        y = {"air-slash": 524, "air-recover": 520}.get(path.stem, 650)
        guid = (sprite(path, None, 448, 368, 96.5, 205, 325) if small
                else sprite(path, src, 896, 736, 193, 410, y))
        require(guid not in longsword_guids, f"Duplicate Longsword GUID: {path.name}")
        longsword_guids.add(guid)
        require(f"fileID: 21300000, guid: {guid}," in scene, f"Practice: missing {path.name}")
    print("PASS ART-01 Longsword: 39 poses, import settings, scene references and slot counts")


if __name__ == "__main__":
    try:
        version = project()
        weapons = {n: (ASSETS / f"Data/Weapons/{n}.asset").read_text(encoding="utf-8") for n in WEAPONS}
        rules(version, weapons)
        art(weapons)
    except (OSError, ValueError, KeyError, subprocess.CalledProcessError) as error:
        sys.exit(f"FAIL {error}")
