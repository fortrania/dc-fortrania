C> feature: `SAVE`, a variable kept from call to call
C> standard: FORTRAN 77
C> area: Storage
C> status: done
C> order: 210
      PROGRAM MAIN
      INTEGER I, COUNT
      DO 10 I = 1, 3
         CALL TICK ( COUNT )
   10 CONTINUE
      PRINT '(I3)', COUNT
      END
      SUBROUTINE TICK ( N )
      INTEGER N, K
      SAVE K
      DATA K / 0 /
      K = K + 1
      N = K
      END
