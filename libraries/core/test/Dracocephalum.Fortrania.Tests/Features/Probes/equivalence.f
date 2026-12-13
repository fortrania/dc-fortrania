C> feature: `EQUIVALENCE`, two names for one storage
C> standard: FORTRAN 77
C> area: Storage
C> status: done
C> order: 200
      PROGRAM MAIN
      REAL A ( 4 ), B ( 2 )
      EQUIVALENCE ( A ( 3 ), B ( 1 ) )
      A ( 3 ) = 7.0
      A ( 4 ) = 8.0
      PRINT '(2F5.1)', B
      END
