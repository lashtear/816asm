\ 65816 cross assembler - ekb
\ this version:
\   * fixes from double-word address version
\   * single-word addresses, code blocks limited to 64k

\ from Brad Rodriguez's metacompilation examples
\            TDP            target dictionary pointer DP
\            THERE          analogous to HERE, returns TDP
\            TC,            target byte append C,
\            TC@            target byte fetch C@
\            TC!            target byte store C!
\            T@             target word fetch @
\            T!             target word store !
\ and so
\            T,             target word append
\            TALIGN         target pad to alignment
\            T,"            target string append
\            origin!        update target dp vs target assembly
\                               origin offset

hex
only forth
vocabulary 816asm
also 816asm definitions
vocabulary 816asmint
also 816asmint definitions

\ --- private definitions

#-22 constant control-structure-mismatch
: csmcheck ( control-enum "name" -- )
    \ Do a #-22 throw unless the enum matches.
    create ,
  does> ( maybecont pfa -- )
    @ <> if
        control-structure-mismatch throw
    then ;

: abandon-input ( ... n -- ) 0 do drop loop ;
: enum: ( i -- )
    begin
        save-input parse-name s" ;enum" compare 0<> while
            restore-input drop dup constant 1+ repeat
    abandon-input drop ;

0aae1 enum: _if _begin _while _ifl _beginl _whilel ;enum

_if     csmcheck !_if
_begin  csmcheck !_begin
_while  csmcheck !_while
_ifl    csmcheck !_ifl
_beginl csmcheck !_beginl
_whilel csmcheck !_whilel

2 variable asm-m asm-m !
2 variable asm-x asm-x !
2 variable asm-e asm-e !

8 cells constant cellwidth \ portably find word width

: slshift ( bits n -- bits )
    dup cellwidth u> if
	drop drop 0 else
	lshift then ;
: srshift ( bits n -- bits )
    dup cellwidth u> if
	drop drop 0 else
	rshift then ;
: drshift ( lo hi n -- lo hi )
    ?dup 0= if ( lo hi )         \ no shift; return as is
    else
	dup cellwidth 2* 1- U> if \ out of range; return 0.
	    drop drop drop 0 0
	else
	    dup cellwidth 1- U> if \ big shift
		rot drop ( hi n )
                cellwidth - srshift 0
	    else                 \ little shift
		rot over ( hi n lo n )
		srshift >R ( hi n R: lobits )
		2dup cellwidth swap - slshift r> or
		( hi n lobits )
		-rot ( lobits hi n ) srshift
            then
        then
    then ;
: dand ( alo ahi blo bhi -- lo hi )
    swap -rot ( alo blo ahi bhi )
    and -rot ( hi alo blo )
    and swap ;
: dor ( alo ahi blo bhi -- lo hi )
    swap -rot ( alo blo ahi bhi )
    or -rot ( hi alo blo )
    or swap ;

: mask-width ( n - bits )
    1 s>d rot dlshift 1 s>d d- ;

#24 mask-width 2constant physical-address-mask
#16 mask-width 2constant in-bank-code-address

only forth also 816asm also 816asmint also 816asm definitions

\ --- public definitions
flush
use target.fb

0 variable tdp tdp !
0 variable tdp-offset tdp-offset !

: ta>p ( ta -- a ) \ there-address to pointer
    tdp-offset @ -

    \ s>d in-bank-code-address dand d>s
    0ffff and

    ( ta )
    dup 3ff and swap ( in-block-addr ta )
    #10 rshift ( inblockaddr blocknum )
    block + ;

: there ( -- ta ) tdp @ ;
: tc@ ( ta -- c ) ta>p c@ ;
defer hook-tc!
' noop is hook-tc!
: tc! ( c ta -- ) hook-tc! ta>p c! update ;
: tc, ( c -- ) there tc! there 1+ tdp ! ;
: t@ ( ta -- n ) dup tc@ ( ta clo )
    swap 1+ tc@ #8 lshift or ;
