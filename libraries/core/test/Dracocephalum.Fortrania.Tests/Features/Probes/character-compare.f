      PROGRAM MAIN
      CHARACTER*4 A, B
      A = 'abc'
      B = 'abd'
      PRINT '(3L2,2I4,A2)', A .LT. B, LGE ( A, B ), LLT ( A, B ),
     .   INDEX ( 'hello', 'll' ), ICHAR ( 'A' ), CHAR ( 66 )
      END
