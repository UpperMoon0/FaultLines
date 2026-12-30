# Native 16px tiles. Rebuild from the project root with pwsh -File art/Chambers.ps1
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$routes='Metallic','Crystalline','Volcanic','Ancient'
# void, rock ramp, ground ramp, signature mineral ramp
$ramps=@(
'0f0c19 221a26 342433 4c3240 694549 916052 b77d59 563d3c 694a43 755344 855f4c 9a735c 71372d c56a37 ffad50 fff3bb',
'0c0c21 17132e 25204a 383264 504989 6767ae 9d91ce 343355 403e67 4b4974 565784 7576a0 3740a0 427ed3 55e9ff f5ffff',
'140c18 251321 3a1f2c 512938 673442 834142 a55a45 422734 512e39 613642 733e42 8b514b 9e211c e44819 ff8c1e fff88b',
'090f19 181c26 222c36 313f44 45595a 667968 93a283 343a3a 424c47 505c50 606d5c 7d876a 8c623a d79a45 f8d379 fff8c3'
)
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
# Different crowns and rail profiles identify a passage even with the gate shut.
$ladder=[Drawing.Bitmap]::new(96,48)
# Paired wall ornaments, cut mineral faces, and distinct profiles for the four shafts.
$motifs=@(
'...11...../..1fe1..../.1edc1.11./.1dc11.1e1/..11.11dc1/.11.1fec1./1fe11dc1../1dc1.11.../.11.......',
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
 Paint-Pattern $x $y '..111../.15541./.12221./1ddddd1/1cefec1/1cfff c1/1cefec1/1cde dc1/.1ccc1./..111..'.Replace(' ','')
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
 $atlas=[Drawing.Bitmap]::new(512,512)
 # Staggered hand-pixelled scree at the base of a cut and broken pavers on the floor.
 for($i=0;$i -lt 128;$i++){
  $ox=$i%32*16;$oy=($i -shr 5)*16
  $mask=($i -shr 2)%16
  Fill-Box $ox $oy 16 16 9
  for($a=0;$a -lt 8;$a++){
   Paint-Pattern ($ox+$rng.Next(13)) ($oy+$rng.Next(14)) @('88./.a.','8../...','.88/..8','88a/...')[$rng.Next(4)]
  }
  if($i -ge 64){
   for($a=0;$a -lt 3;$a++){
    if($rng.Next(6) -eq 0){continue}
    $xx=$ox+$rng.Next(8)
    Paint-Pattern $xx ($oy+1+5*$a) @('.aaaaaa./a9999998/89999888/.88888..','.aaa..../a99a..a./.888..8./........','..aaaa../.a999988/8999988./.8888...','a....aa./8...a988/....888./........','...aa.../..a98.../..88..a./......8.')[$rng.Next(5)]
   }
  }elseif($i%4 -eq 0){
   Paint-Pattern ($ox+2) ($oy+6) @('..aa....a./.a988..88./.888......','8.....aa../.88...8.../...888..../.....88...','....aa..../.a..88..a./.88.....8.','...a....../..a88..a../..88...88.')[$theme]
  }
  for($y=0;$y -lt 16;$y++){for($x=0;$x -lt 16;$x++){
   $d=20
   if($mask -band 1){$d=[math]::Min($d,[int]$x)}
   if($mask -band 2){$d=[math]::Min($d,[int](15-$x))}
   if($mask -band 4){$d=[math]::Min($d,[int]($y*0.6))}
   if($mask -band 8){$d=[math]::Min($d,[int](15-$y))}
   $d+=$rng.Next(3)
   if($d -lt 6){$atlas.SetPixel($ox+$x,$oy+$y,$palette[$(if($d -le 2){7}else{8})])}
  }}
  if($mask -band 4){Paint-Pattern ($ox+$rng.Next(7)) $oy '.454..33../3221..22.4/7777..77.7'}
 }
 # Build continuous, bevelled rock clusters at all eight edges of a floor cut.
 $faces=@(
 '1111...555555441/34441.5644444331/4333145444333321/3321454333322212/2214543322211123/1145433211155443/1543322155544332/4332211544433221/3221145443322112/2114544322111543/1154432211455432/4543221145443321/3322114544322211/2211454332211143/1144322211114422/1111111111111111',
 '...55544....55../..5644434..5434./.544443334.43334/5443332223422223/4333221112221112/32211..444...551/21...554434.5434/...5544433344333/..54433332232222/.443332221121111/33222111..5555../2211..445564445./1...454344443334/..55433233322223/.433222122211112/1221111111111111',
 '3332211112233332/2221155555222221/1145564444433111/1455443333322144/3433332222211433/2322221111113322/1211111544432221/1144555443321111/4454433332211444/3333322221145433/2222111114433322/1111555443322211/4455443332211144/3333222221144433/2222111112222222/1111111111111111'
 )
 for($i=128;$i -lt 910;$i++){
  $ox=$i%32*16;$oy=($i -shr 5)*16
  $mask=if($i -ge 900){8}elseif($i -ge 896){0}else{[int][math]::Floor(($i-128)/3)}
  Fill-Box $ox $oy 16 16 0
  if($mask -eq 0 -and $i -lt 896){continue}
  $variant=$i%3
  if($theme -eq 3){
   Fill-Box $ox $oy 16 16 1
   for($a=0;$a -lt 3;$a++){
    $xx=$ox+($a%2)*4
    Paint-Pattern $xx ($oy+$a*5) '55555555554/54444444443/54433333443/43333333332/22222222221'
    Paint-Pattern ($ox+11-($a%2)*11) ($oy+$a*5) '15555/15444/14443/13333/12222'
   }
  }else{Paint-Pattern $ox $oy $faces[$variant]}
  # Sculpt each outer silhouette. Fade the stone away from the playable edge.
  for($y=0;$y -lt 16;$y++){for($x=0;$x -lt 16;$x++){
   $d=32
   if($mask -band 1){$d=[math]::Min($d,[int]$x)}
   if($mask -band 2){$d=[math]::Min($d,[int](15-$x))}
   if($mask -band 4){$d=[math]::Min($d,[int]$y)}
   if($mask -band 8){$d=[math]::Min($d,[int]((15-$y)*.36))}
   if($mask -band 16){$d=[math]::Min($d,[int]($x+$y))}
   if($mask -band 32){$d=[math]::Min($d,[int](15-$x+$y))}
   if($mask -band 64){$d=[math]::Min($d,[int]($x+(15-$y)*.36))}
   if($mask -band 128){$d=[math]::Min($d,[int](15-$x+(15-$y)*.36))}
   if($i -ge 896 -and $i -lt 900){$d=5+(15-$y)}
   if($d -lt 4){continue}
   $tone=[array]::IndexOf($palette,$atlas.GetPixel($ox+$x,$oy+$y))
   $loss=[int][math]::Floor(($d-3+$rng.Next(2))/3)
   $atlas.SetPixel($ox+$x,$oy+$y,$palette[[math]::Max(0,$tone-$loss)])
  }}
  if($i -ge 128 -and $i -lt 896 -and ($mask -band 8)){
   if($theme -eq 1 -and $variant -eq 0){Paint-Pattern ($ox+3) ($oy+4) '..4..../.454.../.564.4./.563454/4563554/3543543/2432432/1321321'}
   if($theme -eq 2 -and $variant -eq 2){Paint-Pattern ($ox+2) ($oy+3) '..2...../..32..../...32.../...c2.../..cd3.../.32c23../32..c23./2....c32'}
   if($theme -eq 0 -and $variant -eq 1){Paint-Pattern ($ox+4) ($oy+5) '....111../..115541/.1554431/15443321/4322211./2111....'}
  }
  if($i -ge 900){
   switch($i){
    900 {Paint-Pattern ($ox+2) ($oy+3) $motifs[$theme]}
    901 {Draw-Lamp ($ox+5) ($oy+3)}
    902 {Draw-Post ($ox+5) $oy 16;Paint-Pattern $ox $oy '1555555555555551/.14443333334441./..122222222221..'}
    903 {Paint-Pattern ($ox+1) ($oy+6) $motifs[$theme]}
   }
  }
 }

 # Assemble the entrance as one continuous 48 x 32 portal before packing it.
 $sheet=$atlas
 $atlas=[Drawing.Bitmap]::new(48,32)
 for($j=0;$j -lt 32;$j++){for($k=0;$k -lt 48;$k++){
  $atlas.SetPixel($k,$j,$sheet.GetPixel(16*(8+[int][math]::Floor($k/16))+$k%16,448+$j%16))
 }}
 Fill-Box 15 3 18 29 0
 Draw-Post 9 3 29
 Draw-Post 33 3 29
 Fill-Box 6 2 36 5 1
 Fill-Box 7 3 34 1 5
 Fill-Box 7 4 34 1 4
 Paint-Pattern 15 0 $crests[$theme]
 for($j=7;$j -lt 32;$j++){
  Paint-Pattern 16 $j '16d1000000001dc1'
  }
 for($j=8;$j -lt 31;$j+=5){Paint-Pattern 18 $j '1eeeeeeeeee1/1dccccccccd1'}
 Draw-Lamp 2 9
 Draw-Lamp 39 9
 for($j=0;$j -lt 32;$j++){for($k=0;$k -lt 48;$k++){
  $id=904+($k -shr 4)+3*($j -shr 4)
  $sheet.SetPixel(16*($id%32)+$k%16,16*($id -shr 5)+$j%16,$atlas.GetPixel($k,$j))
 }}
 $atlas.Dispose()
 Save-Sheet $sheet "cave-$($routes[$theme])"
 # Descending shaft. Shorten and darken the lower rungs to give it depth.
 $atlas=[Drawing.Bitmap]::new(24,24)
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
 if($theme -eq 1){Paint-Pattern 4 15 '1...1........1.1/ed.1e1......1e1d/dd1ed1......1edd/ccddc1......1cdd/.1ccc11111111cc1/..11cddccccdc11.'}
 if($theme -eq 2){Paint-Pattern 5 18 'ce1........1ec/.ddcc....ccdd./..cdeccccedc../....dddddd....'}
 if($theme -eq 3){Paint-Pattern 6 19 'dd444ee444dd/cc333dd333cc/.1111cc1111.'}
 for($frame=0;$frame -lt 2;$frame++){
  if($frame -eq 1){
   Paint-Pattern 2 8 '11111111111111111111/15555555111155555551/1f433341deed143334f1/1443331effffe1333441/1222221ed11de1222221/1111111dd11dd1111111/......1cddddc1....../.......1cccc1......./........1111........'
  }
  for($x=0;$x -lt 24;$x++){for($y=0;$y -lt 24;$y++){$ladder.SetPixel($theme*24+$x,$frame*24+$y,$atlas.GetPixel($x,$y))}}
 }
 $atlas.Dispose()
}
Save-Sheet $ladder ladders
