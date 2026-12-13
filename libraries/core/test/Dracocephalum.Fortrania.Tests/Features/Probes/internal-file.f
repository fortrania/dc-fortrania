      PROGRAM MAIN
      CHARACTER*10 TEXT
      INTEGER I
      WRITE ( TEXT, '(I5,A)' ) 77, 'x'
      READ ( TEXT, '(I5)' ) I
      PRINT '(3A,I4)', '[', TEXT, ']', I
      END
