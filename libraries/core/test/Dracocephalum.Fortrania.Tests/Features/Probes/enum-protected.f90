!> feature: `ENUM`, `PROTECTED`, `VOLATILE`, `IMPORT` and `ASYNCHRONOUS`
!> standard: Fortran 2003
!> area: Declarations
!> status: not yet
!> order: 1550
program main
  enum, bind(c)
    enumerator :: red = 1, green
  end enum
  print '(i3)', green
end program main
