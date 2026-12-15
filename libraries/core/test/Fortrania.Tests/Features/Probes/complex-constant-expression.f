C> feature: Arithmetic on complex values in a `PARAMETER`
C> standard: FORTRAN 77
C> area: Declarations
C> status: not yet
C> order: 150
      PROGRAM MAIN
      COMPLEX Z
      PARAMETER ( Z = ( 1.0, 0.5 ) * 2 )
      PRINT '(2F5.1)', Z
      END
