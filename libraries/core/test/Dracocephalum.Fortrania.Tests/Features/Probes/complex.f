      PROGRAM MAIN
      COMPLEX C, D
      C = ( 1.0, 2.0 )
      D = C * CONJG ( C ) + CMPLX ( 0.5, -1.0 )
      PRINT '(4F7.2,F7.3)', C, D, CABS ( C )
      END
