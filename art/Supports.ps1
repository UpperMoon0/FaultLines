# Original 16px overlay art. Rebuild on Windows with pwsh -File art/Supports.ps1
Add-Type -AssemblyName System.Drawing
$colors = @{}
$keys = 'xabcdfgijkmnpqrstuvw'
$values = '321d32 713739 b75c34 ef9e4c ffda89 fffad8 493852 78627b a097ac d7d8dc 215063 36989b 72e6cb ab372f ff6837 ffd334 8852bb cf90f2 557239 9bd751'.Split(' ')
for($i=0;$i -lt $keys.Length;$i++){$colors[[string]$keys[$i]]=[Drawing.ColorTranslator]::FromHtml('#'+$values[$i])}
$atlas=[Drawing.Bitmap]::new(256,16)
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
# Rough-hewn timber trestle
Paint-Cell 0 0 1 '.xxxxxxxxxxxxxx./xcdccddccccdcdcx/xbabbcbbabbbabax/.xaxxxxxxxxxxax./.xdabx....xbacx./.xcbxab..baxbcx./.xbax.xbbx.xabx./.xcbx.xcax.xbcx./.xcbxabxxbaxbcx./.xbabx....xbabx./.xgix......xigx./xjkgix....xjkgix/xxxxxx....xxxxxx'
# Riveted steel arch
Paint-Cell 1 0 1 '...xxxxxxxxxx.../..xjkkjjkjjjix../.xfjgggiigggjkx./xkjgxxxxxxxxijkx/xjgx........xigx/xkgx........xjgx/xigx........xigx/xjgx........xigx/xigx........xggx/xkjix......xjjix/xgfgx......xgfgx/xiiigx....xiiiix/xxxxxx....xxxxxx'
# Faceted topaz held in three prongs
Paint-Cell 2 0 1 '......xxxx....../.....xdfsfx...../....xdffsscx..../...xscdsrrbcx.../...xgcsrrcbgx.../....xgcbagx...../.....xjkgx....../.....xgkgx....../....xijgkix...../...xjigx.xjix..../..xkgx...xjkx.../.xjgx.....xijx../xiggx.....xggix./xxxxx.....xxxxx.'
# Tuning fork with resonant purple lens
Paint-Cell 3 0 0 '.xx..........xx./xdfx........xdfx/xscx........xscx/xdbx..xxxx..xdbx/xscx.xtfutx.xsbx/xdbx.xtuugx.xdbx/.xscx.xggx.xscx./.xdbax.xx.xabdx./..xssbxxxxbssx../...xbddssdsbx.../....xxbccbxx..../......xsbx....../.....xdsbcx...../....xdfssbcx..../...xbbccccbbx.../...xxxxxxxxxx...'
# Banded iridium column
Paint-Cell 4 0 0 '..xxxxxxxxxxxx../.xfjktuuuttkjix./..xigggggggigx../...xxuuuttgxx.../....xtutugx...../....xtgpugx...../....xtupugx...../....xugfugx...../....xtupugx...../....xtgpugx...../....xtutugx...../...xjkuuutix..../..xigggggggix.../.xkjtuttuuttix../.xiggggggggggx../.xxxxxxxxxxxxx..'
# Copper cable ferrule, weight, fracture, pocket, survey hammer, twin crystals
Paint-Cell 5 3 9 '.xxxxxxxx./xdfccddbbx/xbcxxxxcbx/xdcxxxxdbx/xbbccccbax/.xxxxxxxx.'
Paint-Cell 6 3 0 '.xxxxxxxx./xdddddddcx/xabbbbbax./.xxcxxcxx./..xbxxbx../..xx..xx..'
Paint-Cell 7 3 1 '.......xx/......xrx/.....xrx/....xrx/...xsrxxx/..xrrrrx/..xxxrx/...xrx/..xrx/.xrx/xrx/xx'
Paint-Cell 8 3 0 '....xx..../...xpx...x/..xpppx.xp/xppffppx.x/.xxppxx.../...xpx..../....x.....'
Paint-Cell 9 0 0 '.....xxxx......./....xjkijxx...../...xjjggikjx..../....xgxxgkjix.../......xbaxgkix../.....xdcx.xgjx../....xdcx...xgx../...xdcx.....xx../..xdcx........../.xdcx.........../xibx............/xgx............./.x..............'
Paint-Cell 10 0 0 '....xx........../...xppx....x..../..xpfpnx..xpx.../..xpppnx.xfpnx../..xpnnmx.xppnx../..xpnmmxxpnmmx../.xgmgggmgmmggix./xigggjggigggggix/xxxxxxxxxxxxxxxx'
Paint-Cell 11 1 0 '.....xxxx...../....xddddx..../....xbssbx..../...xbssssbx.../..xbssffssbx../.xbsssffsssbx./xbssssbbssssbx/xbssssffssssbx/.xxxxxxxxxxxx.'
Paint-Cell 12 0 0 'xsssx......xsssx/xs............sx/x..............x/././././././././././x..............x/xs............sx/xsssx......xsssx'
Paint-Cell 13 0 0 'xpppx......xpppx/xp............px/x..............x/././././././././././x..............x/xp............px/xpppx......xpppx'
Paint-Cell 14 3 0 '...xxxx.../..xkfjix../.xjiiigix./xigggggggx/xxxxxxxxxx/..xrrrx.../...xrx..../....x.....'
Paint-Cell 15 1 1 '..x........x../.xfx......xdx./..x...x....x../.....xfx....../......x.......'
$atlas.Save((Join-Path $PSScriptRoot '../assets/supports.png'),[Drawing.Imaging.ImageFormat]::Png)
$atlas.Dispose()
