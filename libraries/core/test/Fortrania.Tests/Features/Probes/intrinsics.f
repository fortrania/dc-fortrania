C> feature: The intrinsic functions, by generic and by specific name
C> standard: FORTRAN 77
C> area: Procedures
C> status: done
C> order: 400
      PROGRAM MAIN
      DOUBLE PRECISION D
      D = 2.0D0
      PRINT '(I4,F6.2,F8.4,I3,F5.1,I3)', MAX ( 3, 9, 4 ), ABS ( -1.5 ),
     .   SQRT ( D ), MOD ( 17, 5 ), SIGN ( 2.0, -1.0 ), NINT ( 2.6 )
      PRINT '(3F8.4,I3)', DSIN ( D ), ATAN2 ( 1.0, 1.0 ),
     .   DBLE ( EXP ( 1.0 ) ), INT ( -3.7 )
      END
