program main
  interface
    subroutine set(k, n)
      integer, intent(in) :: k
      integer, intent(out) :: n
    end subroutine set
  end interface
  integer :: n
  call set(3, n)
  print '(i3)', n
end program main
subroutine set(k, n)
  integer, intent(in) :: k
  integer, intent(out) :: n
  n = k + 1
end subroutine set