: t! ( n ta -- ) \ write LE16 at ta
    over over ( n ta n ta )
    tc! ( n ta )
    swap #8 rshift swap 1+ tc! ;
: t, ( n -- ) dup tc, #8 rshift tc, ;
: talign ( n -- )
    dup there s>d rot ( n ta. n )
    um/mod drop ( n mod )
    - 0 ?do 0 tc, loop ;
: t," ( -- ) '"' parse 0 max 0 ?do dup c@ tc, char+ loop drop ;

: origin! ( ta -- ) \ update tdp-offset like ORG pinsn
    dup tdp @ + tdp !
    tdp-offset ! ;

-10 variable last-write-ta last-write-ta !

: listing-hook ( c ta -- c ta )
    dup ( c ta ta )
    last-write-ta @ 1+ <> ( c ta f )
    over ( c ta f ta )
    0f and 0= or if ( c ta )
	dup s>d <# ':' hold # # # # ( '/' hold # # ) 0a hold #> type
	dup ( c ta ta )
	0f and 3 * spaces
    else
	space
    then
    dup last-write-ta !
    over s>d <# # # #> type ;
' listing-hook is hook-tc!

\ in a table, for each insn in order:
\   index of insn name n ($00-$5b)
\   address mode n $00-$18  (xxx needs update)
\   len n ($01-$04)
\   cycles ($02-$09)

\ lenmasks
\   $08 means -m
\   $10 means -x

\ cyclemasks

\    $10 -e
\    $20 -m
\    $40 -x
\    $80 +w   (DL is nonzero)
\   $100 +x*p (p is page boundary passed)
\   $200 +t   (t is branch taken)
\   $400 +e*p
\   $800 +t*e*p

\ variable known-modes known-modes !
\ \ known-modes dup @ dup , 1+ swap !

: address-mode ( len ":name"--) \ Adding a new address-mode
    create ( ":name" ) c,       \   grab name, store len

  does> ( arg? opcode pfa -- )  \ Adding a new instruction
    c@                          \   arg? opcode length
    create ( "opcode-name" -- )
    c, c,                       \   store: length, opcode

  does> ( arg? pfa -- )         \ Assembling that insn
    dup c@ swap 1+ c@           \   retrieve, ( length opcode )
    tc,                         \   write opcode, ( length )
    1- ?dup if                  \   check for args
	dup 3 < if              \ Pad small args to doubleword
	    0 swap then
	0 do                    \ write n bytes from dword
	    over 0ff and tc,    \    ...write low8
	    #8 drshift
	loop 2drop
	then ;

: arg-rel8, ( ta -- )
    there 1+ - ( one not two as insn already present )
    ( rel )
    dup -80 7F within if
	tc, else
	drop abort" rel8 too large"
    then ;

\ cf. https://github.com/scotws/tasm65816/
\         blob/master/tasm65816.fs#L334
\ Relative to that, several modes are renamed like:

\ (blank absolute) -> :a
\ .a (accumulator) -> :. (bundled into implied)
\ .x -> :ax
\ .y -> :ay
\ .il -> :ail

3 address-mode :a    \ 0000     absolute
3 address-mode :ax   \ 0000,x   absolute-indexed-x
3 address-mode :ay   \ 0000,y   absolute-indexed-y
4 address-mode :l    \ 000000   long-absolute
4 address-mode :lx   \ 000000,x long-absolute-indexed-x
3 address-mode :ai   \ (0000)   absolute-indirect
3 address-mode :axi  \ (0000,x) absolute-indexed-x-indirect
3 address-mode :ail  \ [0000]   absolute-indirect-long (jml/jmp)
2 address-mode :d    \ 00       direct
2 address-mode :dx   \ 00,x     direct-indexed-x
2 address-mode :dy   \ 00,y     direct-indexed-y
2 address-mode :di   \ (00)     direct-indirect
2 address-mode :dxi  \ (00,x)   direct-indexed-x-indirect
2 address-mode :diy  \ (00),y   direct-indirect-indexed-y
2 address-mode :dil  \ [00]     direct-indirect-long
2 address-mode :dily \ [00],y   direct-indirect-long-indexed-y
2 address-mode :#    \ #00      immediate-8
3 address-mode :##   \ #0000    immediate-16
1 address-mode :.    \          implied
2 address-mode :s    \ 00,s     stack-relative
2 address-mode :siy  \ (00,s),y stack-relative-indirect-indexed-y
: := create c,       \ 00,00    block-move
  does> ( pfa -- )
    c@ tc, ( swap ? ) tc, tc, ;
