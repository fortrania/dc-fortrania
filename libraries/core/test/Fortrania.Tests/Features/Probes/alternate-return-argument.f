C> feature: A subroutine with alternate returns passed as an argument
C> standard: FORTRAN 77
C> area: Procedures
C> status: not yet
C> order: 360
      PROGRAM MAIN
      EXTERNAL CHECK
      CALL VIA ( CHECK )
      END
      SUBROUTINE VIA ( SUB )
      EXTERNAL SUB
      CALL SUB ( -1, *10 )
      PRINT '(A)', 'plain'
      RETURN
   10 PRINT '(A)', 'alternate'
      END
      SUBROUTINE CHECK ( K, * )
      INTEGER K
      IF ( K .LT. 0 ) RETURN 1
      END
