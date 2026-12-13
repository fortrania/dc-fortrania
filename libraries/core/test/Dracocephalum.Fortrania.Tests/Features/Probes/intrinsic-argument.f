C> feature: An intrinsic function passed as an argument, by `INTRINSIC` and its specific name
C> standard: FORTRAN 77
C> area: Procedures
C> status: done
C> order: 380
      PROGRAM MAIN
      DOUBLE PRECISION APPLY
      INTRINSIC DSQRT
      PRINT '(F6.2)', APPLY ( DSQRT, 16.0D0 )
      END
      DOUBLE PRECISION FUNCTION APPLY ( F, X )
      DOUBLE PRECISION F, X
      EXTERNAL F
      APPLY = F ( X )
      END
