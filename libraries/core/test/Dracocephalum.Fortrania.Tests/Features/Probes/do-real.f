C> feature: `DO` with a variable that is `REAL` or `DOUBLE PRECISION`
C> standard: FORTRAN 77
C> area: Control
C> status: done
C> order: 290
      PROGRAM MAIN
      REAL X, T
      T = 0.0
      DO 10 X = 0.5, 2.0, 0.5
         T = T + X
   10 CONTINUE
      PRINT '(F6.2)', T
      END