: :#m create c,      \ #MMmm    immediate-m-size
  does> ( pfa -- )
    c@ tc, asm-m @ case
        0 of t, endof
        1 of tc, endof
        2 of abort" M state unknown" endof
    endcase ;
: :#x create c,      \ #XXxx    immediate-x-size
  does> ( pfa -- )
    c@ tc, asm-x @ case
        0 of t, endof
        1 of tc, endof
        2 of abort" X state unknown" endof
    endcase ;
: :r create c,       \          relative-8
    does> ( ta pfa -- )
      c@ tc, arg-rel8, ;
: :rr create c,      \          relative-16
    does> ( ta pfa -- )
      c@ tc, ( ta )
      there 2 + - \ proper relative
      0ffff and \ wrapped to bank
      t, ;

: :rw create c,      \          rockwell bit ops
    \ These are for rockwell bit op extensions
    \ not present on nmos, 65c816, etc
    \ Rockwell extensions (not present in 65c816)
    \ | 7 | 6 | 5 | 4 | 3 | 2 | 1 | 0 |
    \ | 0 | reset
    \ | 1 | set
    \ |   | n   n   n | bit number
    \ |               | 0 | branch if
    \ |               | 1 | reset/set memory
    \ these are direct but encode the bit selected in the opcode
  does> ( bit zaddr pfa -- )
    c@ rot ( zaddr opcode bit )
    7 and 4 lshift or tc, ( zaddr )
    tc, ;

: :rwb create c,     \          rockwell branches
    \ as above, but with a rel8 offset to branch to
    \ not present on 65c816
  does> ( bit zaddr rel8 pfa -- )
    c@ >r rot ( zaddr rel8 bit )
    7 and 4 lshift r> or tc, ( zaddr rel8 )
    swap tc, ( rel8 )
    arg-rel8, ;

: :db create c,      \          alt rockwell branches
    \ for use with bit encoded in the insn mnemonic
    \ not present on 65c816
  does> ( zaddr rel8 pfa -- )
    c@ tc, swap tc, arg-rel8, ;

00 :#    brk:#    08 :.    php:.    10 :r    bpl:r
01 :dx   ora:dxi  09 :#m   ora:#m   11 :diy  ora:diy
02 :#    cop:#    0a :.    asl:.    12 :di   ora:di
03 :s    ora:s    0b :.    phd:.    13 :siy  ora:siy
04 :d    tsb:d    0c :a    tsb:a    14 :d    trb:d
05 :d    ora:d    0d :a    ora:a    15 :dx   ora:dx
06 :d    asl:d    0e :a    asl:a    16 :dx   asl:dx
07 :dil  ora:dil  0f :l    ora:l    17 :dily ora:dily

18 :.    clc:.    20 :a    jsr:a    28 :.    plp:.
19 :ay   ora:ay   21 :dxi  and:dxi  29 :#m   and:#m
1a :.    inc:.    22 :l    jsr:l    2a :.    rol:.
1b :.    tcs:.    23 :s    and:s    2b :.    pld:.
1c :a    trb:a    24 :d    bit:d    2c :a    bit:a
1d :ax   ora:ax   25 :d    and:d    2d :a    and:a
1e :ax   asl:ax   26 :d    rol:d    2e :a    rol:a
1f :lx   ora:lx   27 :dil  and:dil  2f :l    and:l

