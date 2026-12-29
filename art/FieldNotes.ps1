# Field note icons in journal order before sorting. Run with pwsh -File art/FieldNotes.ps1
Add-Type -AssemblyName System.Drawing
$colors = @{}
$keys = 'xabcdfgijkmnpqrstuvw'
$values = '321d32 713739 b75c34 ef9e4c ffda89 fffad8 493852 78627b a097ac d7d8dc 215063 36989b 72e6cb ab372f ff6837 ffd334 8852bb cf90f2 557239 9bd751'.Split(' ')
for($i=0;$i -lt $keys.Length;$i++){$colors[[string]$keys[$i]]=[Drawing.ColorTranslator]::FromHtml('#'+$values[$i])}
$atlas=[Drawing.Bitmap]::new(336,16)
function Paint-Cell([int]$cell,[int]$left,[int]$top,[string]$pattern) {
  foreach($line in $pattern.Split('/')){
    for($i=0;$i -lt $line.Length;$i++){
      $c=[string]$line[$i]
      if($c -eq '.'){continue}
      if($left+$i -ge 16 -or $top -ge 16){throw "Overflow $cell"}
      $atlas.SetPixel($cell*16+$left+$i,$top,$colors[$c])
    }
    $top++
  }
}
$colors["e"]=[Drawing.ColorTranslator]::FromHtml("#adfffa")
$colors["l"]=[Drawing.ColorTranslator]::FromHtml("#ff9aac")
$colors["v"]=[Drawing.ColorTranslator]::FromHtml("#56328e")
# Upper Faults
Paint-Cell 0 0 0 '......xxxxxx..../...xxxkjjjqrx.../..xjjjiigqsrx.../.xjiigggqsrigx../.xjggxxqssrrrx../xigxxxgrrrsrggx./xggxcbgxcsrxxgx./xigxcdccqrxxggx./xigxcbxxrbxxxgx./xggxcdccdbxxxgx./xgiicbxxcbxxigx./xgigcdccdbxxigx./xgggcbxxcbxggggx/xggxbaggbaxxxggx/.xx.xxxxxx...xx./................'
# Stability
Paint-Cell 1 0 0 '.....xxxxx....../....xjjjjjx...../...xjjxxxjjx..../..xjxxkkkxxjx.../.xjxwwkdkrrxjx../xjjwnkkkkkrrjjx./xjxwknkkkkkrxjx./xjxkkknfkkkkxjx./xjxkkkgggkkkxjx./xjjxkkkgkkkxjjx./xgjxkkkkkkkxjgx./.xgjxgiiigxjgx../..xgjjxxxjjgx.../...xgjjjjjgx..../....xgggggx...../.....xxxxx......'
# Prospecting
Paint-Cell 2 0 0 '.....xxx......../...xxbbbxx....../..xbbsssbbx...../.xbsseepssbx..../.xbsefppnsbx..../xbseffpnnmsbx.../xbseppnnnmsbx.../xbspnnnnnmsbx.../.xbsnnnmmsbx..../.xbssmmmsjkxx.../..xbbsssbijbax../...xxbbbxxacbax./.....xxx..xacbax/...........xabax/............xax./.............x..'
# Copper links
Paint-Cell 3 0 0 '......xxxxxxxx../....xxxbbbbbbxx./...xxbcddffddbxx/..xxbcbbxxxxxbcx/.xxbcxxxxbcdbxbx/xxbcxxxxbdbxxbcx/xxbxxxxbdbxxbcxx/xxbxcxbdbxxbcxx./xxbxxbdbxxbcxx../xxbcbdbxxbcxx.../.xxbbcbbbcxxx.../..xxxxxxxxbbxx../...xxxxxxxxjixx./.........xxigxx./..........xxxx../...........xx...'
# Pressure mining
Paint-Cell 4 0 0 '.....xxxxx....../....xqsssrx...../....xqdddrx...../....xqsssrx...../....xrrsrrx...../...xxxrsrjxx..../..xkkkjrjiigx.../.xkjjjiiiigggx../xjjiiiggiiiiggx./xjiiggnnppniggx./xiiignpffpnngxx./xiignpppnmmnxxx./xgggxnmmmmmxgxx./.xxxxgmmmmggxx../..xxxxxxxxxxx.../...xxxxxxxxx....'
# Deep survey
Paint-Cell 5 0 0 '.xxxx......xxxx./xjjjix.x..xjjiix/xgggiixaxxiiggxx/.xxggggaxgggxxx./...xxxxaxxxxx.../.....xxaxxx...../......xax......./.....xcdcx....../.xx.xbfsdbx..xx./xgnxxbsscbx.xngx/xggnxxbnbx.xnggx/.xggnxbpbxxnggx./..xggnxpxxnggx../...xggnnnnggx.../....xxxxxxxx..../................'
# Under strain
Paint-Cell 6 0 0 '.......x......../......xfx...x.../.....xfepx.xsx../....xfeepnxsfsx./...xxfddssxxsx../..xexssrqqx.x.../.xeferqutuxx..../..xekuuteeigx.../.xkjjettnngggx../xjjiiitttiiiggx./xjiigggiiggiggx./xiiigggiiggggxx./xiiggggggggxxxx./xgggxxggxxxxgxx./.xxxxgggggggxx../..xxxxxxxxxxx...'
# Rich veins
Paint-Cell 7 0 0 '................/...x............/..xsx.xxxx....../.xsfsxkkjjxx..../..xskkjjcdfcx.../.xkjjjccdfbggx../xjjiicfssbiiggx./xjicdssbbccdcgx./xicfsbbiibsbgxx./xcdsbggcdcgxsxx./xbsbxxgbcxxsfsx./.xxxxgggggggsx../..xxxxxxxxxxx.../...xxxxxxxxx..../................/................'
# Hollow ground
Paint-Cell 8 0 0 '................/................/......xxxx....../...xxxkkrjxx..../..xkkkjrjiigx.../.xkjjjrrrjgggx../xjjjgggrgggiggx./xjjgxxrxxxxgggx./xigxxxxxxxxxgxx./xiggxxxxxxxxgxx./xggggxxxxxxggxx./.xxxigggggggxx../..xxxxxxxxxxx.../...xxxxxxxxx..../................/................'
# Crystal resonance
Paint-Cell 9 0 0 '........x......./.......xux....../......xufux...../...x...xux.x..../..xpx.xfutxpx.../.xpxexfuutvepx../xpx.xxfuttvxxpx./.xpxexfuttvepx../..xpxxuttvvpx.../...x.xutvvgx..../.....xtvvggx..../......xgggx...../.......xxx....../................/................/................'
# Aftershocks
Paint-Cell 10 0 0 '................/......x........./.....xqx......../.....xsx...x..../....xrsx..xrx.../.xxxxssx.xrsxxx./xsssrssxxrsrsssx/xiixrisxxsxijkjx/xgggqgsxrsjiiigx/.xxgggsrqgggggx./...xxxssxxxxxx../.....xsqx......./.....xrx......../......x........./................/................'
# Brittle stone
Paint-Cell 11 0 0 '................/.......x......../.xx...xxxx....../xjkxxxkqxjxx..../xgxkkkxqjiigx.../.xkjjxqiixxggx../xjjiixqxxriiggx./xjiixxsrxxgiggx./xiixqrsqxxxggxx./xiiggqxgrqxxxxx./xgggqxggxqxxgxx./.xxqxgggxqggxx../..xxxxxxxxxxijx./...xxxxxxxxxgx../............x.../................'
# Fault pressure
Paint-Cell 12 0 0 '..xxxxxxxxxxxx../.xkkkkjjiijjjjx./.xjiiiiggiiiggx./.xggggggggggggx./..xxxxxxxxxxxx../....xqsssrx...../....xqdddrx...../....xrrsrrx...../.....xrsrx....../.....xxrxx....../..xxxjjjjjxxx.../.xjjjiigggiijx../xiiiggxxxgggiix./xggxxxxxxxxxggx./.xxxxx...xxxxx../................'
# Compressed pockets
Paint-Cell 13 0 0 '................/............x.../......xxxx.xex../...xxxkkjjxefex./..xkkkjejiigex../.xkjjjefennggx../xjjiinpeeeenggx./xjiinpeffppnmgx./xiiinppppnnmmxx./xiiggnnnnmmmxxx./xgggxxmmmmmxgxx./.xxxxgggggggxx../..xxxxxxxxxxx.../...xxxxxxxxx..../................/................'
# Pristine
Paint-Cell 14 0 0 '................/...........x..../...x......xsx.../..xsx....xsfsx../.xsfsxx...xsx.../..xsxffxx..x..../...xfeeppx....../..xfefeeppx...../..xfpppnnmxx..../...xepnnmmxex.../....xpnmxxefex../.....xmx..xex.../....xxxxxx.x..../...xgnnnngx...../....xxxxxx....../................'
# Delicate
Paint-Cell 15 0 0 '................/.......x......../...x..xlx...x.../..xuxxlflxxxux../.xufutxlxxtufux./xuuuuutxxtuuuuux/xuttvvffxtvvttux/.xvtvfllrrvvtvx./..xvflfllrrvvx../...xfrrrqqaxx.../....xlrqqaax..../.....xrqaxx...../......xax......./.......x......../................/................'
# Resonant
Paint-Cell 16 0 0 '........x......./.......xfx....../......xfutx...../.....xfuutvx..../....xxfuttvx..../...xfxfuttvx..../..xfeputtvvfx.../.xfeepntvvfepx../.xfeppnvvfeepnx./.xfeppnggfeppnx./.xeppffuuteppnx./.xepnuttvvppnnx./.xpnnmvvvepnnmx./..xmmmxxxpnnmmx./...xxx...xmmmx../..........xxx...'
# Massive
Paint-Cell 17 0 0 '................/......xxxx....../...xxxkkjjxx..../..xkkkjjjiigx.../.xkjjjiiiigggx../xjjiiiggiiiiggx./xjiigcccccciggx./xiiccdfssccbbxx./xicdsskjicbbbxx./xjbccbigjbbbagx./xjaaaagggaaaagx./xiiigggiiggggxx./xiiggggggggxxxx./xgggxxggxxxxgxx./.xxxxgggggggxx../..xxxxxxxxxxx...'
# Unstable
Paint-Cell 18 0 0 '................/..x...xxxx....../.xrxxxqqqqx...../xrfrqsssssrx..../.xrqsdrrqrrrx.../.xqsqrqqsrqrqx../.xrqqqqsrqqqqx../xqqqqqssrrrqqqx./xqqqqrrrsrqqqqx./.xaqaqqsrqqaxx../.xaaaqqraaaxxsx./..xaaaraaaxxsfsx/...xxxxxxx..xsx./.............x../................/................'
# Pressurized
Paint-Cell 19 0 0 '..xxxxxxxxxxx.../.xiiikkkkjiiix../.xgiiiiiiiiigx../..xgggggggggx.../...xxxxxxxxx..../...x.xffxx..x.../..xrxfeeppxxrx../.xxsrefeepprsxx./xqsssrppnnrsssqx/.xxsrepnnmmrsxx./..xrxxpnmxxxrx../...xxxxmxxxxx.../..xgggggggggx.../.xiiijjjjjiiix../..xxxxxxxxxxx.../................'
# Twin
Paint-Cell 20 0 0 '..........x...../....x....xsx..../...xfx..xsfsx.../..xfepx..xsx..../.xfeepnx..xfx.../.xfeppnx.xfepx../.xfeppnxxfeepnx./.xeppnnxxfeppnx./.xepnnmxxfeppnx./.xpnnmmxxeppnnx./..xmmmxxxepnnmx./..xgijjggpngggx./.xijigggiijjigx./xgggggxgggggggx./.xxxxxxxxxxxxx../................'
$atlas.Save((Join-Path $PSScriptRoot '../assets/field-notes.png'),[Drawing.Imaging.ImageFormat]::Png)
$atlas.Dispose()
