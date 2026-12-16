C     A Hollerith constant given to an integer: the characters are the
C     same bytes on every machine, and the number they are is not.
      PROGRAM HOLLER
      INTEGER I
      DATA I /4HABCD/
      PRINT '(A,1X,Z8.8)', 'hollerith', I
      END
