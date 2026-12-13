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
