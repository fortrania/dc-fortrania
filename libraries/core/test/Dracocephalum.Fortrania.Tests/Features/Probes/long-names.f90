!> feature: Names of up to 31 characters, with underscores, in either case
!> standard: Fortran 90
!> area: Source form
!> status: done
!> order: 570
program main
  integer :: a_rather_long_variable_name_31c
  a_rather_long_variable_name_31c = 7
  print '(i3)', A_Rather_Long_Variable_Name_31C
end program main
