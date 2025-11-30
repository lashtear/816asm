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

