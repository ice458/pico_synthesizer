#!/bin/bash
# Run OpenOCD commands on the connected Pico 2 through the debug probe:  ocd.sh "init; halt; mdw 0x20000000; resume"
O="$HOME/.pico-sdk/openocd/0.12.0+dev"
"$O/openocd.exe" -s "$(cygpath -m "$O")/scripts" -f interface/cmsis-dap.cfg -f target/rp2350.cfg -c "adapter speed 5000" -c "$1" -c "exit" 2>&1 | grep -vE "^Info|GNU GPL|bug reports|openocd.org|ocd_process|^Licensed"
