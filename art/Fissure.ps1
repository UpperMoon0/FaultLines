# Native 4x game scale. Each 36 x 48 frame has its threshold at (14,38).
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$sheet=[Drawing.Bitmap]::new(72,48)
$ink=@('0a0817 140f23 24192e 37243d 49324d 614767 826180 202240 253759 31557a 498eb0 70c8db 135664 179d9e 50efdb e2fff5'.Split(' ')|ForEach-Object {[Drawing.ColorTranslator]::FromHtml('#'+$_)})
function Stamp($x,$y,$data,[switch]$Flip){
 foreach($row in $data.Split('/')){
  for($i=0;$i -lt $row.Length;$i++){
   $c=$row[$i]
   if($c -eq '.'){continue}
   $dx=if($Flip){$row.Length-1-$i}else{$i}
   if($x+$dx -notin 0..35 -or $y -notin 0..47){throw "Outside frame at $x,$y"}
   $sheet.SetPixel($frame*36+$x+$dx,$y,$ink[[convert]::ToInt32([string]$c,16)])
  }
  $y++
 }
}
# Jagged amethyst host rock. The lower planes reflect the light inside the seam.
$slab='...11111.../..14555411./.1456655431/14555444431/15444333321/14333332221/1322232221./.12222211../..11111....'
$shale='...1111../..145541./.15655431/145444331/134333221/12322211./.11111...'
$chip='..111./.15441/145331/133221/.1111.'
$ledge='..11111../.14555541/155444431/143333221/12222211./.11111...'
$prism='...1..../..1e1.../..1fd1../.1cfe1../.1ced11./.1cdd1e1/1a9cc1d1/1898bcc1/.178981./..1111..'
for($frame=0;$frame -lt 2;$frame++){
 # Silhouette shared by the solid face and the opened passage.
 for($y=6;$y -lt 39;$y++){
  $left=[math]::Max(1,10-[int](($y-6)*0.85))
  $right=[math]::Min(29,19+[int](($y-6)*1.1))
  Stamp $left $y ('1'*($right-$left))
 }
 Stamp 6 5 $slab
 Stamp 14 2 $slab -Flip
 Stamp 20 7 $shale
 Stamp 3 10 $shale
 Stamp 1 16 $slab
 Stamp 20 13 $slab -Flip
 Stamp 22 20 $slab
 Stamp 0 23 $shale
 Stamp 23 27 $shale -Flip
 Stamp 1 29 $slab
 Stamp 20 31 $slab
 Stamp 7 10 '...1111111111.../..1456555445411./.145444334555431/1454332211345431/1432221111123321/1321111111111221'
 if(!$frame){
  # Two interlocking slabs with a forked, cold-lit fracture.
  Stamp 6 14 '...145443111....../..15544321991111../.154433218abc9541./1443322189dd998541/143332188cd9875431/132221789db8744331/12221789dc99843321/111189acc889832211/3449bcd98877821111/889acdd97334454111/33a9bcc87555444321/98789cd98443333221/54489edc9833322211/4338cdebc982211989/33278cdfda9879abb9/2211789dfecadcc987/1144318cedd9877641/1454438cd987544431/154438acd884433321/14338bdc9873333221/14389dc98732222111/1329cc987221111111/128dc9872113454311/18dd98721144333211/1c9987211433222111'
  Stamp 10 17 '......e./.....ef./....ed../...ed.../..de..../.de...../..e...../...d..../...e..../..ef..../...ee.../....fe../.....fe./....ed../...dd.../..ed..../.de...../.e....../d.......'
  Stamp 5 20 'a......../.9a....../..9dc..../....ce.../.....dc..'
 }else{
  # Hollow throat, three receding ridges and a broken stone sill.
  for($j=0;$j -lt 24;$j++){
   $inset=@(6,4,3,2,2,1,1,0)[$([math]::Min(7,$j))]
   Stamp (5+$inset) (14+$j) ('0'*(19-2*$inset))
  }
  Stamp 6 14 '.....78889887..../....89aba98998.../...89a887778c98../..89a87000117c98./..8b870..001189a8/.8a71.......01898/.991.........0178/8a71..........078/997...........017/877...........017/871............17/77.............07/71.............07/7...............7'
  Stamp 9 23 '....17771..../...1788971../..178771871./.17871001771/.78710000187/187100000017/171000000001/771011711117/881177777788/789988889987/777899987777/898777778889/99998899999a/888999989888/788888888888'
  Stamp 4 31 '781...............178/89871...........17898/9898871111111177889a9/899998888888888899898/788889999999998888987/898877777777778899887/998888899999998888998/778899999989998998887/..77888889888888877../....7777788877777....'
  # Reflected light on the far bend, with worn steps leading into shadow.
  Stamp 11 24 '...1771../..17887../.178771../.1871..../1871...71/871....87/71.788897/..1889871/..887771.'
  Stamp 12 31 '...9aa8./..88777./.89a9988/88777777'
  Stamp 9 34 '...aa9...a../.99.....99../..8aab99...a/.........99./.aa..aa...../....9...99..'
  Stamp 4 22 '...e../..ed../..fc../.cd.../.d..../.c....'
  Stamp 19 20 '.d.../..e../..dc./...e./...d./...c.'
 }
 # Framing rock and glints bridge the vanilla wall into the new stone.
 Stamp 2 15 '..14541./.1543981/143339a1/13229b81/12219a71/.1129811/..17871.'
 Stamp 19 13 '...111.../..14551../.1a94451./.19a84331/..1a98321/..198721./...1811..'
 Stamp 21 23 '..19841./.1a94431/1b983321/1a873221/19873211/187211..'
 Stamp 1 29 $prism
 Stamp 22 28 $prism -Flip
 Stamp 1 36 $ledge
 Stamp 21 35 $ledge -Flip
 Stamp 3 35 '..aa9./.99887/887771'
 Stamp 21 35 '.9aa9./898877/77711.'
 if($frame){
  Stamp 10 40 '..98..../.887..aa/..7...87'
  Stamp 18 39 $chip
  Stamp 5 39 $chip -Flip
  Stamp 12 44 '88.../77.98'
  Stamp 26 42 '...44./.54331/12211.'
  Stamp 2 43 '54..../21..43'
 }else{
  Stamp 9 37 '...a9.........../.9c988..554433../.88..77....22...'
 }
}
$sheet.Save((Join-Path $PSScriptRoot '../assets/fissure.png'),[Drawing.Imaging.ImageFormat]::Png)
$sheet.Dispose()
