C> feature: `SUBROUTINE` and `FUNCTION`, with arguments passed by reference
C> standard: FORTRAN 77
C> area: Procedures
C> status: done
C> order: 320
      PROGRAM MAIN
      INTEGER N, TWICE
      N = 4
      CALL BUMP ( N )
      PRINT '(2I4)', N, TWICE ( N )
      END
      SUBROUTINE BUMP ( K )
      INTEGER K
      K = K + 1
      END
      INTEGER FUNCTION TWICE ( K )
      INTEGER K
      TWICE = 2 * K
      END
