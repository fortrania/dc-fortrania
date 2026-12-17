C> feature: `LOGICAL`, with `.AND.`, `.OR.`, `.NOT.`, `.EQV.` and `.NEQV.`
C> standard: FORTRAN 77
C> area: Types
C> status: done
C> order: 100
C> variances: logical-operand-not-evaluated
      PROGRAM MAIN
      LOGICAL A, B
      A = .TRUE.
      B = .NOT. A .OR. ( 2 .GT. 1 .AND. A )
      PRINT '(4L2)', A, B, A .EQV. B, A .NEQV. B
      END
