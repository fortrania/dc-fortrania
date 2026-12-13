C> feature: Character comparison, with `LGE`, `LGT`, `LLE`, `LLT`, `INDEX`, `ICHAR` and `CHAR`
C> standard: FORTRAN 77
C> area: Types
C> status: done
C> order: 120
      PROGRAM MAIN
      CHARACTER*4 A, B
      A = 'abc'
      B = 'abd'
      PRINT '(3L2,2I4,A2)', A .LT. B, LGE ( A, B ), LLT ( A, B ),
     .   INDEX ( 'hello', 'll' ), ICHAR ( 'A' ), CHAR ( 66 )
      END
