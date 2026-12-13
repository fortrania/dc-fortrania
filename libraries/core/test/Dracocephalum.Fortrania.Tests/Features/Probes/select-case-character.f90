!> feature: `SELECT CASE` on a character value or a logical
!> standard: Fortran 90
!> area: Control
!> status: done
!> order: 760
program main
  character(len=3) :: w
  w = 'yes'
  select case (w)
  case ('no')
    print '(a)', 'n'
  case ('yes')
    print '(a)', 'y'
  end select
end program main
