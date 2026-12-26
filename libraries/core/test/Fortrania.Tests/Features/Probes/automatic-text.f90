!> feature: Text of a local whose length is worked out as the call begins, `CHARACTER(LEN=LEN(S))`
!> standard: Fortran 90
!> area: Declarations
!> status: done
!> order: 655
program main
  call flip ( 'abc' )
end program main
subroutine flip ( s )
  character ( len = * ) s
  character ( len = len ( s ) ) t
  integer i
  do i = 1, len ( s )
    t(i:i) = s(len(s)+1-i:len(s)+1-i)
  end do
  print '(a,i3)', t, len ( t )
end subroutine flip
