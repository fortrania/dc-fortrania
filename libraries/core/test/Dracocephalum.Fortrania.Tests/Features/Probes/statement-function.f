      PROGRAM MAIN
      REAL X, SQ, HYP
      SQ ( X ) = X * X
      HYP ( X, Y ) = SQRT ( SQ ( X ) + SQ ( Y ) )
      PRINT '(F6.2)', HYP ( 3.0, 4.0 )
      END
