. (Join-Path $PSScriptRoot 'PixelArt.ps1')
$b=[Drawing.Bitmap]::new(32,64)
Set-Inks 'alpmrue' '3599de 8151c7 f89cfc 492b72 f44935 fff6b4 61cef8'
$wheel='
.....kkkkkk
....kiiiinnk
...kiwwiiinnk
..kiwiinnnnnsk
..kwiinnssnnsq
..kiinnssqsnsk
..kinsqkoqnsqk
..kinskyyoknqk
..ksnskodcksqk
...ksqkudbkqk
.kkkqqkydckqkkk
kyyyookodckoooyk
koccdokdcbkdcdok
kbyooodoooodoybk
kccddccbbccddcck
ksikbcqyyoqcbisk
kqskcckyodkccsqk
kddkbbkccbkbbddk
kookkkkkkkkkkook
kcck........kcck
.kk..........kk'
Stamp-Pixels 0 31 $wheel
Stamp-Pixels 16 31 $wheel.Replace('iwwiiinn','wwfffiin').Replace('wiinnnnns','wfiifffns').Replace('nnssqsn','nfssqsn').Replace('qyyoq','qfwfq')
Stamp-Pixels 16 20 '
.............y
............ywy
.............y'
# Compound in a copper tin.
Stamp-Pixels 0 47 '
.....kkkkkk
...kkiwwwwikk
..knwfffffiink
.kiwifvffvifink
.kyiwwifffwiiyk
.kdoyyiiiiyyodk
..kccoyyyyoock
..kyocccccdook
..kodbbwibbdck
..kddbninbbcck
...kcccccbbbk
....kkkkkkkk'
# Diamond abrasive.
Stamp-Pixels 16 47 '
......kkkk
.....kywyok
.....kcccbk
.....kiffnk
....knifetqk
...kiwewfeaqk
..kiweakafaaqk
..kifafefeaask
..knyyyoyyyook
..ksdcnywndcck
..knadcoodcask
...ksssssssqk
....kkkkkkkk'
# Prismatic polish.
Stamp-Pixels 0 63 '
.....kkkkkk
....kyywyook
.....koccok
.....kifpnk
....knwiilqk
...kwifeyrplk
..kiwfeoyrplmk
..kwfvaelpmlsk
..kiyaalpmlyok
..koyyoyyyyodk
..knodkwykdnlk
..kslpkocklmmk
...kssmmmmsqk
....kkkkkkkk'
Save-Art 'polishing'
