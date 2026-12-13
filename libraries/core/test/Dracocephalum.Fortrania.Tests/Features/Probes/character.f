C> feature: `CHARACTER` of a fixed length, with concatenation and substrings
C> standard: FORTRAN 77
C> area: Types
C> status: done
C> order: 110
      PROGRAM MAIN
      CHARACTER*8 NAME
      CHARACTER*3 TAG
      TAG = 'abc'
      NAME = TAG // 'de'
      NAME ( 7 : 8 ) = 'yz'
      PRINT '(3A,I3)', '[', NAME, ']', LEN ( NAME )
      PRINT '(A)', NAME ( 2 : 4 )
      END
