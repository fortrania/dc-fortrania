C> feature: Integers of other sizes, `INTEGER*2` and `INTEGER*1`
C> standard: Extensions to FORTRAN 77 in wide use
C> area: Types
C> status: not yet
C> order: 531
C> note: An integer is of 32 bits or of 64.
      PROGRAM MAIN
      INTEGER*2 SMALL
      SMALL = 300
      PRINT '(I6)', SMALL
      END
