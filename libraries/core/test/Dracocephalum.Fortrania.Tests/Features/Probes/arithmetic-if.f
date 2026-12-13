C> feature: Arithmetic `IF`
C> standard: FORTRAN 77
C> area: Control
C> status: done
C> order: 260
      PROGRAM MAIN
      INTEGER I
      I = -4
      IF ( I ) 10, 20, 30
   10 PRINT '(A)', 'below'
      GO TO 40
   20 PRINT '(A)', 'zero'
      GO TO 40
   30 PRINT '(A)', 'above'
   40 CONTINUE
      END
