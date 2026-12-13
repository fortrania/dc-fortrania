C> feature: Sequential files, formatted and unformatted, with `OPEN`, `CLOSE`, `REWIND`, `BACKSPACE` and `ENDFILE`
C> standard: FORTRAN 77
C> area: Input and output
C> status: done
C> order: 450
C> variances: io-unit-not-connected, io-write-to-read-only, io-lone-carriage-return, io-record-two-gigabytes, io-backspace-bad-count, io-record-cut-short
      PROGRAM MAIN
      INTEGER I, J
      OPEN ( 11, STATUS = 'SCRATCH', FORM = 'UNFORMATTED' )
      WRITE ( 11 ) 5, 6
      WRITE ( 11 ) 7, 8
      ENDFILE ( 11 )
      REWIND ( 11 )
      READ ( 11 ) I, J
      READ ( 11 ) I, J
      BACKSPACE ( 11 )
      READ ( 11 ) I
      CLOSE ( 11 )
      PRINT '(2I3)', I, J
      END
