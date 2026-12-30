. (Join-Path $PSScriptRoot 'PixelArt.ps1')
$b=[Drawing.Bitmap]::new(120,128)
Set-Inks 'kbcdo ywqsnitvfgaehl'.Replace(' ','') '231a2c 4b2830 813a27 b75b2b ed933e ffcc67 fff6ba 182338 29334d 495775 8f9db2 1c4450 23616a 60d7bd ff5542 0f2735 193541 20515a 326675'
# Velvet-lined case. Brass channels run from each pad to its two gauges.
for($y=0;$y -lt 100;$y++){
    for($x=0;$x -lt 120;$x++){
        $dx=$x-59.5; $dy=$y-51.5
        $r=[Math]::Sqrt($dx*$dx+$dy*$dy)
        $angle=[Math]::Atan2($dy,$dx)
        $edge=[Math]::Min([Math]::Min($x,119-$x),[Math]::Min($y,99-$y))
        $ink=if($edge -lt 1){'k'}elseif($edge -lt 2){'d'}elseif($edge -lt 3){'b'}elseif($edge -lt 5){'a'}elseif(($x*19+$y*13)%47 -eq 0){'h'}elseif($edge -lt 10){'e'}else{'t'}
        $rail=[Math]::Min([Math]::Abs([Math]::Abs($dx)-[Math]::Min(38,11+($y-12)*0.92)),[Math]::Abs($y-88)+[Math]::Max(0,[Math]::Abs($dx)-38))
        if($y -ge 12 -and $y -le 88 -and $rail -lt 3){$ink=if($rail -lt 1){'o'}elseif($rail -lt 2){'c'}else{'k'}}
        if($y -ge 87 -and $y -le 91 -and [Math]::Abs($dx) -le 38){$ink='kcoyk'[$y-87]}
        $shine=[Math]::Cos($angle+2.15)
        $metal=if($shine -gt .72){'y'}elseif($shine -gt -.1){'o'}elseif($shine -gt -.8){'d'}else{'c'}
        # Cast shadow and the stepped rim of a lap seen from above.
        if($dx*$dx+($dy-2)*($dy-2) -lt 912){$ink='a'}
        if($r -lt 30){
            $ink=if($r -gt 29){'k'}elseif($r -gt 28){'b'}elseif($r -gt 27){$metal}
            elseif($r -gt 25){if([Math]::Cos(24*$angle) -gt .8){'b'}else{$metal}}
            elseif($r -gt 24){'b'}elseif($r -gt 23){'k'}
            elseif($r -gt 19){if([Math]::Cos(12*$angle) -gt .96){'s'}elseif($shine -gt .75){'i'}elseif($shine -gt -.2){'n'}else{'s'}}
            elseif($r -gt 18){'q'}elseif($r -gt 17){$metal}elseif($r -gt 16){'k'}
            elseif($r -gt 14){'a'}else{'e'}
        }
        $b.SetPixel($x,$y,$pal[[string]$ink])
    }
}
foreach($x in 4,109){foreach($y in 11,96){Stamp-Pixels $x $y '
..bbb
.byyob
bywodcb
byoddcb
boddccb
.bcccb
..bbb'}}
foreach($x in 16,97){Stamp-Pixels $x 24 '
...y
...w
..ywy
ywwwwwy
..ywy
...w
...y'}
# Quality tokens, same star silhouettes as the inventory at a glance.
for($i=0;$i -lt 3;$i++){
    Set-Inks '1234' @('47415a 878396 cdd2df fffff0','853516 d98215 ffcd24 fff695','542077 9a41ce e690ff ffe0ff')[$i]
    Stamp-Pixels ($i*12) 115 '
.....1
....141
....141
11114331111
.1443333321
..14333321
...133321
..1433321
..13212221
..121..121
..11....11'
}
Stamp-Pixels 36 115 '
...bbbbb
..byyyyob
.bynwwwndb
bywskissndb
bowikiiindb
bowikkkindb
boiisssindb
.boiiii ncb
..bodddcb
...bbbbb'.Replace(' ','')
Stamp-Pixels 48 115 '
.......kk
......kyk
.....kyok
....kyodk
...kyyykkk
..kwwyyyyk
..kkkyyok
....kyok
...kyok
...kok
..kk'
Stamp-Pixels 60 115 '
....b
...byb
..bywyb
.bywwwyb
bywwyyyob
.byyyobb
..byoob
...bob
....b'
Stamp-Pixels 72 115 '
.........kk
........kfk
.......kfvk
..kk..kfvt
.kffkkfvt
.kvffftt
..ktvvt
...ktt
....k'
Stamp-Pixels 84 115 '
...bbbbb
..byyyyob
.bywyyyoob
bywydodyood
byoywywyood
byodoydyood
booyddddood
.dyooooood
.bdooooodb
..bdddddb
...bbbbb'
Stamp-Pixels 96 115 '
...bbbbbbb
..bcccccccb
.bcbbbbbbcb
bcb......bcb
bcb.....bcccb
bcb......bcb
bcb.......b
.bcb
..bccccccb
...bbbbbb'
Save-Art 'wheel-face'
