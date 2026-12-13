      PROGRAM MAIN
      INTEGER I, N
      N = 0
      DO 10 I = 1, 3
         GO TO 20
    5    CONTINUE
   10 CONTINUE
      PRINT '(I3)', N
      STOP
   20 N = N + I
      GO TO 5
      END
