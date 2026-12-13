C> feature: Continuation lines, by a character in column 6
C> standard: FORTRAN 77
C> area: Source form
C> status: done
C> order: 60
      PROGRAM MAIN
      INTEGER I
      I = 1 +
     1    2 +
     2    3
      PRINT '(I3)', I
      END
