C> feature: `BLOCK DATA`, giving a common block its first values
C> standard: FORTRAN 77
C> area: Storage
C> status: done
C> order: 190
      PROGRAM MAIN
      INTEGER K ( 3 )
      COMMON / TAB / K
      PRINT '(3I3)', K
      END
      BLOCK DATA INIT
      INTEGER K ( 3 )
      COMMON / TAB / K
      DATA K / 4, 5, 6 /
      END
