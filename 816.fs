\ 65816 cross assembler - ekb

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

\ get-current ( wid )
\ vocabulary 816asm also 816asm definitions
\ ... \ define helper words
\ ( wid ) set-current \ restore original (i.e., public) compilation wordlist
\ ... \ define the public (i.e., API) words
\     \ they can refer to the helper words
\ previous \ restore original search order (helper words become invisible)

warnings @
0 warnings !

flush
use target.fb

hex
0 variable tdp tdp !
0 variable tdp-offset tdp-offset !

2 variable asm-m asm-m !
2 variable asm-x asm-x !
2 variable asm-e asm-e !

: ta>p ( ta -- a ) \ there-address to pointer
    tdp-offset @ - 0 max
    dup 3ff and swap #10 rshift
    block + ;
: there ( -- ta ) tdp @ ;
: tc@ ( ta -- c ) ta>p c@ ;
defer hook-tc!
' noop is hook-tc!
: tc! ( c ta -- ) hook-tc! ta>p c! update ;
: tc, ( c -- ) there tc! 1 tdp +! ;
: t@ ( ta -- n ) dup tc@ swap 1+ tc@ #8 lshift or ;
: t! ( n ta -- ) 2dup tc! swap #8 rshift swap 1+ tc! ;
: t, ( n -- ) dup tc, #8 rshift tc, ;
: talign ( n -- ) dup there swap mod - 0 do 0 tc, loop ;
: t," ( -- ) '"' parse 0 max 0 ?do dup c@ tc, char+ loop drop ;

: origin! ( ta -- ) \ update tdp-offset like ORG pinsn
    dup tdp @ + tdp !
    tdp-offset ! ;

-10 variable last-write-ta

: listing-hook ( c ta -- c ta )
    over over ( c ta )
    dup last-write-ta @ 1+ <> ( c ta f)
    over 0f and 0= or if
        dup s>d
        <# ':' hold # # # # '/' hold # # 0a hold #> type
        dup 0f and 3 * spaces
    else
        space
    then
    last-write-ta ! s>d
    <# # # #> type ;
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
    dup c@ swap 1+ c@           \   retrieve: length opcode
    tc,                         \   write opcode: length
    1- ?dup if                  \   retrieve argument and
        0 ?do                   \     use bytes
            dup 0ff and tc,
            8 rshift
        loop drop then ;

\ cf. https://github.com/scotws/tasm65816/
\         blob/master/tasm65816.fs#L334
\ Relative to that, several modes are renamed like:

\ (blank absolute) -> .a
\ .a (accumulator) -> .. (bundled into implied)
\ .x -> .ax
\ .y -> .ay
\ .il -> .ail

