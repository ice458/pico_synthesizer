# Offline build of the engine (Linux / WSL):  make -C host
CFLAGS = -O2 -g -std=gnu11 -Wall -Wextra -Wno-unused-parameter -ffp-contract=off
SRC = ../src/synth.c ../src/midi_impl.c ../src/tones.c ../src/drums.c ../src/trims.c ../src/fx.c ../src/smf.c render.c
render: $(SRC) $(wildcard ../src/*.h)
	gcc $(CFLAGS) $(SRC) -o $@ -lm
render-asan: $(SRC) $(wildcard ../src/*.h)
	gcc $(CFLAGS) -fsanitize=address,undefined $(SRC) -o $@ -lm
clean:
	rm -f render render-asan
