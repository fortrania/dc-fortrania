!> feature: Free form: statements anywhere on a line, `&` to continue, `!` comments, `;` between statements
!> standard: Fortran 90
!> area: Source form
!> status: done
!> order: 560
!> variances: free-form-long-line, free-form-blank-in-a-word
program main
  integer :: i, j   ! a comment
  i = 1 + &
      2
  j = 3; i = i + j
  print '(2i3)', i, j
end program main
