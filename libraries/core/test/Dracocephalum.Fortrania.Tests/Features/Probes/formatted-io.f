C> feature: Formatted `WRITE` and `PRINT`, with `FORMAT` statements
C> standard: FORTRAN 77
C> area: Input and output
C> status: done
C> order: 410
C> variances: io-console-not-connected, io-write-fails-part-way
      PROGRAM MAIN
      INTEGER I
      REAL X
      I = 42
      X = 3.25
      WRITE ( *, 100 ) I, X
      WRITE ( 6, '(A,I4)' ) 'value', I
  100 FORMAT ( 1X, 'I =', I5, 3X, 'X =', F8.3 )
      END
