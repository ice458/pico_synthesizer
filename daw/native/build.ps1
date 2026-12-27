# Builds pico_engine.dll from the firmware's engine sources with the zig C compiler (pip install ziglang).
param([string]$Python = "python")
$ErrorActionPreference = "Stop"
$here = $PSScriptRoot; $src = Join-Path $here "..\..\src"
$c = "synth", "midi_impl", "tones", "drums", "trims", "fx" | ForEach-Object { Join-Path $src "$_.c" }
$env:ZIG_GLOBAL_CACHE_DIR = Join-Path $env:TEMP "zig-cache"
$o = @("-target", "x86_64-windows-gnu", "-mcpu=x86_64_v2", "-O2", "-ffp-contract=off", "-fno-sanitize=undefined")
& $Python -m ziglang cc @o -shared -std=gnu11 -s -o (Join-Path $here "pico_engine.dll") (Join-Path $here "pico_engine.c") $c
if ($LASTEXITCODE) { throw "build failed" }
Remove-Item (Join-Path $here "*.pdb"), (Join-Path $here "*.lib") -ErrorAction SilentlyContinue
Get-Item (Join-Path $here "pico_engine.dll") | Select-Object Name, Length
