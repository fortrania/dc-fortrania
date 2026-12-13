      PROGRAM MAIN
      INTEGER A ( 5 ), B ( 2, 2 ), I, J
      CHARACTER*3 W ( 2 )
      DATA A / 1, 3 * 7, 9 /
      DATA ( ( B ( I, J ), J = 1, 2 ), I = 1, 2 ) / 1, 2, 3, 4 /
      DATA W / 'ab', 'cde' /
      PRINT '(9I2,1X,2A)', A, B, W
      END
