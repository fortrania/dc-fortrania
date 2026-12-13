      PROGRAM MAIN
      INTEGER L
      ASSIGN 20 TO L
      GO TO L, ( 10, 20 )
   10 PRINT '(A)', 'ten'
      GO TO 30
   20 PRINT '(A)', 'twenty'
   30 CONTINUE
      END
