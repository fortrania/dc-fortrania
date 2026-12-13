C> feature: `IMPLICIT`, and the types the first letter of a name gives
C> standard: FORTRAN 77
C> area: Declarations
C> status: done
C> order: 130
      PROGRAM MAIN
      IMPLICIT DOUBLE PRECISION ( A-H, O-Z )
      IMPLICIT LOGICAL ( L )
      X = 1.0D0 / 3.0D0
      K = 3
      LX = K .EQ. 3
      PRINT '(F8.5,I3,L2)', X, K, LX
      END
