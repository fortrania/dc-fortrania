C> feature: A Hollerith constant as an argument
C> standard: FORTRAN 66 and before
C> area: Text in numbers
C> status: done
C> order: 20
C> variances: hollerith-as-text-argument, hollerith-short-argument
      PROGRAM MAIN
      CALL SHOW ( 4HWXYZ )
      END
      SUBROUTINE SHOW ( W )
      INTEGER W
      PRINT '(A4)', W
      END
