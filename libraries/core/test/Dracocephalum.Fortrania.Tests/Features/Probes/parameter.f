C> feature: `PARAMETER`, with constant expressions
C> standard: FORTRAN 77
C> area: Declarations
C> status: done
C> order: 140
      PROGRAM MAIN
      INTEGER N, M
      DOUBLE PRECISION PI
      CHARACTER*(*) WORD
      PARAMETER ( N = 4, M = 2 * N + 1, PI = 3.14159D0 )
      PARAMETER ( WORD = 'fixed' )
      PRINT '(2I3,F8.5,1X,A)', N, M, PI, WORD
      END
