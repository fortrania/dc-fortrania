! The shim of the suite matmul for whatever builds Fortran: it takes
! cases by lines, as the driver's ShimProtocol has them, and gives the
! time of the language's own MATMUL, or the values of one product where
! it is asked for those. A case is three sizes, rows, columns and
! products summed; or six, with how far apart the rows of each matrix
! lie in the array they are a section of, backwards where below zero,
! and how many rows more the first matrix's array has: MATMUL is then
! given the sections, as a program gives them. Every contender that is a Fortran
! compiler, a translator, or a compiler told to hand MATMUL to a library
! is this one file built its way; and so is every library of linear
! algebra, for which the product is taken from another folder: the
! product itself is three lines that are included, the language's from
! the folder matmul and a library's routine from the folder gemm.
!
! It is written in what Fortran 90 has and little more, so that it is
! built by all of them: no arguments of the command line, no stream
! files, no statement that empties the console's buffer. A contender
! whose console is buffered is told otherwise by its environment, in the
! suite's file.
program matmul_shim
  implicit none
  integer, parameter :: i8 = selected_int_kind(18)
  integer, parameter :: dp = kind(1.0d0)
  integer, parameter :: sp = kind(1.0)

  ! The generator's modulus, two to the 31st less one, and its
  ! multiplier: every product of the two is far inside 64 bits, so no
  ! language works it out otherwise.
  integer(i8), parameter :: modulus = 2147483647_i8
  integer(i8), parameter :: multiplier = 48271_i8

  ! How many batches of repetitions a case is timed in.
  integer, parameter :: batches = 5

  ! How many steps of the clock a batch is to take at the least. One
  ! compiler's clock steps by a tenth of a microsecond and another's by
  ! a millisecond: a batch of fewer steps is timed to within one of
  ! them and no nearer.
  integer(i8), parameter :: fewest_steps = 20

  character(len=512) :: line
  character(len=32) :: word, type_name, kind_name, generator
  integer :: number, count, status
  integer(i8) :: seed, minimum, sizes(6), step

  step = measure_step()
  write (*, '(a)') 'ready lehmer'
  do
    read (*, '(a)', iostat=status) line
    if (status /= 0) exit
    if (line(1:4) == 'quit') exit
    number = 0
    count = 0

    ! Read twice: for how many sizes there are, and then for them. Three
    ! sizes are a product of whole arrays: rows one apart, and no more
    ! of them than the matrix has.
    sizes = (/ 0_i8, 0_i8, 0_i8, 1_i8, 1_i8, 0_i8 /)
    read (line, *, iostat=status) word, number, type_name, kind_name, generator, seed, minimum, count
    if (status == 0 .and. (count == 3 .or. count == 6)) then
      read (line, *, iostat=status) word, number, type_name, kind_name, generator, seed, minimum, count, sizes(1:count)
    end if
    if (status /= 0 .or. (word /= 'case' .and. word /= 'values') .or. (count /= 3 .and. count /= 6)) then
      write (*, '(a,i0,a)') 'error ', number, ' the line is no case of three sizes or of six'
    else if (sizes(4) == 0 .or. sizes(5) == 0 .or. sizes(6) < 0) then
      write (*, '(a,i0,a)') 'error ', number, ' rows lie some way apart, and an array has no fewer than its section'
    else if (generator /= 'lehmer') then
      write (*, '(a,i0,a)') 'error ', number, ' the generator is not one this shim has'
    else if (kind_name /= 'uniform' .and. kind_name /= 'wide') then
      write (*, '(a,i0,a)') 'error ', number, ' the kind of data is not one this shim has'
    else if (type_name == 'double') then
      call run_double(number, word == 'values', kind_name, seed, minimum, int(sizes(1)), int(sizes(2)), int(sizes(3)), int(sizes(4:6)))
    else if (type_name == 'single') then
      call run_single(number, word == 'values', kind_name, seed, minimum, int(sizes(1)), int(sizes(2)), int(sizes(3)), int(sizes(4:6)))
    else
      write (*, '(a,i0,a)') 'error ', number, ' the type is not one this shim has'
    end if
  end do

