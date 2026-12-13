program main
  integer :: i
  i = 2
  block
    integer :: j
    j = i * 3
    print '(i3)', j
  end block
end program main
