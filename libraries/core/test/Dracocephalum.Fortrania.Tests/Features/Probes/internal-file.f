C> feature: Internal files: `READ` from and `WRITE` to a character variable
C> standard: FORTRAN 77
C> area: Input and output
C> status: done
C> order: 440
C> variances: io-internal-write-past-end, io-internal-read-past-end
      PROGRAM MAIN
      CHARACTER*10 TEXT
      INTEGER I
      WRITE ( TEXT, '(I5,A)' ) 77, 'x'
      READ ( TEXT, '(I5)' ) I
      PRINT '(3A,I4)', '[', TEXT, ']', I
      END
