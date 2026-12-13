C> feature: Computed `GO TO`
C> standard: FORTRAN 77
C> area: Control
C> status: done
C> order: 240
      PROGRAM MAIN
      INTEGER I
      I = 2
      GO TO ( 10, 20, 30 ), I
   10 PRINT '(A)', 'one'
      GO TO 40
   20 PRINT '(A)', 'two'
      GO TO 40
   30 PRINT '(A)', 'three'
   40 CONTINUE
      END
