C> feature: `GO TO` a label
C> standard: FORTRAN 77
C> area: Control
C> status: done
C> order: 230
      PROGRAM MAIN
      INTEGER I
      I = 0
   10 I = I + 1
      IF ( I .LT. 3 ) GO TO 10
      PRINT '(I3)', I
      END
