C> feature: Logical `IF`, and block `IF` with `ELSE IF` and `ELSE`
C> standard: FORTRAN 77
C> area: Control
C> status: done
C> order: 270
      PROGRAM MAIN
      INTEGER I
      I = 5
      IF ( I .GT. 9 ) THEN
         PRINT '(A)', 'large'
      ELSE IF ( I .GT. 3 ) THEN
         PRINT '(A)', 'middle'
      ELSE
         PRINT '(A)', 'small'
      END IF
      IF ( I .EQ. 5 ) PRINT '(A)', 'five'
      END