\ modes
\  :a    3 0000     absolute
\  :ax   3 0000,x   absolute-indexed-x
\  :ay   3 0000,y   absolute-indexed-y
\  :l    4 000000   long-absolute
\  :lx   4 000000,x long-absolute-indexed-x
\  :ai   3 (0000)   absolute-indirect
\  :axi  3 (0000,x) absolute-indexed-x-indirect
\  :ail  4 [0000]   absolute-indirect-long
\  :d    2 00       direct
\  :dx   2 00,x     direct-indexed-x
\  :dy   2 00,y     direct-indexed-y
\  :di   2 (00)     direct-indirect
\  :dxi  2 (00,x)   direct-indexed-x-indirect
\  :diy  2 (00),y   direct-indirect-indexed-y
\  :dil  2 [00]     direct-indirect-long
\  :dily 2 [00],y   direct-indirect-long-indexed-y
\  :#    2 #00      immediate-8
\  :##   3 #0000    immediate-16
\  :#m   ~ #MMmm    immediate-m-size
\  :#x   ~ #XXxx    immediate-x-size
\  :.    1          implied
\  :.    1 a        implied (we know it's the accumulator)
\  :s    2 00,s     stack-relative
\  :siy  2 (00,s),y stack-relative-indirect-indexed-y
\  :r    2          relative-8
\  :rr   3          relative-16
\  :=    3 00,00    block-move

3 address-mode :a
3 address-mode :ax
3 address-mode :ay
4 address-mode :l
4 address-mode :lx
3 address-mode :ai
3 address-mode :axi
4 address-mode :ail
2 address-mode :d
2 address-mode :dx
2 address-mode :dy
2 address-mode :di
2 address-mode :dxi
2 address-mode :diy
2 address-mode :dil
2 address-mode :dily
2 address-mode :#
3 address-mode :##
1 address-mode :.
2 address-mode :s
2 address-mode :siy

: := create c,
  does> ( pfa -- )
    c@ tc, ( swap ? ) tc, tc, ;

: :#m create c,
  does> ( pfa -- )
    c@ tc, asm-m @ case
        0 of t, endof
        1 of tc, endof
        2 of abort" M state unknown" endof
    endcase ;

: :#x create c,
  does> ( pfa -- )
    c@ tc, asm-x @ case
        0 of t, endof
        1 of tc, endof
        2 of abort" X state unknown" endof
    endcase ;

: arg-rel8 ( addr -- reladdr )
    there 1+ -
    dup -80 7F within if
        tc, else
        drop abort" rel8 too large"
    then ;

: :r create c,
    does> ( addr pfa -- )
      c@ tc, arg-rel8 ;

: :rr create c,
    does> ( addr pfa -- )
      c@ tc, there 2 + -       \ reladdr
      dup -8000 7FFF within if
          t, else
          drop abort" rel16 too large"
      then ;

000 :#    brk.#    008 :.    php..    010 :r    bpl.r
001 :dx   ora.dxi  009 :#m   ora.#m   011 :diy  ora.diy
002 :#    cop.#    00a :.    asl..    012 :di   ora.di
003 :s    ora.s    00b :.    phd..    013 :siy  ora.siy
004 :d    tsb.d    00c :a    tsb.a    014 :d    trb.d
005 :d    ora.d    00d :a    ora.a    015 :dx   ora.dx
006 :d    asl.d    00e :a    asl.a    016 :dx   asl.dx
007 :dil  ora.dil  00f :l    ora.l    017 :dily ora.dily

000 :.    brk..

018 :.    clc..    020 :a    jsr.a    028 :.    plp..
019 :ay   ora.ay   021 :dxi  and.dxi  029 :#m   and.#m
01a :.    inc..    022 :l    jsr.l    02a :.    rol..
01b :.    tcs..    023 :s    and.s    02b :.    pld..
01c :a    trb.a    024 :d    bit.d    02c :a    bit.a
01d :ax   ora.ax   025 :d    and.d    02d :a    and.a
01e :ax   asl.ax   026 :d    rol.d    02e :a    rol.a
01f :lx   ora.lx   027 :dil  and.dil  02f :l    and.l

01a :.    ina..

030 :r    bmi.r    038 :.    sec..    040 :.    rti..
031 :diy  and.diy  039 :ay   and.ay   041 :dxi  eor.dxi
032 :di   and.di   03a :.    dec..    042 :#    wdm.#
033 :siy  and.siy  03b :.    tsc..    043 :s    eor.s
034 :dx   bit.dx   03c :ax   bit.ax   044 :=    mvp
035 :dx   and.dx   03d :ax   and.ax   045 :d    eor.d
036 :dx   rol.dx   03e :ax   rol.ax   046 :d    lsr.d
037 :dily and.dily 03f :lx   and.lx   047 :dil  eor.dil

03a :.    dea..

048 :.    pha..    050 :r    bvc.r    058 :.    cli..
049 :#m   eor.#m   051 :diy  eor.diy  059 :ay   eor.ay
04a :.    lsr..    052 :di   eor.di   05a :.    phy..
04b :.    phk..    053 :siy  eor.siy  05b :.    tcd..
04c :a    jmp.a    054 :=    mvn      05c :l    jmp.l
04d :a    eor.a    055 :dx   eor.dx   05d :ax   eor.ax
04e :a    lsr.a    056 :dx   lsr.dx   05e :ax   lsr.ax
04f :l    eor.l    057 :dily eor.dily 05f :lx   eor.lx

05c :l    jml.l

060 :.    rts..    068 :.    pla..    070 :r    bvs.r
061 :dxi  adc.dxi  069 :#m   adc.#m   071 :diy  adc.diy
062 :r    per.r    06a :.    ror..    072 :di   adc.di
063 :s    adc.s    06b :.    rtl..    073 :siy  adc.siy
064 :d    stz.d    06c :ai   jmp.ai   074 :dx   stz.dx
065 :d    adc.d    06d :a    adc.a    075 :dx   adc.dx
066 :d    ror.d    06e :a    ror.a    076 :dx   ror.dx
067 :dil  adc.dil  06f :l    adc.l    077 :dily adc.dily

062 :r    phe.r
06b :.    rts.l

078 :.    sei..    080 :r    bra.r    088 :.    dey..
079 :ay   adc.ay   081 :dxi  sta.dxi  089 :#m   bit.#m
07a :.    ply..    082 :rr   brl.rr   08a :.    txa..
07b :.    tdc..    083 :s    sta.s    08b :.    phb..
07c :axi  jmp.axi  084 :d    sty.d    08c :a    sty.a
07d :ax   adc.ax   085 :d    sta.d    08d :a    sta.a
07e :ax   ror.ax   086 :d    stx.d    08e :a    stx.a
07f :lx   adc.lx   087 :dil  sta.dil  08f :l    sta.l

082 :rr bra.rr

090 :r    bcc.r    098 :.    tya..    0a0 :#x   ldy.#x
091 :diy  sta.diy  099 :ay   sta.ay   0a1 :dxi  lda.dxi
092 :di   sta.di   09a :.    txs..    0a2 :#x   ldx.#x
093 :siy  sta.siy  09b :.    txy..    0a3 :s    lda.s
094 :dx   sty.dx   09c :a    stz.a    0a4 :d    ldy.d
095 :dx   sta.dx   09d :ax   sta.ax   0a5 :d    lda.d
096 :dy   stx.dy   09e :ax   stz.ax   0a6 :d    ldx.d
097 :dily sta.dily 09f :lx   sta.lx   0a7 :dil  lda.dil

090 :r    blt.r

0a8 :.    tay..    0b0 :r    bcs.r    0b8 :.    clv..
0a9 :#m   lda.#m   0b1 :diy  lda.diy  0b9 :ay   lda.ay
0aa :.    tax..    0b2 :di   lda.di   0ba :.    tsx..
0ab :.    plb..    0b3 :siy  lda.siy  0bb :.    tyx..
0ac :a    ldy.a    0b4 :dx   ldy.dx   0bc :ax   ldy.ax
0ad :a    lda.a    0b5 :dx   lda.dx   0bd :ax   lda.ax
0ae :a    ldx.a    0b6 :dy   ldx.dy   0be :ay   ldx.ay
0af :l    lda.l    0b7 :dily lda.dily 0bf :lx   lda.lx

0b0 :r    bge.r

0c0 :#x   cpy.#x   0c8 :.    iny..    0d0 :r    bne.r
0c1 :dxi  cmp.dxi  0c9 :#m   cmp.#m   0d1 :diy  cmp.diy
( 0c2 rep )        0ca :.    dex..    0d2 :di   cmp.di
0c3 :s    cmp.s    0cb :.    wai..    0d3 :siy  cmp.siy
0c4 :d    cpy.d    0cc :a    cpy.a    0d4 :d    phe.d
0c5 :d    cmp.d    0cd :a    cmp.a    0d5 :dx   cmp.dx
0c6 :d    dec.d    0ce :a    dec.a    0d6 :dx   dec.dx
0c7 :dil  cmp.dil  0cf :l    cmp.l    0d7 :dily cmp.dily

: rep.# ( i8flags -- )
    0c2 tc, dup tc,
    dup 020 and if 0 asm-m ! then
    dup 010 and if 0 asm-x ! then
    drop ;

0c9 :#m   cpa.#m


0d8 :.    cld..    0e0 :#x   cpx.#x   0e8 :.    inx..
0d9 :ay   cmp.ay   0e1 :dxi  sbc.dxi  0e9 :#m   sbc.#m
0da :.    phx..    ( 0e2 sep )        0ea :.    nop..
0db :.    stp..    0e3 :s    sbc.s    0eb :.    xba..
0dc :ail  jmp.ail  0e4 :d    cpx.d    0ec :a    cpx.a
0dd :ax   cmp.ax   0e5 :d    sbc.d    0ed :a    sbc.a
0de :ax   dec.ax   0e6 :d    inc.d    0ee :a    inc.a
0df :lx   cmp.lx   0e7 :dil  sbc.dil  0ef :l    sbc.l

: sep.# ( i8flags -- )
    0e2 tc, dup tc,
    dup 020 and if 1 asm-m ! then
    dup 010 and if 1 asm-x ! then
    drop ;

0f0 :r    beq.r    0f8 :.    sed..
0f1 :diy  sbc.diy  0f9 :ay   sbc.ay
0f2 :di   sbc.di   0fa :.    plx..
0f3 :siy  sbc.siy  ( 0fb xce )
0f4 :##   phe.##   0fc :axi  jsr.axi
0f5 :dx   sbc.dx   0fd :ax   sbc.ax
0f6 :dx   inc.dx   0fe :ax   inc.ax
0f7 :dily sbc.dily 0ff :lx   sbc.lx

: state-lost
    2 asm-e !
    2 asm-m !
    2 asm-x ! ;

: set-emulation
    1 asm-e !
    1 asm-m !
    1 asm-x ! ;

: xce.. ( -- )
    0fb tc, there 2 - tc@ case
        18 ( clc ) of 0 asm-e ! endof
        38 ( sec ) of set-emulation endof
        >r
        there 3 - tc@ case
            0e2 ( sep ) of there 2 - tc@ 1 and if
                    set-emulation else
                    state-lost then endof
            0c2 ( rep ) of there 2 - tc@ 1 and if
                    0 asm-e ! else
                    state-lost then endof
            >r state-lost r>
        endcase
        r>
    endcase ;

: bigstring ( "name" -- )
    create 0 ,
  does> ( pfa -- addr len )
    dup cell+ swap @ ;

: ap" ( "..." """ -- )
    '"' parse dup >r           \ new-start new-len, R: new-len
    latestxt execute           \ new-start new-len old-start old-len
    dup >r                     \ R: new-len old-len
    rot + dup allot            \ new-start old-start total-len
           swap dup >r         \ new-start total-len old-start, R: new-len old-len old-start
    1 cells - !                \ new-start
    r> r> + r>                 \ new-start old-end new-len
    move ;

