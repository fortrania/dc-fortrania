      PROGRAM MAIN
      LOGICAL A, B
      A = .TRUE.
      B = .NOT. A .OR. ( 2 .GT. 1 .AND. A )
      PRINT '(4L2)', A, B, A .EQV. B, A .NEQV. B
      END
