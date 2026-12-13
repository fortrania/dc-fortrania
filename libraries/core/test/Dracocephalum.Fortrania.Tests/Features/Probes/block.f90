!> feature: `BLOCK`, with declarations of its own
!> standard: Fortran 2008
!> area: Control
!> status: not yet
!> order: 1590
program main
  integer :: i
  i = 2
  block
    integer :: j
    j = i * 3
    print '(i3)', j
  end block
end program main
