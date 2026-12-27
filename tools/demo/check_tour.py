"""Proves that data/tour.mid uses everything: every tone and drum sound is played, and (gcov, in WSL) every line of the MIDI code and the engine runs."""
import os
import re
import subprocess
import sys
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "../.."))
sys.path.insert(0, os.path.join(HERE, "../test"))
import midifile

src = open(f"{ROOT}/src/tones.c", encoding="utf8").read()
tones = {(0, p) for p in range(128)} | {(96, p) for p in range(128)} | {(int(a), int(b)) for a, b in re.findall(r"\bVD?\((\d+), (\d+)", src)}
KIT = {"STD": 0, "ROOM": 8, "POWER": 16, "ELEC": 24, "TR808": 25, "JAZZ": 32, "BRUSH": 40, "ORCH": 48, "SFX": 56}
src = open(f"{ROOT}/src/drums.c", encoding="utf8").read()
drums = {(KIT[k], int(n)) for k, n in re.findall(r"\bD\((\w+), (\d+)", src)} | {(KIT["ORCH"], int(n)) for n in re.findall(r"\bTIMP\((\d+)", src)}
bank, prog, used, used_d = [0] * 16, [0] * 16, set(), set()
for _, m in midifile.load(f"{ROOT}/data/tour.mid"):
    if not m: continue
    c = m[0] & 15
    if m[0] & 0xF0 == 0xB0 and m[1] == 0: bank[c] = m[2]
    if m[0] & 0xF0 == 0xC0: prog[c] = m[1]
    if m[0] & 0xF0 == 0x90 and m[2]: (used_d if c == 9 else used).add((prog[c], m[1]) if c == 9 else (bank[c], prog[c]))
print(f"tones {len(tones & used)}/{len(tones)}, not used: {sorted(tones - used)}")
print(f"drums {len(drums & used_d)}/{len(drums)}, not used: {sorted(drums - used_d)}")
sh = """set -e; r=$(wslpath "$0"); d=$(mktemp -d); trap "rm -r $d" EXIT; cp -r "$r/src" "$r/host" "$r/data" $d; cd $d/host
gcc -std=gnu11 -O1 --coverage -w -o render render.c ../src/{synth,midi_impl,fx,smf,tones,drums,trims}.c -lm
./render ../data/tour.mid /dev/null
for f in synth midi_impl fx; do gcov -o . render-$f.gcda | grep -A1 "File.*src/$f" ; grep '#####' $f.c.gcov || true; done"""
p = subprocess.run(["wsl", "-d", "Ubuntu", "--", "bash", "-s"], input=sh.replace("$0", ROOT.replace("\\", "/")).encode(), capture_output=True)
print(p.stdout.decode(), p.stderr.decode())
