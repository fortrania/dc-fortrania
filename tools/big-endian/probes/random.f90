! The first reals after a seed is put, as bits: whether the compiler's
! library takes a seed's integers into its generator the same way on a
! machine of either order.
program random_probe
  implicit none
  integer :: count, i
  integer, allocatable :: seed(:)
  real :: harvest(5)

  call random_seed(size=count)
  allocate (seed(count))
  seed = [(i * 12345 - 7, i = 1, count)]
  call random_seed(put=seed)
  call random_number(harvest)
  print '(a,1x,i0)', 'random seed size', count
  print '(a,5(1x,z8.8))', 'random reals', (transfer(harvest(i), 0), i = 1, 5)
end program random_probe
