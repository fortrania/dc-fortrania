      PROGRAM MAIN
      REAL*8 D
      INTEGER*4 I
      COMPLEX*16 Z
      LOGICAL*4 L
      D = 1.0D0 / 3.0D0
      I = 3
      Z = ( 1.0D0, 2.0D0 )
      L = .TRUE.
      PRINT '(F9.6,I3,2F5.1,L2)', D, I, Z, L
      END
