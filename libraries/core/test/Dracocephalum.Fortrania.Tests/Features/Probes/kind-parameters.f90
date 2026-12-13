program main
  integer, parameter :: wp = selected_real_kind(12), ik = selected_int_kind(9)
  real(kind=wp) :: x
  integer(ik) :: i
  x = 1.0_wp / 3.0_wp
  i = 5_ik
  print '(f18.15,2i3)', x, i, kind(x)
end program main
