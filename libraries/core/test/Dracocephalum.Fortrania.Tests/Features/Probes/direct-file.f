      PROGRAM MAIN
      INTEGER I
      OPEN ( 12, STATUS = 'SCRATCH', ACCESS = 'DIRECT', RECL = 16 )
      WRITE ( 12, REC = 3 ) 33
      WRITE ( 12, REC = 1 ) 11
      READ ( 12, REC = 3 ) I
      CLOSE ( 12 )
      PRINT '(I3)', I
      END
