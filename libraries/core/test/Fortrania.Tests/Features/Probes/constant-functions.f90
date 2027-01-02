!> feature: A function of the language in a constant expression, `SIN ( 0.5D0 )` in a `PARAMETER`
!> standard: Fortran 2003
!> area: Declarations
!> status: in part
!> order: 1552
!> note: Those that are rounded correctly, the sine and the cosine in both precisions among them; `SQRT`, `ABS`, `MAX`, `MIN`, `FLOOR`, `CEILING` and the conversions. Not yet the others.
program main
  double precision, parameter :: half = 0.5d0
  double precision, parameter :: s = sin ( half ), c = cos ( half )
  double precision, parameter :: r = sqrt ( 2.0d0 ) * max ( s, c )
  print '(z16.16,1x,z16.16,1x,z16.16)', s, c, r
end program main
