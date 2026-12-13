      PROGRAM MAIN
      DOUBLE COMPLEX Z
      Z = DCMPLX ( 1.0D0, 2.0D0 )
      Z = Z * DCONJG ( Z )
      PRINT '(3F6.1)', Z, DIMAG ( Z )
      END
