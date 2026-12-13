C> feature: A function that gives text, and arguments of assumed length, `CHARACTER*(*)`
C> standard: FORTRAN 77
C> area: Procedures
C> status: done
C> order: 390
      PROGRAM MAIN
      CHARACTER*6 PAD
      PRINT '(3A)', '[', PAD ( 'ab' ), ']'
      END
      CHARACTER*6 FUNCTION PAD ( S )
      CHARACTER*(*) S
      PAD = S // '..'
      END
