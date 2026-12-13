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
