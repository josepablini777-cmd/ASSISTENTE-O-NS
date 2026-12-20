# Junta las transiciones de gl-transitions (MIT) en editor/lib/gl-transitions.json.
# Uso: perl transiciones.pl <carpeta transitions> <transiciones_nombres.txt> <salida.json>
# Los nombres en español están en el .txt («-» = no se usa: otra licencia o necesita una imagen aparte).
use strict; my ($d, $n, $o) = @ARGV; local $/; open F, '<', $n or die; my $t = <F>; close F; my %n; for (split /[;\n]/, $t) { s/\r//; $n{$1} = $2 if /^(\w+)=(.+)$/; }
my @cat = (['rayos', qr/flash|strobe/], ['glitch', qr/glitch|retro|scanline|tv|vhs|film|digital|code|pixel|game/], ['3d', qr/3d|flip|cube|perspective|page/], ['zoom', qr/zoom|lens/], ['mueve', qr/slide|push|spin|rotat|motion|bounce|roll|swirl|shake|whip|kinetic/],
  ['natural', qr/water|liquid|burn|fire|smoke|wind|organic|snow|ice|cloud|sand|wave|nature|flower|sky|weather|rain/], ['luz', qr/light|glow|optic|space|spark|neon|flare|celebrat/], ['formas', qr/circle|shape|iris|radial|star|heart|spiral|ring|geometr|triangle/],
  ['bloques', qr/grid|tile|square|block|mosaic|puzzle|stripe|panel|brick|hexag/], ['arte', qr/paper|paint|print|comic|poster|graphic|ink|art|draw|craft|halftone/], ['suave', qr/fade|blend|dissolve|blur|color/]);
# las que la prueba ha medido que destellan (PruebaEditorNuevo, «destellan:»)
my @destellan = qw(BlockSlide Clapperboard CoinSettle Deinterleave FullHouse GlitchFlicker HorizontalHold Knead LightningFlash LissajousTiles Photocopy SlotReels SnowballFight StripDatamoshGlitch TangentMotionBlur TileConveyor TripleMatch Tumble TvRoll Undulate Unstack WaterfallWipe Whirl XorWipe);
my @r; my $sin = 0;
for my $f (sort { lc $a cmp lc $b } glob "$d/*.glsl") {
  my ($id) = $f =~ m{([^/\\]+)\.glsl$}; open F, '<', $f or die; my $s = <F>; close F; $s =~ s/\r//g; my $es = $n{$id}; if (!$es) { print "SIN NOMBRE $id\n"; $sin++; next } next if $es eq '-';
  die "licencia rara en $id" unless $s =~ /license\W+mit/i || $id !~ /InvertedPageCurl|StereoViewer/; my ($tags) = $s =~ m{^//\s*Tags:\s*(.*)$}mi; $tags = lc($tags // ''); my ($p) = $s =~ m{^//\s*Preview:\s*([\d.]+)}mi; my ($au) = $s =~ m{^//\s*Author:\s*(.*)$}mi;
  next if $id eq 'CylinderRoll';   # empieza y acaba de golpe
  my @c = map { $_->[0] } grep { $tags =~ $_->[1] } @cat; @c = ('otras') unless @c;
  unshift @c, 'rayos' if !grep({ $_ eq 'rayos' } @c) && grep { $_ eq $id } @destellan;
  # los valores de serie vienen en el comentario: se vuelven constantes
  $s =~ s{^[ \t]*uniform\s+(\w+)\s+(\w+)\s*(?:/\*|;[ \t]*//)\s*=\s*([^;\n*]+?)\s*(?:\*/\s*;|;.*)?$}{my($t,$v,$x)=($1,$2,$3); $x =~ s/^\s*//; if($t eq 'float'){ $x =~ s{\s*//.*}{}; $x .= '.0' if $x =~ /^-?\d+$/ } "const $t $v = $x;"}gme;
  if ($s =~ /^\s*uniform\s+\w+\s+(\w+)/m) { print "uniform sin valor en $id: $1\n" }
  $s =~ s{^//\s*(Description|Tags|Preview):.*\n}{}gmi; $s =~ s{^\s*//\s*\@.*\n}{}gm; my $q = sub { my $x = shift; $x =~ s/([\\"])/\\$1/g; $x =~ s/\n/\\n/g; $x =~ s/\t/ /g; "\"$x\"" };
  push @r, '{"id":"' . $id . '","n":' . $q->($es) . ',"c":["' . join('","', @c) . '"],"p":' . ($p || 0.5) . ',"s":' . $q->($s) . '}';
}
open F, '>', $o or die; binmode F; print F "[\n" . join(",\n", @r) . "\n]\n"; close F; print scalar(@r), " transiciones, $sin sin nombre\n";
