C> feature: `PAUSE`
C> standard: FORTRAN 77
C> area: Control
C> status: done
C> order: 310
C> note: Not run against the reference compiler, whose program waits at the keyboard.
C> variances: pause-asks-the-host
      PROGRAM MAIN
      PAUSE
      PRINT '(A)', 'on'
      END
