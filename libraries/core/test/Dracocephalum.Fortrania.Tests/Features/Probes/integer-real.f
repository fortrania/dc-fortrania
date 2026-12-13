C> feature: `INTEGER`, `REAL` and `DOUBLE PRECISION`, with arithmetic that mixes them
C> standard: FORTRAN 77
C> area: Types
C> status: done
C> order: 80
      PROGRAM MAIN
      INTEGER I
      REAL R
      DOUBLE PRECISION D
      I = 7
      R = I / 2 + 0.5
      D = R * 2.0D0 + I ** 2
      PRINT '(I3,F6.2,F8.3)', I, R, D
      END
