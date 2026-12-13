!> feature: Kinds: `REAL(KIND=k)`, `SELECTED_REAL_KIND`, `SELECTED_INT_KIND`, `KIND`, and constants as `1.0_wp`
!> standard: Fortran 90
!> area: Declarations
!> status: done
!> order: 640
program main
  integer, parameter :: wp = selected_real_kind(12), ik = selected_int_kind(9)
  real(kind=wp) :: x
  integer(ik) :: i
  x = 1.0_wp / 3.0_wp
  i = 5_ik
  print '(f18.15,2i3)', x, i, kind(x)
end program main
