C> feature: Arrays of up to seven dimensions, with lower bounds
C> standard: FORTRAN 77
C> area: Arrays
C> status: done
C> order: 160
      PROGRAM MAIN
      INTEGER A ( 3, 0 : 2 ), B ( 2, 2, 2, 2, 2, 2, 2 ), I, J
      DIMENSION C ( -1 : 1 )
      DO 20 J = 0, 2
         DO 10 I = 1, 3
            A ( I, J ) = 10 * I + J
   10    CONTINUE
   20 CONTINUE
      B ( 2, 1, 2, 1, 2, 1, 2 ) = 5
      C ( -1 ) = 1.5
      PRINT '(3I4,F5.1)', A ( 2, 0 ), A ( 3, 2 ),
     .   B ( 2, 1, 2, 1, 2, 1, 2 ), C ( -1 )
      END