30 :r    bmi:r    38 :.    sec:.    40 :.    rti:.
31 :diy  and:diy  39 :ay   and:ay   41 :dxi  eor:dxi
32 :di   and:di   3a :.    dec:.    42 :#    wdm:#
33 :siy  and:siy  3b :.    tsc:.    43 :s    eor:s
34 :dx   bit:dx   3c :ax   bit:ax   44 :=    mvp
35 :dx   and:dx   3d :ax   and:ax   45 :d    eor:d
36 :dx   rol:dx   3e :ax   rol:ax   46 :d    lsr:d
37 :dily and:dily 3f :lx   and:lx   47 :dil  eor:dil

48 :.    pha:.    50 :r    bvc:r    58 :.    cli:.
49 :#m   eor:#m   51 :diy  eor:diy  59 :ay   eor:ay
4a :.    lsr:.    52 :di   eor:di   5a :.    phy:.
4b :.    phk:.    53 :siy  eor:siy  5b :.    tcd:.
4c :a    jmp:a    54 :=    mvn      5c :l    jmp:l
4d :a    eor:a    55 :dx   eor:dx   5d :ax   eor:ax
4e :a    lsr:a    56 :dx   lsr:dx   5e :ax   lsr:ax
4f :l    eor:l    57 :dily eor:dily 5f :lx   eor:lx

60 :.    rts:.    68 :.    pla:.    70 :r    bvs:r
61 :dxi  adc:dxi  69 :#m   adc:#m   71 :diy  adc:diy
62 :r    per:r    6a :.    ror:.    72 :di   adc:di
63 :s    adc:s    6b :.    rtl:.    73 :siy  adc:siy
64 :d    stz:d    6c :ai   jmp:ai   74 :dx   stz:dx
65 :d    adc:d    6d :a    adc:a    75 :dx   adc:dx
66 :d    ror:d    6e :a    ror:a    76 :dx   ror:dx
67 :dil  adc:dil  6f :l    adc:l    77 :dily adc:dily

78 :.    sei:.    80 :r    bra:r    88 :.    dey:.
79 :ay   adc:ay   81 :dxi  sta:dxi  89 :#m   bit:#m
7a :.    ply:.    82 :rr   brl:rr   8a :.    txa:.
7b :.    tdc:.    83 :s    sta:s    8b :.    phb:.
7c :axi  jmp:axi  84 :d    sty:d    8c :a    sty:a
7d :ax   adc:ax   85 :d    sta:d    8d :a    sta:a
7e :ax   ror:ax   86 :d    stx:d    8e :a    stx:a
7f :lx   adc:lx   87 :dil  sta:dil  8f :l    sta:l

90 :r    bcc:r    98 :.    tya:.    a0 :#x   ldy:#x
91 :diy  sta:diy  99 :ay   sta:ay   a1 :dxi  lda:dxi
92 :di   sta:di   9a :.    txs:.    a2 :#x   ldx:#x
93 :siy  sta:siy  9b :.    txy:.    a3 :s    lda:s
94 :dx   sty:dx   9c :a    stz:a    a4 :d    ldy:d
95 :dx   sta:dx   9d :ax   sta:ax   a5 :d    lda:d
96 :dy   stx:dy   9e :ax   stz:ax   a6 :d    ldx:d
97 :dily sta:dily 9f :lx   sta:lx   a7 :dil  lda:dil

a8 :.    tay:.    b0 :r    bcs:r    b8 :.    clv:.
a9 :#m   lda:#m   b1 :diy  lda:diy  b9 :ay   lda:ay
aa :.    tax:.    b2 :di   lda:di   ba :.    tsx:.
ab :.    plb:.    b3 :siy  lda:siy  bb :.    tyx:.
ac :a    ldy:a    b4 :dx   ldy:dx   bc :ax   ldy:ax
ad :a    lda:a    b5 :dx   lda:dx   bd :ax   lda:ax
ae :a    ldx:a    b6 :dy   ldx:dy   be :ay   ldx:ay
af :l    lda:l    b7 :dily lda:dily bf :lx   lda:lx

