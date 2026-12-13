      PROGRAM MAIN
      CHARACTER*8 NAME
      CHARACTER*3 TAG
      TAG = 'abc'
      NAME = TAG // 'de'
      NAME ( 7 : 8 ) = 'yz'
      PRINT '(3A,I3)', '[', NAME, ']', LEN ( NAME )
      PRINT '(A)', NAME ( 2 : 4 )
      END
