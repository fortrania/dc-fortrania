C> feature: List-directed input and output, `*`
C> standard: FORTRAN 77
C> area: Input and output
C> status: done
C> order: 430
      PROGRAM MAIN
      INTEGER I, J
      CHARACTER*12 LINE
      LINE = ' 12, 34'
      READ ( LINE, * ) I, J
      PRINT '(2I4)', I, J
      END
