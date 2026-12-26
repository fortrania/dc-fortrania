C> feature: A comma between the control list and the list, `WRITE (6, 100), A, B`
C> standard: Extensions to FORTRAN 77 in wide use
C> area: Input and output
C> status: done
C> order: 555
      PROGRAM MAIN
      INTEGER I
      I = 7
      WRITE ( *, 100 ), I, I + 1
  100 FORMAT ( 2I4 )
      END
