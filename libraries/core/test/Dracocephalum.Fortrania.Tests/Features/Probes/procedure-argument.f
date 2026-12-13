      PROGRAM MAIN
      REAL APPLY, HALF
      EXTERNAL HALF
      PRINT '(F5.1)', APPLY ( HALF, 9.0 )
      END
      REAL FUNCTION APPLY ( F, X )
      REAL F, X
      EXTERNAL F
      APPLY = F ( X ) + 1.0
      END
      REAL FUNCTION HALF ( X )
      REAL X
      HALF = X / 2.0
      END
