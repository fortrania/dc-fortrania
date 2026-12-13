C> feature: `INQUIRE`, by unit and by file
C> standard: FORTRAN 77
C> area: Input and output
C> status: done
C> order: 470
C> variances: io-inquire-by-another-path
      PROGRAM MAIN
      LOGICAL THERE, OPENED
      INQUIRE ( FILE = 'no-such-file.xyz', EXIST = THERE )
      INQUIRE ( UNIT = 13, OPENED = OPENED )
      PRINT '(2L2)', THERE, OPENED
      END
