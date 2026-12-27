// Built-in songs: demo_songs[] holds start and end of each file.
    .section .flashdata.demo, "a"
song1:
    .incbin "demo.mid"
song2:
    .incbin "tour.mid"
song3:
    .incbin "rain.mid"
song4:
    .incbin "castle.mid"
song5:
    .incbin "seaside.mid"
song6:
    .incbin "matsuri.mid"
song7:
    .balign 4
    .global demo_songs
demo_songs:
    .word song1, song2
    .word song2, song3
    .word song3, song4
    .word song4, song5
    .word song5, song6
    .word song6, song7
