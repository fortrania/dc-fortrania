! The bytes of an unformatted record of one integer, 258, in the machine's
! own order and in each order CONVERT= names: the record's length before
! and after it, and the integer.
program unformatted
  implicit none

  call show('native')
  call show('little_endian')
  call show('big_endian')

contains

  subroutine show(convert)
    character(len=*), intent(in) :: convert
    integer(1) :: bytes(64)
    integer :: count, i

    if (convert == 'native') then
      open (10, file='record.bin', form='unformatted', access='sequential', status='replace')
    else
      open (10, file='record.bin', form='unformatted', access='sequential', status='replace', convert=convert)
    end if
    write (10) 258
    close (10)

    open (10, file='record.bin', form='unformatted', access='stream', status='old')
    inquire (unit=10, size=count)
    read (10) bytes(1:count)
    close (10, status='delete')
    print '(a,1x,a,*(1x,z2.2))', 'unformatted', convert, (bytes(i), i = 1, count)
  end subroutine show
end program unformatted
