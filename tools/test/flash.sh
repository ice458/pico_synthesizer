#!/bin/bash
# Program the board through the debug probe. "code" skips the sample bank when only code changed.
cd "$(dirname "$0")/../.."
time bash tools/test/ocd.sh "program build/pico_synthesizer.elf verify reset"
