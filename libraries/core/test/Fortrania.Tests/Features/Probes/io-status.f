C> feature: `IOSTAT=`, `ERR=` and `END=`
C> standard: FORTRAN 77
C> area: Input and output
C> status: done
C> order: 480
C> variances: io-after-a-failure
      PROGRAM MAIN
      INTEGER I, S
      CHARACTER*4 TEXT
      TEXT = 'abcd'
      READ ( TEXT, '(I4)', IOSTAT = S ) I
      PRINT '(L2)', S .NE. 0
      OPEN ( 14, STATUS = 'SCRATCH' )
      READ ( 14, *, END = 10 ) I
      PRINT '(A)', 'read'
   10 PRINT '(A)', 'end'
      END
