C> feature: `DOUBLE COMPLEX`, and its functions `DCMPLX`, `DCONJG`, `DIMAG`
C> standard: Extensions to FORTRAN 77 in wide use
C> area: Types
C> status: done
C> order: 540
      PROGRAM MAIN
      DOUBLE COMPLEX Z
      Z = DCMPLX ( 1.0D0, 2.0D0 )
      Z = Z * DCONJG ( Z )
      PRINT '(3F6.1)', Z, DIMAG ( Z )
      END
