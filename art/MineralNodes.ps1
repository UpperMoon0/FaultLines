. (Join-Path $PSScriptRoot 'PixelArt.ps1')
$b=[Drawing.Bitmap]::new(48,64)
# One full rock per tile. q d s n h shade the host rock, c b a r w the mineral, f an accent.

Set-Inks 'qdsnh' '332327 493534 644942 846555 a78266'

# Pyrite
Set-Inks 'cbarw' '754119 b96918 eb9e22 ffdb55 fffac0'
Stamp-Pixels 1 15 '
....ccc
...crwwc
..qcraacnqq
.qncabbchnsq
.qsndcdsnsccq
.qnnsddsscwrc
qsnnsdccdcaacq
qssddcrwrcbcsq
qdsddcaabcsndq
.qddsqbbcdsdq
.qdssddqdssdq
..qqdddqddqq
....qqqqqq'

# Hematite
Set-Inks 'cbarw' '512331 893246 b95557 eb967c ffdccb'
Stamp-Pixels 17 15 '
......qqq
....qqnhnqq
...qnnhsnssq
..qnsnssddscq
.cwrbdsddcrawc
.cabcdnscraabc
qcbdssnscabbcq
qddsnssdcccdsq
qdsnddracdsddq
.qddscabcsddq
..qddccddqqq
...qqqqqq'

# Tigerseye
Set-Inks 'cbarw' '622314 9e4119 d97720 ffb83b fff195'
Stamp-Pixels 33 15 '
.......cccc
...qqqcbrrac
..qnncbawrbc
.qnhscwrbabcc
.qsncrbabccdq
.qdscaaabcnsdq
qscbccbcdsssdq
qcrawcdsdnccdq
qcabcdssdcraq
.qccdssddcbcq
..qdddddqdqq
...qqqqqqq'

Set-Inks 'qdsnh' '292738 403e54 5b5c78 7c83a1 a6aec2'

# Opal
Set-Inks 'cbarwf' '4a3679 8458ba c58be6 fcc8e9 fff8fa 74fff3'
Stamp-Pixels 1 31 '
.....qqqq
...qqnhnnqcc
..qcwcnsdcwrc
.qcrfbcddcabc
.qcbccsnnscdq
qsnsdcrwrscsdq
qssdcrwwrfcdsq
qdndcfrafbcddq
.qsdcbaabcsdq
.qdddcbbcdsdq
..qqdddddddq
....qqqqqq'

# Fluorapatite
Set-Inks 'cbarw' '0d4e67 138394 22c0b2 6bf5cf dffffc'
Stamp-Pixels 17 31 '
........ccc
.......crwrc
..ccqqqcraac
.crrcnscraac
.cwacnncabbcq
.cabcshcbbcdq
qqbccnsdcdshsq
qnsdsdcwrcnsdq
qssddcraacssdq
qdsddcabcddsq
.qdddccddnsdq
..qqddddddqq
....qqqqqq'

# Ghost Crystal
Set-Inks 'cbarw' '396082 6892a8 92c9d6 c0edec f7fffa'
Stamp-Pixels 33 31 '
.....c
....cwc
...cwrac
...cwaac..c
..ccrabc.cwc
.carabcccrac
.cbacbcscabcq
.qbcscnncbcsq
qsnsdnhsndnsdq
qssddsssdsssdq
qddscabcdnndq
.qdscbcdssdq
..qqdddddqq
....qqqqq'

Set-Inks 'qdsnh' '251d2b 382c39 503d48 71535a 976f68'

# Obsidian
Set-Inks 'cbarw' '17142c 312354 5c4199 927adc d9d2ff'
Stamp-Pixels 1 47 '
........cc
.......cwc
......crbc
..cc.carbc
.cwacaarbcqq
.crbcabbbcnsq
.cabccbbccnsq
.qbccdccsnssdq
qssnsdssdcwacq
qsnsddsdcarbcq
qdddsndscbbcq
.qsdsdddccdq
..qqdddddqq
....qqqqq'

# Basalt
Set-Inks 'cbarw' '231e30 403848 62596b 978b95 c4b19e'
Stamp-Pixels 17 47 '
.....cccc
....crwwac
....caaabc
..cccarbbc
.crwcbabcccc
.caacbbcrawrc
.cabcccaaabbc
.cabbcnbbabbcq
.qbbcnsdbbbcq
qsncssdscbcdq
qssdcwabcsddq
.qdsdcbbddsqq
..qdddcdddq
...qqqqqqq'

# Fire Opal
Set-Inks 'cbarw' '771828 bd2034 fd5526 ffad27 fffca0'
Stamp-Pixels 33 47 '
....qqqq
...qnnhsqqcc
..qnsnsddcrac
.qccssnsdcwrc
.cwrcssddcabc
.cracsdccdccdq
qcbcdscrawcdsq
qdsndcrwrrcnsq
qssddcaabbcsdq
.qddscabbcddq
..qdsdccdsdq
...qqdddddq
.....qqqqq'

Set-Inks 'qdsnh' '322432 4a3441 644856 84606a a77d7b'

# Petrified Slime
Set-Inks 'cbarw' '304724 537329 88b732 bdec54 f4ffa8'
Stamp-Pixels 1 63 '
.....cccc
...ccrwrrc
..crwwraarc
..crarrababc
.qcaabaabbcq
.qcabbabbcnsq
qsdcbbbccshnsq
qnsscccdsnsdsq
qssddsnssdccdq
qdnssdssdcwrq
.qdssddsdcbcq
..qdddddddqq
...qqqqqqq'

# Fairy Stone
Set-Inks 'cbarwf' '652455 a23c87 e172be ffa5ce fff1db cf9cff'
Stamp-Pixels 17 63 '
.......cc
......cwrc
...qqqcraccc
..qnhncbccwrc
.qnsdscdcabcq
.qsdccsndcnsq
qsdcrwcacdsnq
qscrafwracdsdq
qdcabfacbcsnsq
.qdcbabccnssq
.qddcccsddsdq
..qqdddddqqq
....qqqqq'

# Star Shards
Set-Inks 'cbarw' '391c68 632aa9 a249e4 f38aff fff5fd'
Stamp-Pixels 33 63 '
......cc
.....cwrc
.....crac
.c...crbc..c
cwc..cabc.cwc
crbcqcbcccrac
.cabcsndcabcq
.qccnhnsccsdq
qsnsdssdsndsdq
qssdcracssnsdq
qddcwbcddssdq
.qdcbcdsdddq
..qqdddqqqq
....qqq'
Save-Art 'veins'
