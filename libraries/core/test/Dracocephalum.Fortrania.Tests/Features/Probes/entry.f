C> feature: `ENTRY`, a second way into a procedure
C> standard: FORTRAN 77
C> area: Procedures
C> status: done
C> order: 340
      PROGRAM MAIN
      INTEGER N
      CALL SETUP ( 5 )
      CALL FETCH ( N )
      PRINT '(I3)', N
      END
      SUBROUTINE SETUP ( K )
      INTEGER K, N, HELD
      SAVE HELD
      HELD = K
      RETURN
      ENTRY FETCH ( N )
      N = HELD * 2
      END
