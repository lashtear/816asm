\ Dos 3.3 boot sector fake

include ../816.fs
hex flush

: output-filename s" dos33-boot-sector.bin" ;

#-514 constant no-such-file

output-filename delete-file ?dup [if]
    dup no-such-file <> [if]
        throw [then]
    drop
[then]

use dos33-boot-sector.bin
forth also 816asm
set-emulation
0 tdp !

\ behold, some direct page equates
\ cf c600 rom use
026 constant data_ptr
02b constant slot_index
03d constant sector
03e constant read_func

\ in-sector-image locations

0084d constant interleave_tab
008fd constant entry_addr
008fe constant read_buf_hi
008ff constant sectors_to_read

\ io addrs
0c05c constant ReadSectorBase

\ monitor rom features
0fb2f constant MON_INIT
0fe89 constant MON_SETKBD
0fe93 constant MON_SETVID

\ This assembles a bit-for-bit replica of the dos3.3 boot
\ sector, minus the patch area.

800 origin!
      1 tc,
there constant entry ( $0801 )

\ Entry from BOOT0 ($c600 rom) at $0801.  But! We repeatedly
\ call the c600 rom to load additional sectors, with the
\ results continuing to jump to this address.  Separate
\ things out by seeing what we just read.
data_ptr 1+ lda:d
9 cmp:#m
eq/ if,

    \ Nope, this is the first run through the loop.

    \ slot_index looks like n0, where n is the physical slot
    \ number of the Disk ][ controller, which is ideal for
    \ accessing e.g. c080 + n0 for I/O.  Here we divide by
    \ 16 for 0n, so that we can combine with c000 to access
    \ cn00, for e.g. c600-c6ff, where the controller rom
    \ resides.  ReadSectorBase is the address of the
    \ ReadSector routine minus the slot offset.

    \ Typically this 5.25" boot sector would only be called
    \ with slot6, but conceivably some mad fool or emulator
    \ user has multiple disk][ interface cards and we'd
    \ better hit the right one.
    slot_index lda:d
    lsr:. lsr:. lsr:. lsr:. ( divide by 16 )

    ReadSectorBase 8 rshift ora:#m
    read_func 1+ sta:d
    ReadSectorBase 0ff and lda:#m
    read_func sta:d
    clc:.
    read_buf_hi lda:a
    sectors_to_read adc:a
    read_buf_hi sta:a
then,

sectors_to_read ldx:a
pl/ if,
    interleave_tab lda:ax
    sector sta:d
    sectors_to_read dec:a
    read_buf_hi lda:a
    data_ptr 1+ sta:d
    read_buf_hi dec:a
    slot_index ldx:d
    read_func jmp:ai
then,

read_buf_hi dup inc:a inc:a
MON_SETKBD jsr:a
MON_SETVID jsr:a
slot_index ldx:d
entry_addr jmp:ai

\ interleave_tab talign

\ 00 0d 0b 09 07 05 03 01 0e 0c 0a 08 06 04 02 0f
: generate-interleave
    0 tc,
    01 0d do i tc, -2 +loop
    02 0e do i tc, -2 +loop
    0f tc, ;
generate-interleave

\ patch area In Apple DOS 3.3 (and frenemies), this area
\ holds additional patch code that might not even be used
\ during boot.

: generate-empty-patch
    entry_addr there - 0 ?do
        0ea tc,
    loop ;
generate-empty-patch

\ The previously-mentioned variables.  There are better ways
\ to do this, but this way still maintains some
\ backward-compatibility of a sort.
0 tc,
0b6 tc,
09 tc,

\ End of boot sector

\ Track 0 Sector 1

cr flush

variable fileid

output-filename r/w open-file throw fileid !
100 #16 * #35 * 0 fileid @ resize-file throw
fileid @ close-file throw

bye
