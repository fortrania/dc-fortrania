      PROGRAM MAIN
      CHARACTER*6 PAD
      PRINT '(3A)', '[', PAD ( 'ab' ), ']'
      END
      CHARACTER*6 FUNCTION PAD ( S )
      CHARACTER*(*) S
      PAD = S // '..'
      END
