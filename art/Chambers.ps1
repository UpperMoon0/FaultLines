# Native 16px tiles. Rebuild from the project root with pwsh -File art/Chambers.ps1
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
# Compile the same mask lookup used by the mod. No runtime pixel processing.
$lookup=Get-Content (Join-Path $PSScriptRoot '../ChamberFloor.cs') -Raw
Add-Type -TypeDefinition ($lookup + @"
public static class FloorArt {
 public static int Tile(int mask, int variant) =>
     FaultLines.ChamberFloor.Tile(mask, variant >= 4, variant % 4);
 public const int Rows = FaultLines.ChamberFloor.AtlasRows;

 // Integrate a smooth light footprint over neighboring rock. When a wall
 // ends, its contribution rolls off on BOTH sides of the shared tile edge.
 // Each straight wall contributes half the footprint at contact.
 static double Tail(double distance, double radius) {
    double t=System.Math.Min(1,distance/radius);
    return .5*(1-t)*(1-t)*(1+2*t);
 }
 public static double Shade(int mask, double x, double y, bool outer) {
    double l=Tail(x,outer?14:8), r=Tail(16-x,outer?14:8);
    double n=Tail(y,outer?12:10), s=Tail(16-y,outer?16:7);
    double middleX=1-l-r, middleY=1-n-s;
    double area=0;
    if((mask&1)!=0) area+=l*middleY;
    if((mask&2)!=0) area+=r*middleY;
    if((mask&4)!=0) area+=n*middleX;
    if((mask&8)!=0) area+=s*middleX;
    if((mask&16)!=0) area+=l*n;
    if((mask&32)!=0) area+=r*n;
    if((mask&64)!=0) area+=l*s;
    if((mask&128)!=0) area+=r*s;
    if(!outer) return System.Math.Min(1,area*2);
    // Keep the first few pixels bright. Roll off both the rock and any
    // mineral outcrops before the footprint can reach a second tile.
    double t=System.Math.Min(1,area*4.8);
    return t*t*(3-2*t);
 }

 // Verify the continuous field before sampling at native pixel centers.
 public static void VerifySeams() {
    for(int i=0;i<256;i++)
    for(int j=0;j<256;j++) {
        bool across=(i&2)==0 && (j&1)==0 && (i&4)==((j&16)>>2) && (i&8)==((j&64)>>3)
                    && ((i&32)>>3)==(j&4) && ((i&128)>>4)==(j&8);
        bool down=(i&8)==0 && (j&4)==0 && (i&3)==((j&48)>>4)
                    && ((i&192)>>6)==(j&3);
        if(!across && !down) continue;
        for(int k=0;k<=16;k++) {
            foreach(bool outer in new[]{false,true})
            if((across && System.Math.Abs(Shade(i,16,k,outer)-Shade(j,0,k,outer))>1e-8)
             ||(down && System.Math.Abs(Shade(i,k,16,outer)-Shade(j,k,0,outer))>1e-8))
                throw new System.Exception("Shadow seam between masks "+i+" and "+j);
        }
    }
 }
}
"@)
[FloorArt]::VerifySeams()
$routes='Metallic','Crystalline','Volcanic','Ancient'
# void, rock ramp, ground ramp, signature mineral ramp
# Basalt and lanterns share a ramp. Vary the mineral and reflected floor light.
$basalt='08071a 101027 161c36 202f4d 2c4767 436786 78a3b5'
$ramps=@(
"$basalt 102034 193445 203f4d 294b59 416478 82363c cd6440 ffad63 fff0b8",
"$basalt 101e35 193348 203e55 294c61 41677e 573b94 9364db d6a4ff f9efff",
"$basalt 121e34 203246 273d4d 304958 486375 741635 d72142 ff503c ffd17c",
"$basalt 0e2032 143647 1a424c 264f55 3a6b6c 365333 628e35 acce46 e1f991"
)
$glow=@('105562 279999 57f5e2 e5ffff'.Split(' ')|ForEach-Object {[Drawing.ColorTranslator]::FromHtml('#'+$_)})
function Paint-Glow($x,$y,$pattern){
 $palette=$palette[0..11]+$glow
 Paint-Pattern $x $y $pattern
}
function Paint-Pattern([int]$x,[int]$y,[string]$pattern){
 foreach($row in $pattern.Split('/')){
  for($u=0;$u -lt $row.Length;$u++){
   if($row[$u] -ne '.'){
    $atlas.SetPixel($x+$u,$y,$palette[[Convert]::ToInt32([string]$row[$u],16)])
   }
  }
  $y++
 }
}
function Save-Sheet($image,$name){
 $image.Save((Join-Path $PSScriptRoot "../assets/$name.png"),[Drawing.Imaging.ImageFormat]::Png)
 $image.Dispose()
}
# The geode grows across the shaft, with a tall prism on the left and
# smaller broken points on the near rim. The lower treads recede into shadow.
function Draw-Geode([int]$frame) {
 $palette=@('08071a 101027 161c36 202f4d 2c4767 436786 78a3b5 283858 42567c 687da3 a8cad9 40326e 573b94 9364db d6a4ff f9efff'.Split(' ')|ForEach-Object {[Drawing.ColorTranslator]::FromHtml('#'+$_)})
 $stone=@(
 '.....1...1..............',
 '....1f1.1e1......11.....',
 '..1.1fe11d1111111ed1....',
 '..e11ed1cd6598a5edd11...',
 '.1fe1ed1bc777388cb1a51..',
 '.1ed1dc874322222312481..',
 '.1dcdc83100000000017311.',
 '1a1cc8310000000000018d1.',
 '184b7310000000000001de1.',
 '15423100000000000001ec1.',
 '13487100000000000001c841',
 '1a8731000000000000017941',
 '158321000000000000012381',
 '134271000000000000017451',
 '1288410000000000000188e1',
 '.15432100000000000173de1',
 '.1487210000000000018dcd1',
 '.173842100000000018cbb1.',
 '..14a843111000011895431.',
 '..13475998577785954321..',
 '...122438a998a9543721...',
 '.....112347543322111....',
 '.......1112221111.......',
 '..........111...........'
 )
 foreach($row in $stone){if($row.Length -ne 24){throw $row}}
 Paint-Pattern 0 0 ($stone -join '/')
 Paint-Pattern 6 5 '1aa11....1a91/1f9eeeeea9a81/1a9899a988871/1972222222871/1871000001871/18aaaa9999871/1788877877771/.17100000171./.17888888771./.12777777721./..120000021../..177777771../...1222221...'
 Paint-Pattern 2 12 '..1..../.1e1.../1efd1../.1dc1../.1bc1.1/..1811e/...1bdc/....1b1'
 Paint-Pattern 14 14 '.....11../....1ef1./..1.1ed1./.1d1edc1./1eedcbb1./.1dcbb1../..1b31...'
 Paint-Pattern 8 19 '...e..../..ad9..8/.879874./..2312..'
 if($frame -eq 1){
  Paint-Pattern 3 8 '111111111111111111/1a65998111189556a1/1934431aeea1344391/1443329effe9233441/1332218edce8122331/1222218d11d8122221/1111119d11d9111111/......18cc81....../.......1771.......'
 }
}
# Different crowns and rail profiles identify a passage even with the gate shut.
$ladder=[Drawing.Bitmap]::new(96,48)
# Paired wall ornaments, cut mineral faces, and distinct profiles for the four shafts.
$motifs=@(
'.........cc/.......cded/......cfec./...ccddc.../..dedcc..../.cfc..cd.../cdc.....c../cc.........',
'.....1...../....1f1..../...1fee1.../..11eed1.1./.1e1edd11e1/1fe1edd1ed1/1ed1dd1edc1/.1dddc1dc1./..1ccc1c1../...11111...',
'...cc...../....dc..../....edc.../..c.dd..../..dcce..../...dedc.../....cdc.../.....edc../......dc../.......c..',
'..1111111../.165555541./.154333341./.153eed341./.153d1d341./.153ddd341./.1533c3341./.144333341./..1222221..'
)
$crests=@(
'..11111111111111../.1eeeeeeeeeeeeee1./1fdccddddddddccdf1/1dc11c444444c11cd1/1cc11c222222c11cc1/.11..11111111..11.',
'......1...1......./...1.1e1.1f1..1.../..1e11d11fee11e1../.1fe1ed1feed1ef1../.1ed1dd1eedd1ed1../..1dccddddcccd1.../..11ccccccccc11...',
'..11..........11../.1641..1111..1461./.1541114ee4111451./.14354ceffec45341./..12433deed33421../...1111cccc1111...',
'.......1111......./..11111deed11111../.1eeeedfddfdeeee1./.1d55cdeddedc55d1./.1c43cceffec c34c1./..11111cddc11111..'.Replace(' ','')
)
function Fill-Box($x,$y,$w,$h,$tone){
 for($j=0;$j -lt $h;$j++){for($k=0;$k -lt $w;$k++){$atlas.SetPixel($x+$k,$y+$j,$palette[$tone])}}
}
function Draw-Lamp($x,$y){
 Paint-Glow $x $y '..111../.15541./.12221./1ddded1/1cefed1/1ceffd1/1cefed1/1cdeec1/.14331./..111..'
}
function Draw-Post($x,$y,$height){
 for($a=0;$a -lt $height;$a++){
  $line=if($a -in 0,1,($height-2)){'155441'}elseif($a%9 -eq 2){'1e54d1'}elseif($a%9 -eq 3){'122221'}elseif($theme -eq 3){'165341'}else{'1dc4c1'}
  Paint-Pattern $x ($y+$a) $line
 }
}
for($theme=0;$theme -lt 4;$theme++){
 $rng=[Random]::new(1783+$theme)
 $palette=@($ramps[$theme].Split(' ')|ForEach-Object {[Drawing.ColorTranslator]::FromHtml('#'+$_)})
 $atlas=[Drawing.Bitmap]::new(512,(16*[FloorArt]::Rows))
 # Broken pavers and loose grain.
 for($i=0;$i -lt 128;$i++){
  $ox=$i%32*16;$oy=($i -shr 5)*16

  Fill-Box $ox $oy 16 16 9
  for($a=0;$a -lt 8;$a++){
   Paint-Pattern ($ox+$rng.Next(13)) ($oy+$rng.Next(14)) @('88./.a.','8../...','.88/..8','88a/...')[$rng.Next(4)]
  }
  if($i%4 -eq 2){
   Paint-Pattern ($ox+$rng.Next(7)) ($oy+$rng.Next(11)) '..aaa..a/.aa98..8/.9888.../..88....'
  }
  if($i -ge 64 -and $theme -eq 3){
   for($a=0;$a -lt 3;$a++){
    if($rng.Next(6) -eq 0){continue}
    $xx=$ox+$rng.Next(8)
    Paint-Pattern $xx ($oy+1+5*$a) @('.aaaaaa./a9999998/89999888/.88888..','.aaa..../a99a..a./.888..8./........','..aaaa../.a999988/8999988./.8888...','a....aa./8...a988/....888./........','...aa.../..a98.../..88..a./......8.')[$rng.Next(5)]
   }
  }elseif($i -ge 64){
   Paint-Pattern ($ox+2) ($oy+5) @('...aa.../..ab98../.88778..','.....aab../.aa..878../.878......','..a...../.a988.../.8888...','..aa...a/..888..8')[$i%4]
  }elseif($i%4 -eq 0){
   Paint-Pattern ($ox+2) ($oy+6) @('..aa....a./.a988..88./.888......','8.....aa../.88...8.../...888..../.....88...','....aa..../.a..88..a./.88.....8.','...a....../..a88..a../..88...88.')[$theme]
  }
 }
 # Build continuous, bevelled rock clusters at all eight edges of a floor cut.
 # Stagger flat caps, irregular tall columns and small shale ledges.
 $faces=@(
 '2233211111222221/3332123333444321/4321344444445543/5214455444555554/3135666555544446/2133433443223233/1123422332112321/1123321322112221/4323321321211121/5532321221111123/3442221121112344/2321111111234555/1211123444554322/1112355444432212/1123433222111111/1111111111111111',
 '1122221111233322/1344443213445544/3555555434555655/6544456644323443/3322334433212332/3211233322112221/2211233211111112/1122122112333444/3444332134445555/4555543355655443/3334566624322322/2212334323321212/1112233222321111/1112122211211111/1111112111111111/1111111111111111',
 '3333211122222112/4444432134443213/5555544345555445/4323555656445654/3223334433223422/2112133322112312/1121112221112211/3321111211112111/5443321112221111/4555543244443111/3234455555444334/2132323346555554/1122312232333432/1112111121122312/1111111111112111/1111111111111111'
 )
 foreach($face in $faces){
  if($face.Split('/').Length -ne 16 -or ($face.Split('/')|Where-Object {$_.Length -ne 16})){throw "Invalid cliff tile $face"}
 }
 for($i=128;$i -lt 910;$i++){
  $ox=$i%32*16;$oy=($i -shr 5)*16
  $mask=if($i -ge 900){8}elseif($i -ge 896){0}else{[int][math]::Floor(($i-128)/3)}
  Fill-Box $ox $oy 16 16 0
  if($mask -eq 0 -and $i -lt 896){continue}
  $variant=$i%3
  $face=$faces[$variant]
  if(($mask -band 3) -and !($mask -band 12)){
   # Turn strata around the side of a chamber, avoiding repeated horizontal bands.
   $cols=$face.Split('/')
   $face=(0..15|ForEach-Object {
    $col=if($mask -band 1){15-$_}else{$_}
    -join $cols.ForEach({$_[$col]})
   }) -join '/'
  }
  Paint-Pattern $ox $oy $face
  if($i -ge 128 -and $i -lt 896 -and ($mask -band 8)){
   if($variant -eq 2 -and $mask -in 72,136,200){
    Paint-Glow ($ox+4) ($oy+8) '...de...../..def...d./...c...eed/.dd...ccd./.ec....c..'
   }
   # Small inclusions on the cliff face, kept clear of the walkable edge.
   if($variant -eq 1){
    $vein=@(
     '........cc/......cdec/...ccdec../..deddc.../.cddc...../cc........',
     '.....1..../....1e1.../..1.1fd1.1/.1e11ed11e/.1dd1dc1dc/..1ccccc1.',
     '..c......./...dc...../....edc.../...cdec.../..cd..dc../.dc....ed./.c......c.',
     '..dded...d/.dedddeddd/ccddcdccd./.cd..d..c./.cc..c..../..c.......'
    )[$theme]
    Paint-Pattern ($ox+3) ($oy+5) $vein
   }
  }
  if($i -ge 900){
   switch($i){
    900 {Paint-Pattern ($ox+2) ($oy+3) $motifs[$theme]}
    901 {Paint-Glow ($ox+2) ($oy+5) '...ee......./..dfed...ed./..ccc..deffd/.d.c...ccdc./efdc.ed..c../cc..cfd.....'}
    902 {
     if($theme -eq 3){Paint-Pattern ($ox+3) ($oy+4) '..4555554../.543333345./54345554345/43453235434/33432323433/23453235432/23445554432/12333333321/12121212121'}
     else{Paint-Glow ($ox+5) ($oy+8) '..d..../.ded..d/..c..ef/.....cc'}
    }
    903 {Paint-Pattern ($ox+1) ($oy+6) $motifs[$theme]}
   }
  }
 }

 # Round the two sides of a bend together. Coordinates are mirrored from
 # each corner. A tapered lip leaves the central walking/collision area intact.
 $profile=@(11,8,6,5,4,3,2,2,1,1,1)
 for($i=0;$i -lt 896;$i++){
  $ground=$i -lt 128
  $edges=if($ground){($i -shr 2)%16}else{[int][math]::Floor(($i-128)/3)}
  if(!($edges -band 3) -or !($edges -band 12)){continue}
  $ox=$i%32*16;$oy=($i -shr 5)*16
  foreach($corner in 5,6,9,10){
   if(($edges -band $corner) -ne $corner){continue}
   for($v=0;$v -lt $profile.Length;$v++){
    $y=if($corner -band 4){$v}else{15-$v}
    $reach=$profile[$v]
    if($i%3 -eq 1 -and $v -in 2,3,4){$reach++}
    for($u=0;$u -lt $reach;$u++){
     $x=if($corner -band 1){$u}else{15-$u}
     $rim=$u -eq $reach-1 -or $v -eq $profile.Length-1 -or $u -ge $profile[$v+1]
     if($ground){
      $face=128+8*3+($i%3)
      $color=$atlas.GetPixel(($face%32)*16+$x,($face -shr 5)*16+$y)
      if($rim){$color=$palette[1]}
     }else{
      $color=$palette[7]
      if($u+$v -le 2){$color=$palette[8]}
      if($rim){$color=$palette[2]}
     }
     $atlas.SetPixel($ox+$x,$oy+$y,$color)
    }
   }
  }
 }
 # Bake one soft, stepped falloff into every floor variant. Keep the original
 # floor grain faintly visible, without stamping repeated rubble under walls.
 $raw=$atlas.Clone([Drawing.Rectangle]::new(0,0,512,64),$atlas.PixelFormat)
 for($mask=0;$mask -lt 256;$mask++){

  for($variant=0;$variant -lt 8;$variant++){
   $dest=[FloorArt]::Tile($mask,$variant)
   $src=[FloorArt]::Tile(($mask -band 15),$variant)
   $ox=$dest%32*16;$oy=($dest -shr 5)*16
   for($y=0;$y -lt 16;$y++){for($x=0;$x -lt 16;$x++){
    $color=$raw.GetPixel(($src%32)*16+$x,($src -shr 5)*16+$y)
    # Sample the rounded tile so diagonal variants inherit the same stone lip.
    $amount=[FloorArt]::Shade($mask,($x+.5),($y+.5),$false)
    if($amount -gt 0 -and [array]::IndexOf($palette,$color) -ge 7){
     $dark=$palette[7]
     $color=[Drawing.Color]::FromArgb(
      [int]($color.R+($dark.R-$color.R)*$amount),
      [int]($color.G+($dark.G-$color.G)*$amount),
      [int]($color.B+($dark.B-$color.B)*$amount))
    }
    $atlas.SetPixel($ox+$x,$oy+$y,$color)
   }}
  }
 }
 $raw.Dispose()
 # Assemble the entrance as one continuous 48 x 32 portal before packing it.
 $sheet=$atlas
 $atlas=[Drawing.Bitmap]::new(48,32)
 for($j=0;$j -lt 32;$j++){for($k=0;$k -lt 48;$k++){
  $atlas.SetPixel($k,$j,$sheet.GetPixel(16*(8+[int][math]::Floor($k/16))+$k%16,448+$j%16))
 }}
 # Bake the edge after decorations and corner carving. The portal borrows
 # the raw faces above. The old second-row caps now end in solid darkness.
 for($i=131;$i -lt 904;$i++){
  $ox=$i%32*16;$oy=($i -shr 5)*16
  $mask=if($i -ge 900){8}elseif($i -ge 896){0}else{[int][math]::Floor(($i-128)/3)}
  for($y=0;$y -lt 16;$y++){for($x=0;$x -lt 16;$x++){
   $amount=[FloorArt]::Shade($mask,($x+.5),($y+.5),$true)
   if($amount -ge 1){continue}
   $base=$sheet.GetPixel($ox+$x,$oy+$y)
   $dark=$palette[0]
   $sheet.SetPixel($ox+$x,$oy+$y,[Drawing.Color]::FromArgb(
     [int]($dark.R+($base.R-$dark.R)*$amount),
     [int]($dark.G+($base.G-$dark.G)*$amount),
     [int]($dark.B+($base.B-$dark.B)*$amount)))
  }}
 }
 # Round the exposed stone behind the lintel as a single arch.
 for($j=0;$j -lt 32;$j++){for($k=0;$k -lt 48;$k++){
  $tone=[array]::IndexOf($palette,$atlas.GetPixel($k,$j))
  $rise=[math]::Max(0,[math]::Abs($k-23.5)-8)
  $cut=1+$rise*$rise/17
  $weight=[math]::Clamp(($j-$cut)/12,0.0,1.0)
  $atlas.SetPixel($k,$j,$palette[[int]($tone*$weight*$weight*(3-2*$weight))])
 }}
 # Mortised sides, shadowed inner jambs and worn feet.
 Fill-Box 12 7 24 25 0
 for($side=0;$side -le 1;$side++){
  $px=8+24*$side
  for($j=8;$j -lt 30;$j++){
   $line=switch($theme){
    0 {if($j%8 -eq 0){'1dd66dc1'}elseif($j%8 -eq 1){'14354321'}elseif($j%8 -eq 2){'12223211'}elseif($j%5 -eq 1){'1c543c21'}else{'1d543c21'}}
    1 {if($j%7 -eq 0){'16554c21'}elseif($j%7 -eq 1){'1433c221'}elseif($j%7 -eq 2){'11221231'}else{'15443c21'}}
    2 {if($j%6 -eq 0){'12332211'}elseif($j%6 -eq 1){'15554321'}elseif($j%6 -eq 2){'14443321'}else{'14333221'}}
    3 {if($j -in 10,11,25,26){'1dc55cd1'}elseif($j -in 12,24){'12222221'}else{'16534321'}}
   }
   if($side){$chars=$line.ToCharArray();[array]::Reverse($chars);$line=-join $chars}
   Paint-Pattern $px $j $line
  }
  Paint-Pattern ($px-1) 27 '.11111111./1566655541/1544444331/1433333221/1222222111'
  switch($theme){
   0 {Paint-Pattern ($px+1) 12 '111111/1eddd1/1fc4d1/1cccd1/111111'}
   1 {Paint-Pattern ($px-1) (16+$side*2) '....1..../...1e1.../.1.1fe1../1e11ed1.1/1ed1dd11e/.1dddc1ed/.1dcccddc/..1cccbb1/...12221.'}
   2 {Paint-Pattern ($px+1) 13 '....c./...dc./..cd../..ed../.cd.../..dc../...ec./...dc./..cc../..c...'}
   3 {Paint-Pattern ($px+1) 15 '.1111./1deed1/1d33c1/1dcdc1/1c33c1/.1cc1.'}
  }
 }
 # Recess the top of the ladder. A broken highlight runs along each rung.
 for($j=9;$j -le 31;$j++){
  $rail=if($j -le 12){'1231000000001321'}elseif($j -le 17){'1451000000001431'}elseif($j -le 27){'1651000000001541'}else{'1431000000001331'}
  Paint-Pattern 16 $j $rail
 }
 Paint-Pattern 17 11 '44333332333332/32122222222122'
 Paint-Pattern 17 15 '56655455555443/34333333333232/21111111111112'
 Paint-Pattern 17 20 '6ed66556665554/44344333333332/21111111111112'
 Paint-Pattern 17 25 '66555566555443/43333333332222/21111111111112'
 Paint-Pattern 17 30 '44334444433332/22222222222222'
 # Lintels suit the material of each chamber.
 for($x=7;$x -le 40;$x++){
  $post=if($x -in 10,11,12,35,36,37){'1/d/c/5/4/2/1'}elseif($theme -eq 0){'1/6/5/4/3/2/1'}elseif($theme -eq 3){'1/6/4/3/5/2/1'}else{'1/5/4/3/3/2/1'}
  Paint-Pattern $x 4 $post
 }
 switch($theme){
  0 {
   Paint-Pattern 15 3 '...111111111111.../..1d6665555555d1../.1fdc44433333cdf1./.1dcc311111123cd1./..1c11dcddcc1111../...111111111111...'
   Paint-Pattern 11 6 'f1......................f1'
  }
  1 {
   Paint-Pattern 14 1 '...........1......../.......1..1f1......./..1...1e1.1fe1..1.../.1e1..1fe11ed1.1e1../.1ed11eed1ded11ed1../..1dd1ddccdd11dd1.../...1cddccbcddcc1..../....11cc33cc111...../......112211........'
  }
  2 {
   Paint-Pattern 14 2 '..1111........1111../.154431111111134451./.143215554445512341./..12243cdeedc34221../...1123deffed3211.../.....123deed321...../......112cc211....../........1111........'
  }
  3 {
   Paint-Pattern 14 1 '......11111111....../.....1655555541...../....1eeddccddde1..../...1dc446ee644cd1.../...1c343effe343c1.../....1c344ee443c1..../.....1cc3443cc1...../.......11cc11......./.........11.........'
  }
 }
 # Cast local coloured light on the stone and the outer edge of each post.
 foreach($cx in 5,42){
  for($y=6;$y -le 26;$y++){for($x=[math]::Max(0,$cx-9);$x -le [math]::Min(47,$cx+9);$x++){
   $radius=[math]::Sqrt(($x-$cx)*($x-$cx)+($y-16)*($y-16))
   $strength=[math]::Max(0,7-[math]::Floor($radius))
   $base=$atlas.GetPixel($x,$y)
   if($strength -gt 0 -and $base.GetBrightness() -gt 0.085){
    $light=$glow[2]
    $mix=$strength*.048
    $atlas.SetPixel($x,$y,[Drawing.Color]::FromArgb($base.R*(1-$mix)+$light.R*$mix,$base.G*(1-$mix)+$light.G*$mix,$base.B*(1-$mix)+$light.B*$mix))
   }
  }}
  Paint-Pattern ($cx-1) 8 '141/121/141/121'
  Draw-Lamp ($cx-3) 12
 }
 Paint-Pattern 3 29 '.54..54..../433.432.32./21211221111'
 Paint-Pattern 34 29 '...54...44../.432.3543321/222112322111'
 for($j=0;$j -lt 32;$j++){for($k=0;$k -lt 48;$k++){
  $id=904+($k -shr 4)+3*($j -shr 4)
  $sheet.SetPixel(16*($id%32)+$k%16,16*($id -shr 5)+$j%16,$atlas.GetPixel($k,$j))
 }}
 $atlas.Dispose()
 Save-Sheet $sheet "cave-$($routes[$theme])"
 # Descending shaft. Shorten and darken the lower rungs to give it depth.
 $atlas=[Drawing.Bitmap]::new(24,24)
 if($theme -ne 1){
  for($j=4;$j -le 22;$j++){
   $inset=if($j -lt 7){7-$j}elseif($j -gt 17){$j-17}else{1}
   Fill-Box $inset $j (24-2*$inset) 1 1
   if($j -lt 20){Fill-Box ($inset+2) $j (20-2*$inset) 1 0}
  }
  Paint-Pattern 5 7 '1ed10000001de1/1feeeeeeeeeed1/1dcddddddddcc1/1dc10000001cc1/1dc10000001cc1/1cddddddddddc1/1cccccccccccc1/.1c10000001c1./.1c10000001c1./.1cccccccccc1./..1300000031../..1333333331..'
  Paint-Pattern 3 0 $crests[$theme]
  $rim=@(
  '...111/.11eed/1eddcc/1dc111/1dc1../1fc1../1cc1../1dc1../1dc1../1ec1../1cc1../.1dc11/.1fedc/..11cc/....11',
  '...11./..1fd1/.1fed1/.1edc1/.1dc1./.1dc1./11c1../1f11../1ed1../1ed1.1/.1dc1f/.1ccde/..1cdd/...1cc/....11',
  '...111/..1544/.15432/.143c1/154de1/143dc1/132c1./1c321./1ed31./1dc31./.1cd41/.1de43/..1d32/...1cc/....11',
  '..1111/.1edde/.1dccd/.15544/.15433/.14332/.1eee1/.1ddd1/.15431/.15431/.14321/.1edd1/.1dccc/..1144/....11'
  )[$theme]
  Paint-Pattern 0 5 $rim
  $mirror=($rim.Split('/')|ForEach-Object {$r=$_.ToCharArray();[array]::Reverse($r);-join $r}) -join '/'
  Paint-Pattern 18 5 $mirror
  Paint-Pattern 5 18 '...11111111.../15544444444451/14433333333341/.122222222221./..1111111111..'
  if($theme -eq 2){Paint-Pattern 5 18 'ce1........1ec/.ddcc....ccdd./..cdeccccedc../....dddddd....'}
  if($theme -eq 3){Paint-Pattern 6 19 'dd444ee444dd/cc333dd333cc/.1111cc1111.'}
 }
 for($frame=0;$frame -lt 2;$frame++){
  if($theme -eq 1){Draw-Geode $frame}elseif($frame -eq 1){
   Paint-Pattern 2 8 '11111111111111111111/15555555111155555551/1f433341deed143334f1/1443331effffe1333441/1222221ed11de1222221/1111111dd11dd1111111/......1cddddc1....../.......1cccc1......./........1111........'
  }
  for($x=0;$x -lt 24;$x++){for($y=0;$y -lt 24;$y++){$ladder.SetPixel($theme*24+$x,$frame*24+$y,$atlas.GetPixel($x,$y))}}
 }
 $atlas.Dispose()
}
Save-Sheet $ladder ladders
