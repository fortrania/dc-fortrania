      PROGRAM MAIN
      INTEGER I
      REAL X
      I = 42
      X = 3.25
      WRITE ( *, 100 ) I, X
      WRITE ( 6, '(A,I4)' ) 'value', I
  100 FORMAT ( 1X, 'I =', I5, 3X, 'X =', F8.3 )
      END
