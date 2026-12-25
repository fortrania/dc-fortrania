C> feature: Integers of 64 bits, `INTEGER*8`
C> standard: Extensions to FORTRAN 77 in wide use
C> area: Types
C> status: done
C> order: 530
      PROGRAM MAIN
      INTEGER*8 BIG
      BIG = 3000000000_8
      PRINT '(I12)', BIG
      END
