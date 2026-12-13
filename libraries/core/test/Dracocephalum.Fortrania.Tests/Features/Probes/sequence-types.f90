program main
  type pair
    sequence
    integer :: a, b
  end type pair
  type(pair) :: p
  common /blk/ p
  p%a = 1
  p%b = 2
  print '(2i3)', p%a, p%b
end program main
