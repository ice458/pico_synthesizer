"""Read the running synth's statistics through SWD without stopping it."""
import re
import subprocess
import os
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../..")
HOME = os.path.expanduser("~/.pico-sdk")
NM = HOME + "/toolchain/14_2_Rel1/bin/arm-none-eabi-nm.exe"
OCD = HOME + "/openocd/0.12.0+dev"
F = "voices peak_voices steals notes limit load peak_load underruns blocks events".split()


def symbols():
    t = subprocess.run([NM, R + "/build/pico_synthesizer.elf"], capture_output=True, text=True).stdout
    return {l.split()[-1]: int(l.split()[0], 16) for l in t.splitlines() if len(l.split()) == 3}


def ocd(cmd):
    r = subprocess.run([OCD + "/openocd.exe", "-s", OCD + "/scripts", "-f", "interface/cmsis-dap.cfg", "-f", "target/rp2350.cfg",
                        "-c", "adapter speed 5000", "-c", "init; " + cmd + "; exit"], capture_output=True, text=True)
    return r.stderr + r.stdout


def words(txt):
    return [int(w, 16) for l in re.findall(r"^0x[0-9a-f]{8}: (.*)$", txt, re.M) for w in l.split()]


def read(reset=False):
    a = symbols()["synth_stats"]
    c = f"echo [mdw {a:#x} {len(F)}]"
    if reset:
        c += f"; mww {a + 4:#x} 0; mww {a + 8:#x} 0; mww {a + 24:#x} 0; mww {a + 28:#x} 0"
    w = words(ocd(c))
    d = dict(zip(F, w))
    for k in ("load", "peak_load"):
        d[k] = f"{d[k] * 100 / 1024:.1f}%"
    return d


if __name__ == "__main__":
    import sys
    print(read("-r" in sys.argv))
