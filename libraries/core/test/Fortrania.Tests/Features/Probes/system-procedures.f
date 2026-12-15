C> feature: The procedures compilers add: `EXIT`, `IARGC`, `GETARG`, `GETENV`, `FLUSH`, `SYSTEM`
C> standard: Extensions to FORTRAN 77 in wide use
C> area: Procedures
C> status: done
C> order: 550
C> note: The context supplies them.
C> variances: system-runs-nothing-unasked, command-line-of-the-context
      PROGRAM MAIN
      CHARACTER*8 V
      INTEGER N
      N = IARGC ( )
      CALL GETENV ( 'NO_SUCH_VARIABLE_HERE', V )
      CALL FLUSH ( 6 )
      PRINT '(3A)', '[', V, ']'
      CALL EXIT ( 0 )
      END
