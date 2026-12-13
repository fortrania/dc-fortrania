C> feature: `DO` with a label: a step, a step below zero, and no turn at all
C> standard: FORTRAN 77
C> area: Control
C> status: done
C> order: 280
      PROGRAM MAIN
      INTEGER I, N
      N = 0
      DO 10 I = 1, 9, 2
         N = N + I
   10 CONTINUE
      DO 20 I = 5, 1, -2
         N = N + 100
   20 CONTINUE
      DO 30 I = 3, 1
         N = N + 1000
   30 CONTINUE
      PRINT '(2I5)', N, I
      END