c0 :#x   cpy:#x   c8 :.    iny:.    d0 :r    bne:r
c1 :dxi  cmp:dxi  c9 :#m   cmp:#m   d1 :diy  cmp:diy
( c2 rep )        ca :.    dex:.    d2 :di   cmp:di
c3 :s    cmp:s    cb :.    wai:.    d3 :siy  cmp:siy
c4 :d    cpy:d    cc :a    cpy:a    d4 :d    phe:d
c5 :d    cmp:d    cd :a    cmp:a    d5 :dx   cmp:dx
c6 :d    dec:d    ce :a    dec:a    d6 :dx   dec:dx
c7 :dil  cmp:dil  cf :l    cmp:l    d7 :dily cmp:dily

d8 :.    cld:.    e0 :#x   cpx:#x   e8 :.    inx:.
d9 :ay   cmp:ay   e1 :dxi  sbc:dxi  e9 :#m   sbc:#m
da :.    phx:.    ( e2 sep )        ea :.    nop:.
db :.    stp:.    e3 :s    sbc:s    eb :.    xba:.
dc :ail  jmp:ail  e4 :d    cpx:d    ec :a    cpx:a
dd :ax   cmp:ax   e5 :d    sbc:d    ed :a    sbc:a
de :ax   dec:ax   e6 :d    inc:d    ee :a    inc:a
df :lx   cmp:lx   e7 :dil  sbc:dil  ef :l    sbc:l

f0 :r    beq:r    f8 :.    sed:.
f1 :diy  sbc:diy  f9 :ay   sbc:ay
f2 :di   sbc:di   fa :.    plx:.
f3 :siy  sbc:siy  ( fb xce )
f4 :##   phe:##   fc :axi  jsr:axi
f5 :dx   sbc:dx   0fd :ax  sbc:ax
f6 :dx   inc:dx   fe :ax   inc:ax
f7 :dily sbc:dily ff :lx   sbc:lx

: rep:# ( i8flags -- )
    c2 tc, dup tc,
    dup 20 and if 0 asm-m ! then
    dup 10 and if 0 asm-x ! then
    drop ;

: sep:# ( i8flags -- )
    e2 tc, dup tc,
    dup 20 and if 1 asm-m ! then
    dup 10 and if 1 asm-x ! then
    drop ;

00 :.    brk:.      \ brk with "no" argument
1a :.    ina:.      \ inc a aka inc
3a :.    dea:.      \ dec a aka dec
5c :l    jml:l      \ jml aka jmp:l
62 :r    phe:r      \ another per
6b :.    rts:l      \ rtl aka rts:l
82 :rr   bra:rr     \ brl aka bra:rr
90 :r    blt:r      \ aka bcc
b0 :r    bge:r      \ aka bcs
c9 :#m   cpa:#m     \ cmp a imm

\ for jmp:ail--

\ The JMP (addr) instruction will always read the new program
\ counter from Bank 0 (ie, JMP ($8888) will read 2 bytes from
\ $00:8888).

\ The JML [addr] instruction will always read the new program
\ counter from Bank 0 (ie, JML [$9999] will read 3 bytes from
\ $00:9999).

\ The JMP (addr, X) instruction will read the new program
\ counter from the Program Bank (PBR) (ie, JMP ($AAAA, X) will
\ read 2 bytes from PBR:{$AAAA + X}).

\ Rockwell extensions (not present in 65c816)
\ | 7 | 6 | 5 | 4 | 3 | 2 | 1 | 0 |
\ | 0 = reset
\ | 1 = set
\ |     n   n   n = bit number
\ |                 0 = branch if
\ |                 1 = reset/set memory
\ use like 4 $83 rmb:d --> $47 $83
07 :rwb bbr:d
87 :rwb bbs:d
0f :rw rmb:d
8f :rw smb:d

