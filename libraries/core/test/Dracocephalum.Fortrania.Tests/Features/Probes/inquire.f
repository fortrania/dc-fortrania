      PROGRAM MAIN
      LOGICAL THERE, OPENED
      INQUIRE ( FILE = 'no-such-file.xyz', EXIST = THERE )
      INQUIRE ( UNIT = 13, OPENED = OPENED )
      PRINT '(2L2)', THERE, OPENED
      END
