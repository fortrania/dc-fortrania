      PROGRAM MAIN
      INTEGER I, J
      OPEN ( 11, STATUS = 'SCRATCH', FORM = 'UNFORMATTED' )
      WRITE ( 11 ) 5, 6
      WRITE ( 11 ) 7, 8
      ENDFILE ( 11 )
      REWIND ( 11 )
      READ ( 11 ) I, J
      READ ( 11 ) I, J
      BACKSPACE ( 11 )
      READ ( 11 ) I
      CLOSE ( 11 )
      PRINT '(2I3)', I, J
      END