\ alternative syntax for rockwell extensions
\ use like $83 rmb4:d --> $47 $83
07 :db bbr0:d 87 :db bbs0:d 0f :d rmb0:d 8f :d smb0:d
17 :db bbr1:d 97 :db bbs1:d 1f :d rmb1:d 9f :d smb1:d
27 :db bbr2:d a7 :db bbs2:d 2f :d rmb2:d af :d smb2:d
37 :db bbr3:d b7 :db bbs3:d 3f :d rmb3:d bf :d smb3:d
47 :db bbr4:d c7 :db bbs4:d 4f :d rmb4:d cf :d smb4:d
57 :db bbr5:d d7 :db bbs5:d 5f :d rmb5:d df :d smb5:d
67 :db bbr6:d e7 :db bbs6:d 6f :d rmb6:d ef :d smb6:d
77 :db bbr7:d f7 :db bbs7:d 7f :d rmb7:d ff :d smb7:d

: state-lost
    2 asm-e !
    2 asm-m !
    2 asm-x ! ;

: set-emulation
    1 asm-e !
    1 asm-m !
    1 asm-x ! ;

: xce:. ( -- )
    fb tc, there 2 - tc@ case
	18 ( clc ) of 0 asm-e ! endof
        38 ( sec ) of set-emulation endof
        >r
        there 3 - tc@ case
	    e2 ( sep ) of there 2 - tc@ 1 and if
		    set-emulation else
                    state-lost then endof
	    c2 ( rep ) of there 2 - tc@ 1 and if
                    0 asm-e ! else
                    state-lost then endof
            >r state-lost r>
        endcase
        r>
    endcase ;

0 enum: pl/ mi/ vc/ vs/ cc/ cs/ ne/ eq/ ;enum
4 constant lt/
5 constant ge/

: condbranch ( ta condition -- )
    \ emit bpl bmi bvc bvs bcc bcs bne beq depending on cond
    5 lshift 10 or tc,
    arg-rel8, ;

: is-short-branch ( opcode -- f )
    \ Identify short branch instructions.
    dup 1f and 10 = swap 80 = or ;

: patch-branch ( dest ta -- )
    \ Patch the short branch instruction at ta to target dest.
    assert1( dup tc@ is-short-branch )
    >r r@ 2 + - r> 1+ tc! ;

: notcc ( condition -- condition )
    1 xor ;

: leap ( ta -- )
    dup
    there 2 + - -80 7F within if
	bra:r
    else
	in-bank-code-address and \ wrap, if needed
	brl:rr
    then ;

: begin, ( -- ta _begin )
    there _begin ;
: until, ( ta _begin cc -- )
    swap !_begin notcc condbranch ;
: again, ( ta _begin -- ) !_begin leap ;
: if, ( cc -- ta _if )
    notcc there swap condbranch
    there 2 - _if ;
: else, ( ta _if -- ta _if )
    !_if clc:. there bcc:r
    there 2 - swap there swap patch-branch _if ;
: then, ( ta _if -- ) !_if there swap patch-branch ;
: while, ( ta _begin cc -- ta ta _while ) swap !_begin if, swap _while ;
: repeat, ( ta ta _while -- ) !_while again, then, ;

: condbranch-long ( ta condition -- )
    if, brl:rr then, ;

: is-long-branch ( opcode -- f )
    82 = ;

: patch-branch-long ( dest ta -- )
    \ Patch the brl:rr insn at ta to dest.
    assert1( dup tc@ is-long-branch )
    >r r@ 3 + - r> 1+ t! ;

: ifl, ( cc -- ta _ifl )
    notcc there swap condbranch-long
    there 3 - _ifl ;
: elsel, ( ta _ifl -- ta _ifl )
    !_ifl there brl:rr
    there 3 - swap there swap patch-branch-long _ifl ;
: thenl, ( ta _ifl -- ) !_if there swap patch-branch-long ;

only forth definitions
