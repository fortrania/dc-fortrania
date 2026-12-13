C> feature: The edit descriptors `I F E D G A L X T / : S P H` and groups that repeat
C> standard: FORTRAN 77
C> area: Input and output
C> status: done
C> order: 420
C> variances: io-g-near-a-limit, io-tl-past-last-character
      PROGRAM MAIN
      WRITE ( *, 10 ) 12, 3.5, 1.25E3, 2.5D-2, 7.5, 'ab', .TRUE.
      WRITE ( *, 20 ) 1, 2, 3
      WRITE ( *, 30 ) 4.5, 4.5
   10 FORMAT ( I4, F6.2, E11.3, D11.3, G10.3, 1X, A, L2 )
   20 FORMAT ( 3 ( I2, ',' ), T12, 3HEND, / 'next' : I3 )
   30 FORMAT ( SP, F6.2, SS, 2P, E11.3 )
      END