bigstring insns
ap" adcandaslbccbcsbeqbitbmibnebplbrabrkbrlbvcbvsclccldcliclv"
ap" cmpcopcpxcpydecdexdeyeorincinxinyjmpjmljsljsrldaldxldylsr"
ap" mvnmvpnoporapeapeiperphaphbphdphkphpphxphyplaplbpldplpplx"
ap" plyreprolrorrtirtlrtssbcsecsedseisepstastpstxstystztaxtay"
ap" tcdtcstdctrbtsbtsctsxtxatxstxytyatyxwaiwdmxbaxce???"

: n>inst ( n -- addr len )
    insns drop swap            \ addr n
    3 * + 3 ;                  \ addr 3

: ascii-fold-up ( c -- c )
    dup 'a' '{' within if 20 - then ;

: ascii-fold-down ( c -- c )
    dup 'A' '[' within if 20 + then ;

: inst>n ( addr len -- n )
    3 <> if
        drop #92 else
        92 0 do
            dup 3 i n>inst compare 0= if
                drop i leave
            then
        loop
        dup #92 > if
            drop #92
        then
    then ;

: abandon-input ( ... n -- ) 0 do drop loop ;
: enum: ( i -- )
    begin
        save-input parse-name s" ;enum" compare 0<> while
            restore-input drop dup constant 1+ repeat
    abandon-input drop ;

