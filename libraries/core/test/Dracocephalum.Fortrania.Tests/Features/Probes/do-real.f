      PROGRAM MAIN
      REAL X, T
      T = 0.0
      DO 10 X = 0.5, 2.0, 0.5
         T = T + X
   10 CONTINUE
      PRINT '(F6.2)', T
      END