contains

  ! The next value of the generator: 48,271 times the last, modulo two
  ! to the 31st less one.
  subroutine advance(state)
    integer(i8), intent(inout) :: state
    state = mod(multiplier * state, modulus)
  end subroutine advance

  ! The next value of a case's data, as a double whatever the case's
  ! type: between a half below zero and a half above, and for the kind
  ! "wide" times a power of two from the minus 20th to the 20th.
  function draw(state, kind_name) result(value)
    integer(i8), intent(inout) :: state
    character(len=*), intent(in) :: kind_name
    real(dp) :: value
    integer :: power
    call advance(state)
    value = real(state, dp) / 2147483647.0_dp - 0.5_dp
    if (kind_name == 'wide') then
      call advance(state)
      power = int(mod(state, 41_i8)) - 20
      value = value * 2.0_dp**power
    end if
  end function draw

  ! What a generator starts from: the seed brought inside its range.
  function start(seed) result(state)
    integer(i8), intent(in) :: seed
    integer(i8) :: state
    state = mod(abs(seed), modulus)
    if (state == 0) state = 1
  end function start

  ! A value's bits taken into two running checksums, the upper half and
  ! then the lower, each times a small number modulo the generator's
  ! modulus: no product leaves 64 bits.
  subroutine take(value, first, second)
    real(dp), intent(in) :: value
    integer(i8), intent(inout) :: first, second
    integer(i8) :: bits, upper, lower
    bits = transfer(value, bits)
    upper = iand(ishft(bits, -32), 4294967295_i8)
    lower = iand(bits, 4294967295_i8)
    first = mod(mod(first * 31_i8 + upper, modulus) * 31_i8 + lower, modulus)
    second = mod(mod(second * 127_i8 + upper, modulus) * 127_i8 + lower, modulus)
  end subroutine take

  ! How far the clock steps, in nanoseconds: it is read until it moves.
  function measure_step() result(nanoseconds)
    integer(i8) :: nanoseconds, first, next, rate
    call system_clock(first, rate)
    do
      call system_clock(next)
      if (next /= first) exit
    end do
    nanoseconds = max(elapsed(first, next, rate), 1_i8)
  end function measure_step

  ! How long the repetitions took, in nanoseconds, of the clock's counts.
  function elapsed(from, to, rate) result(nanoseconds)
    integer(i8), intent(in) :: from, to, rate
    integer(i8) :: nanoseconds
    nanoseconds = int(real(to - from, dp) * (1.0e9_dp / real(rate, dp)), i8)
  end function elapsed

  subroutine report(number, nanoseconds, repetitions, of_data, of_result)
    integer, intent(in) :: number
    integer(i8), intent(in) :: nanoseconds, repetitions, of_data(2), of_result(2)
    write (*, '(a,i0,1x,i0,1x,i0,1x,i0,a,i0,1x,i0,a,i0)') 'result ', number, max(nanoseconds, 1_i8), repetitions, &
      of_data(1), '.', of_data(2), of_result(1), '.', of_result(2)
  end subroutine report

  ! The values of a product, each on a line of its own: the bits of a
  ! double, sixteen digits of base sixteen, which nothing rounds.
  subroutine give(number, c, rows, columns)
    integer, intent(in) :: number, rows, columns
    real(dp), intent(in) :: c(rows, columns)
    integer(i8) :: bits
    integer :: i, j
    write (*, '(a,i0,1x,i0)') 'values ', number, rows * columns
    do j = 1, columns
      do i = 1, rows
        bits = transfer(c(i, j), bits)
        write (*, '(z16.16)') bits
      end do
    end do
  end subroutine give

  subroutine run_double(number, gives_values, kind_name, seed, minimum, rows, columns, shared, lie)
    integer, intent(in) :: number, rows, columns, shared, lie(3)
    logical, intent(in) :: gives_values
    character(len=*), intent(in) :: kind_name
    integer(i8), intent(in) :: seed, minimum
    real(dp), allocatable :: a(:, :), b(:, :), c(:, :)
    real(dp) :: sink
    integer(i8) :: state, from, to, rate, repetitions, turn, best, of_data(2), of_result(2)
    integer :: i, j, batch, lf, ll, ls, rf, rl, rs
    logical :: whole
    include 'product_declarations.inc'

    ! The arrays the matrices are sections of: the first with its rows
    ! so far apart and so many more, the second with its rows so far
    ! apart; and where each section starts and ends in its array,
    ! from its last row to its first where it is read backwards. What
    ! is of no section holds a value no product of the data comes near,
    ! so that anything that read it would show.
    ls = lie(1)
    rs = lie(2)
    whole = ls == 1 .and. rs == 1 .and. lie(3) == 0
    lf = 1
    if (ls < 0) lf = (rows - 1) * abs(ls) + 1
    ll = lf + (rows - 1) * ls
    rf = 1
    if (rs < 0) rf = (shared - 1) * abs(rs) + 1
    rl = rf + (shared - 1) * rs
    allocate (a(rows * abs(ls) + lie(3), shared), b(shared * abs(rs), columns), c(rows, columns))
    if (.not. whole) then
      a = 1.0e30
      b = 1.0e30
    end if
    state = start(seed)
    of_data = 0
    do j = 1, shared
      do i = 1, rows
        a(lf + (i - 1) * ls, j) = draw(state, kind_name)
        call take(a(lf + (i - 1) * ls, j), of_data(1), of_data(2))
      end do
    end do
    do j = 1, columns
      do i = 1, shared
        b(rf + (i - 1) * rs, j) = draw(state, kind_name)
        call take(b(rf + (i - 1) * rs, j), of_data(1), of_data(2))
      end do
    end do

    if (gives_values) then
      include 'product_double.inc'
      call give(number, real(c, dp), rows, columns)
      deallocate (a, b, c)
      return
    end if

    ! Twice as many repetitions each time, until a batch of them takes a
    ! fifth of what was asked and twenty steps of the clock; then four
    ! batches more, and the fastest of
    ! the five is what is given: a batch the system took time from is
    ! slower, never faster. An element of each product is read, so that
    ! none is a product nobody looks at.
    repetitions = 1
    sink = 0.0_dp
    do
      call system_clock(from, rate)
      do turn = 1, repetitions
        include 'product_double.inc'
        sink = sink + c(1, 1)
      end do
      call system_clock(to)
      best = elapsed(from, to, rate)
      if (best * batches >= minimum .and. best >= fewest_steps * step) exit
      repetitions = repetitions * 2
    end do
    do batch = 2, batches
      call system_clock(from, rate)
      do turn = 1, repetitions
        include 'product_double.inc'
        sink = sink + c(1, 1)
      end do
      call system_clock(to)
      best = min(best, elapsed(from, to, rate))
    end do

    of_result = 0
    do j = 1, columns
      do i = 1, rows
        call take(c(i, j), of_result(1), of_result(2))
      end do
    end do
    if (sink > huge(sink)) of_result = 0
    call report(number, best, repetitions, of_data, of_result)
    deallocate (a, b, c)
  end subroutine run_double

  subroutine run_single(number, gives_values, kind_name, seed, minimum, rows, columns, shared, lie)
    integer, intent(in) :: number, rows, columns, shared, lie(3)
    logical, intent(in) :: gives_values
    character(len=*), intent(in) :: kind_name
    integer(i8), intent(in) :: seed, minimum
    real(sp), allocatable :: a(:, :), b(:, :), c(:, :)
    real(sp) :: sink
    integer(i8) :: state, from, to, rate, repetitions, turn, best, of_data(2), of_result(2)
    integer :: i, j, batch, lf, ll, ls, rf, rl, rs
    logical :: whole
    include 'product_declarations.inc'

    ! The arrays the matrices are sections of: the first with its rows
    ! so far apart and so many more, the second with its rows so far
    ! apart; and where each section starts and ends in its array,
    ! from its last row to its first where it is read backwards. What
    ! is of no section holds a value no product of the data comes near,
    ! so that anything that read it would show.
    ls = lie(1)
    rs = lie(2)
    whole = ls == 1 .and. rs == 1 .and. lie(3) == 0
    lf = 1
    if (ls < 0) lf = (rows - 1) * abs(ls) + 1
    ll = lf + (rows - 1) * ls
    rf = 1
    if (rs < 0) rf = (shared - 1) * abs(rs) + 1
    rl = rf + (shared - 1) * rs
    allocate (a(rows * abs(ls) + lie(3), shared), b(shared * abs(rs), columns), c(rows, columns))
    if (.not. whole) then
      a = 1.0e30
      b = 1.0e30
    end if
    state = start(seed)
    of_data = 0
    do j = 1, shared
      do i = 1, rows
        a(lf + (i - 1) * ls, j) = real(draw(state, kind_name), sp)
        call take(real(a(lf + (i - 1) * ls, j), dp), of_data(1), of_data(2))
      end do
    end do
    do j = 1, columns
      do i = 1, shared
        b(rf + (i - 1) * rs, j) = real(draw(state, kind_name), sp)
        call take(real(b(rf + (i - 1) * rs, j), dp), of_data(1), of_data(2))
      end do
    end do

    if (gives_values) then
      include 'product_single.inc'
      call give(number, real(c, dp), rows, columns)
      deallocate (a, b, c)
      return
    end if

    repetitions = 1
    sink = 0.0_sp
    do
      call system_clock(from, rate)
      do turn = 1, repetitions
        include 'product_single.inc'
        sink = sink + c(1, 1)
      end do
      call system_clock(to)
      best = elapsed(from, to, rate)
      if (best * batches >= minimum .and. best >= fewest_steps * step) exit
      repetitions = repetitions * 2
    end do
    do batch = 2, batches
      call system_clock(from, rate)
      do turn = 1, repetitions
        include 'product_single.inc'
        sink = sink + c(1, 1)
      end do
      call system_clock(to)
      best = min(best, elapsed(from, to, rate))
    end do

    of_result = 0
    do j = 1, columns
      do i = 1, rows
        call take(real(c(i, j), dp), of_result(1), of_result(2))
      end do
    end do
    if (sink > huge(sink)) of_result = 0
    call report(number, best, repetitions, of_data, of_result)
    deallocate (a, b, c)
  end subroutine run_single

end program matmul_shim