0aae1 enum: _if _begin _while _ifl _beginl _whilel ;enum

0 enum: pl mi vc vs cc cs ne eq ;enum
4 constant lt
5 constant ge

: condbranch ( ta condition -- )
    5 lshift 10 or tc,
    arg-rel8 ;

\ e.g. bar cc cb-l:
\ there-ptr
\  bcs +3 (2 bytes)
\  brl bar (3 bytes, what needs patch)
\ ...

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
    dup there 2 + -
    dup -80 7F within if
        80 ( bra ) tc, tc, drop
    else
        dup -8000 7FFF within if
            82 ( brl ) tc, t, drop
        else
            5c ( jml ) tc, drop t,
        then
    then ;

#-22 constant control-structure-mismatch

: csmcheck ( control-enum "name" -- )
    \ Do a #-22 throw unless the enum matches.
    create ,
  does> ( maybecont pfa -- )
    @ <> if
        control-structure-mismatch throw
    then ;

_if     csmcheck !_if
_begin  csmcheck !_begin
_while  csmcheck !_while
_ifl    csmcheck !_ifl
_beginl csmcheck !_beginl
_whilel csmcheck !_whilel

: begin, ( -- ta _begin )
    there _begin ;
: until, ( ta _begin cc -- )
    swap !_begin notcc condbranch ;
: again, ( ta _begin -- ) !_begin leap ;
: if, ( cc -- ta _if )
    notcc there swap condbranch
    there 2 - _if ;
: else, ( ta _if -- ta _if )
    !_if there bra.r
    there 2 - swap there swap patch-branch _if ;
: then, ( ta _if -- ) !_if there swap patch-branch ;
: while, ( ta _begin cc -- ta ta _while ) swap !_begin if, swap _while ;
: repeat, ( ta ta _while -- ) !_while again, then, ;

: condbranch-long ( ta condition -- )
    if, brl.rr then, ;

: is-long-branch ( opcode -- f )
    82 = ;

: patch-branch-long ( dest ta -- )
    \ Patch the brl.rr insn at ta to dest.
    assert1( dup tc@ is-long-branch )
    >r r@ 3 + - r> 1+ t! ;

: ifl, ( cc -- ta _ifl )
    notcc there swap condbranch-long
    there 3 - _ifl ;
: elsel, ( ta _ifl -- ta _ifl )
    !_ifl there brl.rr
    there 3 - swap there swap patch-branch-long _ifl ;
: thenl, ( ta _ifl -- ) !_if there swap patch-branch-long ;

warnings !
