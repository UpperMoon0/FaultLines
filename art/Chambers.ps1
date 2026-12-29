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
$ladder=[Drawing.Bitmap]::new(64,32)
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
$crowns=@(
'..111111111111../.16e6dddddd6e61./.1fcdcc55ccdcf1./.15511111111551.',
'...1...11...1.../..1f1.1fe1.1f1../.1ed11fed11de1../.1dcdeedcdecd1..',
'....1.....1...../..11511111511.../.15e5cdeec5e51../.1dc3ccddc3cd1..',
'..111111111111../.1eddddeedddde1./.1d411effe114d1./.1ec44ceed44ce1.'
)
$motifs=@(
'..111.../.1edc11./1efc1fd1/1dc14dc1/.114c11./...11...',
'...1.../..1f1../..1fe1./1.1ed1./ef1ed1e/de1dc1d/1dc4dc1/.11c11.',
'..c.../.ce.../.dc.../..ec../..cdc./...ce./...d../..c...',
'.ccccc./.d111c./.d1edc./.d11dc./.dddcc./..1c1..'
)
for($theme=0;$theme -lt 4;$theme++){
 $rng=[Random]::new(4973+$theme)
 $palette=@($ramps[$theme].Split(' ')|ForEach-Object {[Drawing.ColorTranslator]::FromHtml('#'+$_)})
 $atlas=[Drawing.Bitmap]::new(128,128)
 for($i=0;$i -le 54;$i++){
  $ox=($i%8)*16
  $oy=[math]::Floor($i/8)*16
  for($y=0;$y -lt 16;$y++){
   for($x=0;$x -lt 16;$x++){
    $tone=0
    if($i -lt 16){
     $tone=9
     if($rng.Next(22) -eq 0){$tone=8}
     if($i -ge 12 -and $y -lt 5+[math]::Floor(($x+2)%7/3)){$tone=7}
     if($theme -eq 3 -and $i%4 -eq 1 -and ($y -eq 0 -or ($x -eq 0 -and $y -lt 7))){$tone=8}
    }elseif($i -lt 32 -or $i -ge 53){
     # Staggered rock faces with a broken lip and a foot of loose rubble.
     $shift=($i*7)%11
     $h=if($theme -eq 3){7}else{5+([int]($x/4)+$shift)%3}
     $depth=($y+1)%$h
     $span=if($theme -eq 3){8}else{9+($i%4)}
     $u=($x+([math]::Floor(($y+1)/$h)*5)+$shift)%$span
     $tone=3
     if($depth -eq 0 -or $u -eq 0){$tone=1}
     elseif($depth -eq 1 -or $u -eq 1){$tone=5}
     elseif($depth -ge $h-2 -or $u -ge $span-2){$tone=2}
     elseif(($u -gt 2 -and $u -lt 6)){$tone=4}
     if($theme -ne 3){
      $shift=($i*5)%13
      $v=$y+([int[]]@(0,0,1,1,1,0,-1,-1,0,1,2,2,1,1,0,0))[($x+$shift)%16]
      $u=($x+$shift+([math]::Floor(($v+1)/8)*6))%12
      $d=($v+9)%8
      $tone=4
      if($d -lt 2){$tone=5}
      if($d -ge 4 -or $u -gt 8){$tone=3}
      if($d -ge 6 -or $u -eq 11){$tone=2}
      if($d -eq 7 -or ($u -eq 11 -and $d -lt 4)){$tone=1}
      if($u -le 1 -and $d -lt 3){$tone=5}
      if($u -eq 0 -and $d -eq 0){$tone=2}
     }
     if($y -lt 2){$tone=2}
     if($y -eq 14){$tone=1}
     if($y -eq 15){$tone=7}
    }elseif($i -lt 48){
     $mask=$i-32
     $d=20
     if($mask -band 1){$d=[math]::Min([int]$d,$x)}
     if($mask -band 2){$d=[math]::Min([int]$d,15-$x)}
     if($mask -band 4){$d=[math]::Min([int]$d,$y)}
     $d+=[math]::Floor((($x+$y*2)%9)/4)
     if($d -lt 11){$tone=1}
     if($d -lt 7){$tone=2}
     if($d -lt 4){$tone=4}
     if($d -lt 2){$tone=5}
    }elseif($i -lt 52){
     $edge=$y-([math]::Floor(($x+3*$i)%8/3))
     if($edge -ge 4){$tone=1}
     if($edge -ge 8){$tone=2}
     if($edge -ge 11){$tone=3}
     if($edge -eq 12){$tone=4}
    }
    $atlas.SetPixel($ox+$x,$oy+$y,$palette[$tone])
   }
  }
  if($i -lt 16){
   for($j=0;$j -lt 4;$j++){
    $px=$ox+$rng.Next(1,13);$py=$oy+$rng.Next(1,14)
    Paint-Pattern $px $py '88./.a.'
   }
   if($i%4 -eq 0){Paint-Pattern ($ox+5) ($oy+6) '.abba./a99778/.7778.'}
   if($i -eq 3){Paint-Pattern ($ox+4) ($oy+3) '78..../.78.../..778./....78/....7.'}
   if($i -eq 7){Paint-Pattern ($ox+2) ($oy+8) '.bba...a./.778..b77/....8....'}
   if($i -eq 10){Paint-Pattern ($ox+5) ($oy+8) @('.ed..d/c7..7.','..e../.dd.c/.7.7.', 'c..../.dc../..cc.', 'aaaaa/a.8.a/a88.a/aaaaa')[$theme]}
  }elseif($i -lt 32){
   if(($i%3) -eq 0 -and ($theme -ne 3 -or $i%2 -eq 0)){Paint-Pattern ($ox+4) ($oy+5) $motifs[$theme]}
   if($theme -eq 3 -and $i%5 -eq 0){Paint-Pattern ($ox+3) ($oy+1) '555555555/443333344/.3534353./.3534353./.3534353./.3534353./.3534353./.3534353./.3534353./.3534353./.3534353./455555554/333333333'}
   if($theme -eq 2 -and $i%2 -eq 0){Paint-Pattern ($ox+1) ($oy+1) 'c../d../ec./.d./.c./..c/..d/..c'}
   Paint-Pattern ($ox+($i%9)) ($oy+12) '.54.../432.43/111121'
  }elseif($i -ge 48 -and $i -lt 52 -and $i%4 -eq 0){
   Paint-Pattern ($ox+4) ($oy+8) $motifs[$theme]
  }
 }
 # The return ladder climbs two tiles up the rock face.
 Paint-Pattern 81 96 '.111111111111./1eeeeeeeeeeee1/1dccccccccccd1/1c1111111111c1'
 for($y=100;$y -le 127;$y++){
   $left=if($y -lt 112){80}else{96}
   $sy=96+$y%16
   Paint-Pattern ($left+2) $sy '1ed100001de1'
   if(($y%16)%4 -eq 2){Paint-Pattern ($left+4) $sy '1eeeeee1'}
 }
 # Down shaft, including a separate locked frame with wooden crossbar and iron catch.
 $temp=$atlas
 $atlas=[Drawing.Bitmap]::new(16,16)
 Paint-Pattern 0 0 $crowns[$theme]
 $rails=@(
  '1ed1/1dc1/1dc1/1fc1/1cc1/1dc1/1ec1/1cc1',
  '1c11/1d10/1e10/1d10/1c10/1e10/1fd1/1de1',
  '1c11/13c1/14e1/1d10/1e10/13c1/1cd1/1311',
  '1ee1/1c41/1c51/1c51/1c51/1c51/1c41/1ee1'
 )
 Paint-Pattern 0 4 '1111111111111111/10000e0000e00001/10000eeeeee00001/10000d0000d00001/10000dddddd00001/10000c0000c00001/10000cccccc00001/1000030000300001/1000033333300001/.11100000000111./..111111111111../....11111111....'
 Paint-Pattern 0 5 $rails[$theme]
 $mirror=($rails[$theme].Split('/')|ForEach-Object {$r=$_.ToCharArray();[array]::Reverse($r);-join $r}) -join '/'
 Paint-Pattern 12 5 $mirror
 if($theme -eq 1){Paint-Pattern 0 10 '1f1........1fe1./1ed1.......1ed1./.dcd1.....1dc1../..1ded111ded1.../...1ccdcdcc1....'}
 if($theme -eq 2){Paint-Pattern 1 11 'e11........11d/d3cd......d34c/.1ecd....dce1./...ccddddcc...'}
 if($theme -eq 3){Paint-Pattern 1 12 'de1111111111ed/cdd444ee444ddc/..ccddddddcc..'}
 for($frame=0;$frame -lt 2;$frame++){
   if($frame -eq 1){Paint-Pattern 1 6 '11111111111111/15555d11d55551/1f44eeffee44f1/1333de11ed3331/1111ce11ec1111/....1cddc1....'}
   for($x=0;$x -lt 16;$x++){for($y=0;$y -lt 16;$y++){$ladder.SetPixel($theme*16+$x,$frame*16+$y,$atlas.GetPixel($x,$y))}}
 }
 $atlas.Dispose()
 Save-Sheet $temp "cave-$($routes[$theme])"
}
Save-Sheet $ladder ladders
