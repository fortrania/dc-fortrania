C> feature: Statement functions
C> standard: FORTRAN 77
C> area: Procedures
C> status: done
C> order: 330
      PROGRAM MAIN
      REAL X, SQ, HYP
      SQ ( X ) = X * X
      HYP ( X, Y ) = SQRT ( SQ ( X ) + SQ ( Y ) )
      PRINT '(F6.2)', HYP ( 3.0, 4.0 )
      END
