!> feature: `SELECT CASE` on an integer, with lists, ranges and `CASE DEFAULT`
!> standard: Fortran 90
!> area: Control
!> status: done
!> order: 750
program main
  integer :: i
  do i = 1, 12, 5
    select case (i)
    case (1, 3)
      print '(a)', 'one or three'
    case (5:9)
      print '(a)', 'five to nine'
    case default
      print '(a)', 'other'
    end select
  end do
end program main
