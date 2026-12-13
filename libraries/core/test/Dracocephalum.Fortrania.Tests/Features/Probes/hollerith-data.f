C> feature: Hollerith constants in `DATA`, text kept in numbers
C> standard: FORTRAN 66 and before
C> area: Text in numbers
C> status: done
C> order: 10
C> variances: hollerith-too-long
      PROGRAM MAIN
      INTEGER W
      DATA W / 4HABCD /
      PRINT '(A4)', W
      END
