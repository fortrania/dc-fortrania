#!/usr/bin/perl
# Sets what a translation wrote against a reference that does not write the
# same twice: a program that draws random numbers from a seed nobody put, or
# prints how long it took. A line the reference wrote the same in two runs
# is one the translation has to write so too; a line it did not is one whose
# numbers are not to be compared, and the translation's has to be of the
# same shape, the same words with numbers in the same places. A number is
# taken with the blanks after it: one written with an exponent fills the
# four columns that one written without leaves blank.
#
# Usage: compare.pl [--times] <the reference's first run> <its second> <the translation's>
# With --times, for a test tagged as printing what it measured, a line the
# reference repeated is taken by its shape too: a time may come out the same
# twice and still be another the third time.
# Prints a stage and what was found, with a tab between:
#   alike     every repeated line the same, every other of the same shape
#   differs   a line that is not, or another number of lines
#   unstable  the reference's two runs are not of the same number of lines,
#             so that nothing can be set against them
use strict; use warnings;
sub lines { open my $h, '<', $_[0] or die "$_[0]: $!"; my @l = <$h>; close $h; s/\r?\n\z// for @l; @l }
my $times = @ARGV && $ARGV[0] eq '--times' ? shift @ARGV : '';
my @first = lines($ARGV[0]); my @second = lines($ARGV[1]); my @ours = lines($ARGV[2]);
if (@first != @second) { printf "unstable\tthe reference wrote %d lines and then %d\n", scalar @first, scalar @second; exit; }
if (@ours != @first) { printf "differs\t%d lines where the reference writes %d\n", scalar @ours, scalar @first; exit; }
sub shape { my $s = shift; $s =~ s/(?:[-+]?(?:\d+\.?\d*|\.\d+)(?:[EeDd][-+]?\d+)?|\*+|NaN|Infinity)[ \t]*/#/g; $s =~ s/\s+/ /g; $s =~ s/ $//; $s }
my ($repeated, $varying, $wrong, $where) = (0, 0, 0, '');
for my $i (0 .. $#first) {
  my $ok;
  if ($first[$i] eq $second[$i]) { $repeated++; $ok = $ours[$i] eq $first[$i] || ($times && shape($ours[$i]) eq shape($first[$i])); }
  else { $varying++; $ok = shape($ours[$i]) eq shape($first[$i]) || shape($ours[$i]) eq shape($second[$i]); }
  next if $ok;
  $where ||= sprintf 'line %d: <%s|>%s', $i + 1, $first[$i], $ours[$i];
  $wrong++;
}
if ($wrong) { print "differs\t$wrong lines; $where\n"; }
else { print "alike\t$repeated lines the reference repeats, $varying it does not\n"; }
