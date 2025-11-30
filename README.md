# 816asm

A Forth-based assembler for 65c816 and other 6502-family processors

## Current features

* Works for generating small binary objects with no linking or object format
* Forth assembler-style loop constructs remove (most of) the need for symbols
* Nice hexadecimal debug output showing loop and conditional backpatching
* Mostly portable Forth code
* Easy to add instructions from other processor variants
* Instead of macros, the full power of the hosting Forth environment is avaliable

## Current limitations

* Mostly 816-centric; originally the branches used BRA ($80) which is not present on NMOS varieties.  (mitigated for now with clc, bcc)
* (Mis-)uses the Forth BLOCK words for assembling arbitrarily large target data.  In standard forth, block zero should not be used, but here it is.
* Non-long-addresses (i.e. all 6502 style addresses) are limited to the wordsize of the host Forth system.
   * On a 16bit forth, that limits things to 64k, but code is bank-wrapped on the 65816 anyway so that should be fine.
   * Explicitly 24bit address forms are split into (low16, bank) form; this maps nicely to the Forth doubleword syntax on 16bit forths but is easier specified separately on larger (32, 64bit, etc) host systems.

## To-do next

* Replace the BLOCK access words with equivalent file words to improve portability
* Split instruction table handling by cpu-type, so that N6502, 65C02, 65SC02, 65CE02, Hudson C6280, etc., and 65816/65802 activate different sets of accepted words.
* Likewise make loop operators use appropriate features for the active processor (`offset bra:r` vs `clc:. offset bcc:r`)
* Restructure those tables for more useful disassembly with timing information

## Similar prior work

* Forth in general, especially early FigForth
* Brad Rodriguez's excellent articles on writing assemblers in Forth: https://www.bradrodriguez.com/papers/tcjassem.txt etc.
* Scot Stevenson's excellent "A Typist's 65816 Assembler" https://github.com/scotws/tasm65816/ - very similar goals and design choices, strongest inspiration for doing this

Relative to `scotws`'s assembler, this one uses colon (`:`) to separate instruction mnemonic and addressing mode; Forth likes to parse unknown symbols as numbers in whatever number base is in use, so things like `ADC.A` rightfully generate warnings in better forth compilers.

Additionally the modes are shuffled a bit:
| --- | --- |
| tasm65816-style | 816asm-style |
| (blank absolute) | :a |
| .a (accumulator) | :. (bundled into implied) |
| .x | :ax |
| .y | :ay |
| .il | :ail |

A variety of instructions are spelled a bit different where convenient, but most forms are accepted.  (NMOS, CMOS, and 816 are all active at once, which is usually not desirable)

This assembler uses a unified `address-mode` word for implementing the instructions, with two-stage or "nested" `DOES>` forms, but that probably makes no difference for end users, should they ever exist.

## Examples

* `detect-sim.fs` - An implementation of Chromatix's CPU detection method; see [this forum post](http://forum.6502.org/viewtopic.php?f=2&t=5931); demonstrates assembling some tricky code and using conditional forms.  Outputs a binary image suitable for llvm-mos-sdk's simulator; when run this emits a letter for the CPU it found:
```
\ O - old NMOS 6502 rev A (no ROR insn)
\ N - NMOS 6502 post rev A (ROR working)
\ n - NMOS simulator with 1-byte NOPs
\ d - NMOS without Decimal mode (eg. Ricoh 2A03)
\ S - 65SC02
\ C - 65C02
\ E - 65CE02
\ H - HuC6280
\ 8 - 65C816 or 65C802
```

Example invocation, with debug dump showing the back-patching as addresses are determined:
```
$ gforth examples/detect-sim.fs 

1FFC:                                    00 20 00 00
2000:A9 00 85 84 85 85 A9 1D 85 83 A9 6B 85 1D A9 4E
2010:47 83 45 83 C9 4E D0 FE 58 F8 A9 90 69 10 D8 78
2020:90 FE A9 4E 2A 6A B0 FE A9 4F
2027:                     02
202A:                              18 90 FE
2021:   0B
202D:                                       A9 64
202C:                                    02
2017:                     17
202F:                                             C9
2030:53 D0 04 80 02 A9 6E C9 43 D0 FE A0 01 C0 01 C2
2040:08 D0 FE C0 00 D0 FE 7A A9 48
2046:                  03
204A:                              18 90 FE
2042:      0A
204D:                                       A9 45
204C:                                    02
203A:                              14
204F:                                             C9
2050:38 D0 FE 38 FB B0 FE 7A
2056:                  01
2052:      05
2058:                        8D F9 FF A9 0A 8D F9 FF
2060:A9 00 8D F8 FF 00 00
1FFE:                                          67 00
2067:                     FA FF 06 00 00 20 00 20 F7
2070:FF
```

* `dos33-bootsector.fs` - Assembles to Apple DOS 3.3's boot sector (minus the patch area) in a 5.25" .dsk image (with only that boot sector in it).

```
$ gforth examples/dos33-bootsector.fs

0800:01 A5 27 C9 09 D0 FE A5 2B 4A 4A 4A 4A 09 C0 85
0810:3F A9 5C 85 3E 18 AD FE 08 6D FF 08 8D FE 08
0806:                  18
081F:                                             AE
0820:FF 08 30 FE BD 4D 08 85 3D CE FF 08 AD FE 08 85
0830:27 CE FE 08 A6 2B 6C 3E 00
0823:         15
0839:                           EE FE 08 EE FE 08 20
0840:89 FE 20 93 FE A6 2B 6C FD 08 00 0D 0B 09 07 05
0850:03 01 0E 0C 0A 08 06 04 02 0F EA EA EA EA EA EA
0860:EA EA EA EA EA EA EA EA EA EA EA EA EA EA EA EA
0870:EA EA EA EA EA EA EA EA EA EA EA EA EA EA EA EA
0880:EA EA EA EA EA EA EA EA EA EA EA EA EA EA EA EA
0890:EA EA EA EA EA EA EA EA EA EA EA EA EA EA EA EA
08A0:EA EA EA EA EA EA EA EA EA EA EA EA EA EA EA EA
08B0:EA EA EA EA EA EA EA EA EA EA EA EA EA EA EA EA
08C0:EA EA EA EA EA EA EA EA EA EA EA EA EA EA EA EA
08D0:EA EA EA EA EA EA EA EA EA EA EA EA EA EA EA EA
08E0:EA EA EA EA EA EA EA EA EA EA EA EA EA EA EA EA
08F0:EA EA EA EA EA EA EA EA EA EA EA EA EA 00 B6 09
```
