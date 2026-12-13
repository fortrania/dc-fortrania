C> feature: A procedure passed as an argument, by `EXTERNAL`
C> standard: FORTRAN 77
C> area: Procedures
C> status: done
C> order: 370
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
