C> feature: Direct access files, by record number
C> standard: FORTRAN 77
C> area: Input and output
C> status: done
C> order: 460
C> variances: io-direct-read-past-last, io-direct-read-unwritten, io-direct-write-too-long
      PROGRAM MAIN
      INTEGER I
      OPEN ( 12, STATUS = 'SCRATCH', ACCESS = 'DIRECT', RECL = 16 )
      WRITE ( 12, REC = 3 ) 33
      WRITE ( 12, REC = 1 ) 11
      READ ( 12, REC = 3 ) I
      CLOSE ( 12 )
      PRINT '(I3)', I
      END
