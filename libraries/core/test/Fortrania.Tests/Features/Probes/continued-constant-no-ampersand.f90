!> feature: A character constant cut in two with no ampersand where it goes on
!> standard: Extensions to Fortran 90 in wide use
!> area: Source form
!> status: done
!> order: 1472
program main
  print '(a, &
    i4)', 'n =', 12
end program main
