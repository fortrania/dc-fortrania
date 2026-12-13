C> feature: Sizes after a type, as `REAL*8`, `INTEGER*4`, `COMPLEX*16` and `LOGICAL*4`
C> standard: Extensions to FORTRAN 77 in wide use
C> area: Types
C> status: done
C> order: 520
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
