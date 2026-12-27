#!/usr/bin/perl
# Does for sources what the linker does for the archives of a corpus, which hold
# one routine per object: takes the test program whole, then each unit of the
# libraries its script links that something taken names, the first library
# named winning a name two define. Writes linked.f90 (modules
# first, in the order they are used) and prb.f90, and prints the libraries
# it read.
# Usage: link.pl <corpus root> <test folder> <output folder>
use strict; use warnings;
my ($root, $name, $out) = @ARGV;

sub slurp { my ($f) = @_; open my $h, '<', $f or return undef; local $/; my $t = <$h>; $t =~ s/\r//g; $t }

# The libraries: the one the test is named for first, where the corpus has
# it, then those its script names, as an object file or by -l.
(my $own = $name) =~ s/_test$//;
my @libs = -d "$root/$own" && $own ne $name ? ($own) : ();
if (my $sh = slurp("$root/$name/$name.sh")) {
  push @libs, $1 while $sh =~ m{/lib/(\w+)\.o}g;
  while ($sh =~ m{\s-l(\w+)}g) { push @libs, $1 if -d "$root/$1"; }
}
my %seen; @libs = grep { !$seen{$_}++ } @libs;

my $TYPE = qr/(?:integer|real|double\s*precision|complex|logical|character)\b[^!]*?\s+/;
my $PROC = qr/^\s*(?:(?:recursive|pure|elemental)\s+)*(?:$TYPE)?(subroutine|function)\s+(\w+)/;
my $END = qr/^\s*end(?:\s+(?:subroutine|function|module|program|block\s*data)(?:\s+\w+)?)?\s*$/;

sub code { my $c = lc $_[0]; $c =~ s/!.*//; $c }

# Splits free-form source into units: what lies before a unit's first line
# (its comments) goes with it; a unit ends at the END that matches it, the
# procedures it contains and the interfaces it declares counted.
sub units {
  my ($text) = @_;
  my (@units, @pending, $cur, $depth);
  for my $line (split /\n/, $text) {
    my $code = code($line);
    if (!$cur) {
      push @pending, $line;
      my ($n, $k);
      if ($code =~ /^\s*module\s+(\w+)\s*$/ && $1 ne 'procedure') { ($n, $k) = ($1, 'module') }
      elsif ($code =~ /^\s*program\s+(\w+)/) { ($n, $k) = ("program $1", 'program') }
      elsif ($code =~ $PROC) { ($n, $k) = ($2, $1) }
      elsif ($code =~ /^\s*block\s*data\s*(\w*)/) { ($n, $k) = ("blockdata $1", 'blockdata') }
      if ($k) { $cur = { name => $n, kind => $k, lines => [@pending] }; @pending = (); $depth = 0; }
      next;
    }
    push @{$cur->{lines}}, $line;
    if ($code =~ $END) {
      if ($depth-- <= 0) { push @units, $cur; $cur = undef; }
    } elsif ($code =~ $PROC && $code !~ /^\s*module\s+procedure/) {
      $depth++;
    }
  }
  push @units, $cur if $cur;
  return @units;
}

sub words {
  my ($u) = @_; my %w;
  for my $line (@{$u->{lines}}) {
    my $code = code($line);
    $w{$1} = 1 while $code =~ /\b([a-z_]\w*)\b/g;
  }
  return keys %w;
}

# Every library unit by name, first library winning.
my (%defined, @read);
for my $lib (@libs) {
  my $text = slurp("$root/$lib/$lib.f90");
  if (!defined $text) { print STDERR "missing library $lib\n"; next; }
  push @read, $lib;
  for my $u (units($text)) {
    next if $u->{kind} eq 'program';
    $defined{lc $u->{name}} //= $u;
  }
}

# The test program whole, then what it reaches.
my $prb = slurp("$root/$name/$name.f90") // die "no test program\n";
my @todo = units($prb);
my %prbnames = map { (lc $_->{name}) => 1 } @todo;
my (%taken, @taken);
while (my $u = shift @todo) {
  for my $w (words($u)) {
    next if $taken{$w} || $prbnames{$w};
    my $d = $defined{$w} or next;
    $taken{$w} = 1; push @taken, $d; push @todo, $d;
  }
}

# Modules first, each after the modules it uses.
my %mod = map { (lc $_->{name}) => $_ } grep { $_->{kind} eq 'module' } @taken;
my (%placed, @ordered);
sub place {
  my ($m) = @_; return if $placed{lc $m->{name}}++;
  for my $w (words($m)) { place($mod{$w}) if $mod{$w} && $w ne lc $m->{name}; }
  push @ordered, $m;
}
place($_) for grep { $_->{kind} eq 'module' } @taken;
push @ordered, grep { $_->{kind} ne 'module' } @taken;

open my $o, '>', "$out/linked.f90" or die;
print $o join("\n", @{$_->{lines}}), "\n" for @ordered;
close $o;
open $o, '>', "$out/prb.f90" or die;
print $o $prb;
close $o;
print join(' ', @read), "\n";
