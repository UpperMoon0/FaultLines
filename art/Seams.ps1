# Four original 32px seams. Paint overlapping stone flakes, then cut branching
# mineral channels and inlay individual facets along the exposed lips.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$sheet=[Drawing.Bitmap]::new(128,32)
function Put-Pixel([int]$x,[int]$y,[int]$shade) {
    if ($x -ge 0 -and $x -lt 32 -and $y -ge 0 -and $y -lt 32) {
        $sheet.SetPixel(($cell*32+$x),$y,$palette[$shade])
    }
}
function Set-Flake([int]$x,[int]$y,[string]$sprite){
    foreach($row in $sprite.Split('/')){
        for($k=0;$k -lt $row.Length;$k++){
            if($row[$k] -ne '.') {Put-Pixel ($x+$k) $y ([Convert]::ToInt32([string]$row[$k],16))}
        }
        $y++
    }
}
function Cut-Vein([string]$path,[int]$weight) {
    $coords=$path.Split(' ')
    for($pass=0;$pass -le 1;$pass++){
        for($j=1;$j -lt $coords.Length;$j++){
            $x,$y=[int[]]$coords[$j-1].Split(',')
            $u,$v=[int[]]$coords[$j].Split(',')
            $n=[Math]::Max([Math]::Abs($x-$u),[Math]::Abs($y-$v))
            for($i=0;$i -le $n;$i++){
                $a=[int]($x+($u-$x)*$i/$n)
                $b=[int]($y+($v-$y)*$i/$n)
                if(!$pass){
                    Put-Pixel $a ($b-1) 0
                    Put-Pixel $a ($b+1) 0
                    Put-Pixel ($a-1) $b 0
                    Put-Pixel ($a+1) $b 0
                }else{
                    Put-Pixel $a $b ($weight+$random.Next(0,2))
                    if($weight -eq 7 -and $random.Next(3)) {Put-Pixel $a ($b+1) 6}
                }
            }
        }
    }
}
$palettes=@(
 '161123 242038 34324b 4e506c 768197 9eafbf 99492c e88232 ffcc59 fff6ba 51668f 86bddb e0fbff',
 '161027 261d40 3a2d5b 564677 77679c a78cc9 453198 7458ed b987ff fce6ff 14749c 40d5e0 dfffff',
 '190e22 2b1a30 412536 5b3845 895161 a37272 aa1f38 f4442c ff9227 fff18c a41c51 ff3274 ffac94',
 '100f28 1c1c40 30315b 47497c 596da2 929dc5 1c6a7d 25a897 81eeb4 e4ffbf 7a48b7 c482ee ffdcfd'
)
for($cell=0;$cell -lt 4;$cell++){
    $palette=@($palettes[$cell].Split(' ')|ForEach-Object {[Drawing.ColorTranslator]::FromHtml("#$_")})
    $random=[Random]::new((175+$cell))
    for($row=0;$row -lt 6;$row++){
        for($col=0;$col -lt 5;$col++){
            if(($row -eq 0 -or $row -eq 5) -and ($col -eq 0 -or $col -eq 4)){continue}
            $x=1+$col*5+$random.Next(-1,2)
            $y=2+$row*4+$random.Next(-1,2)
            $chip=@('..0000./.054430/0433320/0322210/.01110./..000..','...00../.00430./0433210/032210./.010...','..000../.044300/0533320/0322210/021100./.000...','...000./..04320/.043210/032210./.000...')[$random.Next(4)]
            Set-Flake $x $y $chip
        }
    }
    switch($cell){
        0 {
            Cut-Vein '4,11 9,12 11,15 17,16 19,19 24,20 27,23' 7
            Cut-Vein '5,8 11,9 14,12 20,13 25,17' 10
            Cut-Vein '10,15 8,18 4,19' 6
            Set-Flake 11 13 '.000./09870/08760/.060.'
            Set-Flake 18 11 '.0cc0/0cbb0/.aa0.'
            Set-Flake 20 18 '00980/09870/0760.'
        }
        1 {
            Cut-Vein '4,22 9,18 14,19 20,13 24,13 28,10' 7
            Cut-Vein '14,18 11,13 7,12' 10
            Set-Flake 7 11 '..0../.0c0./0cbb0/0bba0/.0a0.'
            Set-Flake 12 9 '...0.../..090../.09880./0987780/0877760/0876760/.07660./..060..'
            Set-Flake 18 13 '..00./.0cc0/0cbba/0bba0/0aa0.'
            Set-Flake 20 20 '.090./08770/.060.'
        }
        2 {
            Cut-Vein '7,6 12,11 12,15 18,17 19,21 25,25' 7
            Cut-Vein '4,23 10,21 13,17 18,17 21,12 26,10' 7
            Cut-Vein '19,20 23,18 26,19' 6
            Cut-Vein '13,12 16,10 17,6' 6
            Set-Flake 12 15 '678776/789987/067870'
            Set-Flake 20 10 '.0cb0/0bba0/0aa0.'
            Set-Flake 6 20 '.cb0/bba0'
        }
        3 {
            Cut-Vein '3,19 8,18 12,12 18,10 23,14 21,20 15,22 11,19 14,15 18,15 17,18' 7
            Cut-Vein '22,13 25,9 27,9' 6
            Cut-Vein '15,23 12,26 8,26' 6
            Set-Flake 6 14 '.0c0./0cbb0/0aba0/.0a0.'
            Set-Flake 21 18 '.0c0./0cbb0/0aba0/.0a0.'
            Set-Flake 14 14 '.090./09880/.070.'
        }
    }
}
$sheet.Save((Join-Path $PSScriptRoot '../assets/deposit-cores.png'),[Drawing.Imaging.ImageFormat]::Png)
$sheet.Dispose()
