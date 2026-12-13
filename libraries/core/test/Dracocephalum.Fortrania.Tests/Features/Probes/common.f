      PROGRAM MAIN
      INTEGER N
      REAL X ( 3 )
      COMMON N
      COMMON / VALS / X
      N = 3
      CALL FILL
      PRINT '(3F5.1)', X
      END
      SUBROUTINE FILL
      INTEGER N, I
      REAL X ( 3 )
      COMMON N
      COMMON / VALS / X
      DO 10 I = 1, N
         X ( I ) = I * 1.5
   10 CONTINUE
      END
