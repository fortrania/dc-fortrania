C> feature: Arrays whose bounds are arguments, and of assumed size
C> standard: FORTRAN 77
C> area: Arrays
C> status: done
C> order: 170
      PROGRAM MAIN
      DOUBLE PRECISION A ( 3, 2 ), T
      INTEGER I, J
      DO 20 J = 1, 2
         DO 10 I = 1, 3
            A ( I, J ) = I + 10 * J
   10    CONTINUE
   20 CONTINUE
      CALL TOTAL ( A, 3, 3, 2, T )
      PRINT '(F7.1)', T
      END
      SUBROUTINE TOTAL ( A, LDA, M, N, T )
      INTEGER LDA, M, N, I, J
      DOUBLE PRECISION A ( LDA, * ), T
      T = 0.0D0
      DO 20 J = 1, N
         DO 10 I = 1, M
            T = T + A ( I, J )
   10    CONTINUE
   20 CONTINUE
      END
