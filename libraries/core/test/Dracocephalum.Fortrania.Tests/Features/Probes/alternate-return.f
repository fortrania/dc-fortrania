C> feature: Alternate `RETURN`, to a label the caller passes
C> standard: FORTRAN 77
C> area: Procedures
C> status: done
C> order: 350
      PROGRAM MAIN
      CALL CHECK ( -1, *10 )
      PRINT '(A)', 'plain'
      GO TO 20
   10 PRINT '(A)', 'alternate'
   20 CONTINUE
      END
      SUBROUTINE CHECK ( K, * )
      INTEGER K
      IF ( K .LT. 0 ) RETURN 1
      END
