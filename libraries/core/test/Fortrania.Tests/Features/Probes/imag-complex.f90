!> feature: `IMAG`, the imaginary part, and `COMPLEX`, a complex value of the precision of its parts
!> standard: Extensions to FORTRAN 77 in wide use
!> area: Types
!> status: done
!> order: 545
program main
  double complex :: z
  z = complex ( 1.0d0, 2 )
  print '(3f6.2)', z, imag ( ( 3.0, 4.5 ) )
end program main
