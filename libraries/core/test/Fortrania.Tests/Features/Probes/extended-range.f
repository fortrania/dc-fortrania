C> feature: A jump out of a `DO` loop and back into it
C> standard: FORTRAN 66 and before
C> area: Control
C> status: not yet
C> order: 40
C> note: A jump into a loop from outside it is refused.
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
