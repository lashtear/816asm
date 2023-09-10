\ Adapted from http://forum.6502.org/viewtopic.php?f=2&t=2263
\ also cf. http://forum.6502.org/viewtopic.php?f=2&t=5931

include 816.fs
hex flush

: output-filename s" detect.bin" ;

#-514 constant no-such-file
0fb2f constant MON_INIT
0fe89 constant MON_SETKBD
0fe93 constant MON_SETVID
0fded constant COUT

output-filename delete-file ?dup [if]
    dup no-such-file <> [if]
        throw [then]
    drop
[then]

use detect.bin
set-emulation
0 tdp !
800 origin!
1 tc,

there constant entry           \ $800 origin $801 entry
0ea lda.#m nop..               \ load #$ea or #$eaea
0ea eor.#m nop..               \ whatever we zero it
dec..                          \ all ones (-1)
pha..                          \ push A, 8 or 16
plp..                          \ pull 8 into flags
cld..                          \ clear decimal for now
0 lda.#m
84 sta.d                       \ zero out $84.85
85 sta.d
'N' 'S' xor lda.#m             \ $83 and $1d hold result
83 sta.d                       \   xor-composites
'N' 'S' xor '8' xor 'n' xor bl xor lda.#m
1d sta.d
'N' lda.#m
83 eor.dil ( aka 83 rmb4 cmos) \ execute $47 $83, then
83 eor.d                       \   survey the wreckage

'N' cmp.#m eq if,              \ Quacks like NMOS so far
    cli.. sed..                \ Check for broken decimal
    90 lda.#m 10 adc.#m
    cld.. sei.. cs if,
        'N' lda.#m             \ Decimal works
        rol.. ror..            \ Check for broken ROR
        cc if,
            'O' lda.#m         \ ROR broken!
        then,
    else,
        'd' lda.#m             \ Decimal missing like 2A03
    then,
then,

'S' cmp.#m                     \ Looks like a sc-test but
there 6 + dup bne.r bra.r      \   branch on fail and always
'n' lda.#m                     \ Anything reaching here past
                               \   the BNE+BRA is probably a
                               \   bad NMOS simulator doing
                               \   NOPs for undoc insns

'C' cmp.#m eq if,              \ Smells CMOSsy
    1 ldy.#x 1 cpy.#x          \ Setup y=$01, z=1
    ( 8 REP aka CLY,PHP aka 8 CPZ )

    8 rep.#                    \ Try 8 rep.#; on an 816 this
                               \   is just cld...
    eq if,                     \ But z should still be set
        0 cpy.#x eq if,        \ If y is zero, we ran CLY,PHP
            ply..              \   so fix up the stack
            'H' lda.#m         \   and report Hudson
        then,
    else,
        'E' lda.#m             \ We ran 8 CPZ instead, so
    then,                      \   we seem to be a 65CE02
then,

'8' cmp.#m eq if,              \ Definitely an 816 so turn
    sec.. xce.. cc if,         \   on 6502, but native before?
        ply..                  \   Yes, so fix the stack
    then,
then,

80 eor.#m                      \ Prod an apple][ish thing
pha..                          \   into printing characters
8d lda.#m COUT jsr.a
pla..
COUT jsr.a
0 lda.#m
0c0e8 sta.a                    \ and stop the dang drive motor
900 talign

: validate-length
    assert( there 900 = ) ;
validate-length

\ End of boot sector

\ Track 0 Sector 1

cr

flush

variable fileid

output-filename r/w open-file throw fileid !
\ Sector size, sectors per disk, tracks per disk
100 #16 * #35 * 0 fileid @ resize-file throw
fileid @ close-file throw

bye

; accumulator now contains ASCII:
; O - old NMOS 6502 (faulty ROR)
; N - real NMOS 6502
; n - NMOS simulator with 1-byte NOPs
; d - NMOS without Decimal mode (eg. Ricoh 2A03)
; S - 65SC02
; C - 65C02
; E - 65CE02
; H - HuC6280
; 8 - 65C816 or 65C802
