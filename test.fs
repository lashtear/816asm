\ example from IIgs rom01 0x1f000 (final 4k, mapped to 0xf000)

\ reset entry at 0FA62


        include 816.fs
        hex flush use test.bin
        set-emulation
      0 tdp !
0fff000 origin!

  0ec23 jsr.a
      0 lda.#m
    0ab sta.d
  0e7aa jsr.a
    070 lda.#m
    0f0 ldy.#x
  0e7a7 jsr.a
    0a2 lda.d
        pha..
0fff023 bpl.r
  0e7a0 jsr.a
    0a2 lda.d
0fff026 bmi.r
    016 lda.d
    0ff eor.#m
    016 sta.d
( fff023: )
  0eed0 jsr.a
( fff026: )
    070 lda.#m
    0f0 ldy.#x
  0e7be jsr.a

        flush bye
