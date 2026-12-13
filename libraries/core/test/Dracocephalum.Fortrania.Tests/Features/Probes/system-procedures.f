      PROGRAM MAIN
      CHARACTER*8 V
      INTEGER N
      N = IARGC ( )
      CALL GETENV ( 'NO_SUCH_VARIABLE_HERE', V )
      CALL FLUSH ( 6 )
      PRINT '(3A)', '[', V, ']'
      CALL EXIT ( 0 )
      END
