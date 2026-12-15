C> feature: Integers of other sizes, `INTEGER*8`, `INTEGER*2` and `INTEGER*1`
C> standard: Extensions to FORTRAN 77 in wide use
C> area: Types
C> status: not yet
C> order: 530
C> note: An integer is 32 bits.
      PROGRAM MAIN
      INTEGER*8 BIG
      BIG = 3000000000_8
      PRINT '(I12)', BIG
      END
