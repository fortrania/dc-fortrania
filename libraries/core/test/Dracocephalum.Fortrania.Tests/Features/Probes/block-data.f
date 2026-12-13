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
