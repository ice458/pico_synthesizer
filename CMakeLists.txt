# Generated Cmake Pico project file

cmake_minimum_required(VERSION 3.13)

set(CMAKE_C_STANDARD 11)
set(CMAKE_CXX_STANDARD 17)
set(CMAKE_EXPORT_COMPILE_COMMANDS ON)

# Initialise pico_sdk from installed location
# (note this can come from environment, CMake cache etc)

# == DO NOT EDIT THE FOLLOWING LINES for the Raspberry Pi Pico VS Code Extension to work ==
if(WIN32)
    set(USERHOME $ENV{USERPROFILE})
else()
    set(USERHOME $ENV{HOME})
endif()
set(sdkVersion 2.1.1)
set(toolchainVersion 14_2_Rel1)
set(picotoolVersion 2.1.1)
set(picoVscode ${USERHOME}/.pico-sdk/cmake/pico-vscode.cmake)
if (EXISTS ${picoVscode})
    include(${picoVscode})
endif()
# ====================================================================================
set(PICO_BOARD pico2 CACHE STRING "Board type")

# Pull in Raspberry Pi Pico SDK (must be before project)
include(pico_sdk_import.cmake)

project(pico_synthesizer C CXX ASM)

# Initialise the Raspberry Pi Pico SDK
pico_sdk_init()

# Add executable. Default name is the project name, version 0.1

add_executable(pico_synthesizer
        src/main.c
        src/synth.c
        src/midi_impl.c
        src/fx.c
        src/smf.c
        src/usb_descriptors.c
        src/tones.c
        src/drums.c
        src/trims.c
        src/demo.S
        )
file(GLOB DEMO_SONGS CONFIGURE_DEPENDS "${CMAKE_CURRENT_LIST_DIR}/data/*.mid")
set_source_files_properties(src/demo.S PROPERTIES
        COMPILE_OPTIONS "-I${CMAKE_CURRENT_LIST_DIR}/data"
        OBJECT_DEPENDS "${DEMO_SONGS}")
set_source_files_properties(src/synth.c src/fx.c PROPERTIES COMPILE_OPTIONS "-O3;-ffp-contract=off;-fno-math-errno")

target_compile_definitions(pico_synthesizer PRIVATE PICO_CORE1_STACK_SIZE=0x1000 PICO_STACK_SIZE=0x1000)

# Code and tables run from RAM: no cache misses in the audio path
pico_set_binary_type(pico_synthesizer copy_to_ram)

pico_set_program_name(pico_synthesizer "pico_synthesizer")
pico_set_program_version(pico_synthesizer "2.0")

# Generate PIO header
pico_generate_pio_header(pico_synthesizer ${CMAKE_CURRENT_LIST_DIR}/src/audio_dac.pio)

# Modify the below lines to enable/disable output over UART/USB
pico_enable_stdio_uart(pico_synthesizer 1)
pico_enable_stdio_usb(pico_synthesizer 0)

# Add the standard library to the build
target_link_libraries(pico_synthesizer
        pico_stdlib)

# Add the standard include files to the build
target_include_directories(pico_synthesizer PRIVATE
  ${CMAKE_CURRENT_LIST_DIR}/src
)

# Add any user requested libraries
target_link_libraries(pico_synthesizer 
        hardware_pio
        hardware_vreg
        hardware_dma
        pico_multicore
        tinyusb_device
        tinyusb_board
        )

pico_add_extra_outputs(pico_synthesizer)

