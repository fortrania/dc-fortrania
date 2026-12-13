C> feature: Hollerith text in a `FORMAT`, `nH`
C> standard: FORTRAN 77
C> area: Input and output
C> status: done
C> order: 490
      PROGRAM MAIN
      WRITE ( *, 10 )
   10 FORMAT ( 5HHELLO, 1X, 3HYOU )
      END
