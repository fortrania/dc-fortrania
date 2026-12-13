program main
  integer :: f
  f = 1
  call fact(5, f)
  print '(i5)', f
end program main
recursive subroutine fact(n, f)
  integer :: n, f
  if (n > 1) then
    f = f * n
    call fact(n - 1, f)
  end if
end subroutine fact
