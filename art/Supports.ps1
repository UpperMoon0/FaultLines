# Original native-pixel artwork. The cell order is shared by the survey and HUD.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$colors=@{}
$keys='xzagbcdefhijklmnpqrstuvwy'
$values='21182e 3d2438 66313b 493954 9b4531 c66a35 e99a45 ffd276 fff5bf 272338 645477 8b80a1 b9bad2 e6f3f6 21415b 206c81 46bcbd 83f4da e94632 ff7933 ffbe24 7447ab a378ee efb7ff 774028'.Split(' ')
if ($keys.Length -ne $values.Length){throw "Palette"}
for($i=0;$i -lt $keys.Length;$i++){$colors[[string]$keys[$i]]=[Drawing.ColorTranslator]::FromHtml('#'+$values[$i])}
$colors['~']=[Drawing.Color]::FromArgb(95,15,10,32)
function Paint-Cell([int]$cell,[int]$left,[int]$top,[string]$pattern){
    foreach($line in $pattern.Split('/')){
        for($i=0;$i -lt $line.Length;$i++){
            $key=[string]$line[$i]
            if($key -eq '.'){continue}
            if(!$colors.ContainsKey($key) -or $left+$i -ge $size -or $top -ge $atlas.Height){throw "Invalid pixel at $cell $line"}
            $atlas.SetPixel($cell*$size+$left+$i,$top,$colors[$key])
        }
        $top++
    }
}
$size=16
$atlas=[Drawing.Bitmap]::new(304,16)
# A split pine header with iron straps, two knee braces and stone shoes.
Paint-Cell 0 0 0 '..xxxxxxxxxxxx../.xdeeegekddedcx./xkigddigcccdgijx/xjgcbcggbbbcgigx/.xdbazzzzzzzbcx./.xecdax..xabdcx./.xdaxdaxxabxbcx./.xcax.zxxz.xdcx./.xdax......xccx./.xcbx......xbcx./.xdax......xcax./.xkix......xjix./xljkgx....xkjigx/xigghx....xigghx/.xxxx......xxxx.'
# Forged iron with overlapping plates and brass rivets.
Paint-Cell 1 0 0 '....xxxxxxxx..../..xxkjkllkjjxx../.xkjggkiigggjkx./xkiegixxxxigegjx/xjgix......xgkix/xkix........xjgx/xjgx........xigx/xkix........xjgx/xjgx........xigx/xkigx......xjigx/xiegx......xiegx/xkgix......xjggx/xlkjjx....xkjjix/xigggh....xigggh/.xxxx......xxxx.'
# Cut topaz in a sprung steel cradle.
Paint-Cell 2 0 0 '......xxxx....../.....xefeex...../....xefftssx..../...xkdettrbkx.../...xjbtssbbix.../....xibbabix..../.....xkjjix...../....xkiggjix..../...xkgx..xigx.../..xkjx....xjix../.xkix......xigx./.xijx......xjgx./xjedix....xjedix/xigggx....xigggx/.xxxx......xxxx.'
# Gold tuning tines, raised violet lens, three-footed mount.
Paint-Cell 3 0 0 '.xx..........xx./xefx........xefx/xtcx...xx...xtcx/xebx..xwux..xebx/xdax.xwfvvx.xdax/xebx.xvuugx.xebx/.xdax.xgix.xadx./.xebbxxtdxxbdx../..xdeedtdeddcx../...xabcetcabx.../....xxxcbxxx..../.....xkijx....../....xettddx...../...xdbcbbcax..../...xxxxxxxxxx...'
# Iridium column with crystalline capital and turquoise inlay.
Paint-Cell 4 0 0 '....xx.xx.xx..../...xvkxwwxkvx.../..xlwuvvvvuvkx../.xkjjigkkgijjix./..xgigvuugigix../...xguvqpuigx.../....xvwpnugx..../....xvuqgugx..../....xwupmigx..../....xuvqgugx..../...xigvuuigix.../..xkjjgjjgjjix../.xvwvuuuuvvuuix./.xiggghhhgggggx./..xxxxxxxxxxxx..'
# Wire eyelet, amber bearing plate, fresh fracture and mineral glint.
Paint-Cell 5 3 9 '..xxxxxx../.xeffecdx./xedxxxxccx/xcbx..xabx/.xcdddcax./..xxxxxx..'
Paint-Cell 6 3 0 '..xxxxxx../.xdettdcx./xgccedbbgx/.xgxtsxgx./....xbx...'
# Ruptured stone, two offshoots and a separate cool, hollow lip.
Paint-Cell 7 2 2 '......ix/.....ixj/....gxk...x/.x..xrxxxg/..xxxsxj/...gxtx/...xrxixx/..ixzx..ix/.gxxi/...xi/...x'
Paint-Cell 16 2 2 '..x/..xxj/...xxi....x/...grx..xx/...ixsxxx/.xxxxtx/x...ixrx/.....gxxxi/......x..x/......xi/.....x'
Paint-Cell 17 2 2 '.......x/..x...ix/..xx..xx/..ixxxrx/....xtsxxxi/...xrx...jx/.xxxzx/x..ix/....xx/.....x'
Paint-Cell 18 2 3 '.....x/...xxxgg/..gxhhxxi/.ixhxxhhxg/gxhxgihhxx/.gxxhhxxi/..ikggkj/....jj'
Paint-Cell 8 2 0 '....p....../...xqx....p/...pqp...pfp/.xpqfqp...p/..xpqp...../...xqx...../....p......'
Paint-Cell 9 1 1 '....xxxxxx/...xkjllkkxx/..xkgigijkkjx/...xxdbxxxjkix/....xedx..xigx/...xedx....xgx/..xedx......x/.xdcx/xdcx/xax'
# Broken basalt with iridium points.
Paint-Cell 10 0 2 '......xx......../..xx.xwux...xx../.xwuxxfvvx.xqpx./.xvuxkwuvxxqpnx./..xvuivugxupmx../.xguijgggipggxx./xijkggijgigmigix/xggghggigghhgghx/.xxxxxxxxxxxxxx.'
Paint-Cell 11 1 1 '.....xxxx...../....xteetx..../...xtdffctx.../..xtsxllxctx../..xdtxllxtcx../.xdttxggxttcx./xsttttbbttttsx/xttttxffxtttsx/xsrrrsrrrssrrx/.xxxxxxxxxxxx.'
# Broken corner glints for placement previews.
foreach($n in 12,13){
    $v=if($n -eq 12){'s'}else{'p'}
    $lit=if($n -eq 12){'e'}else{'q'}
    foreach($x in 0,15){foreach($y in 0,15){
        $dx=if($x){-1}else{1};$dy=if($y){-1}else{1}
        Paint-Cell $n ($x+$dx) ($y+$dy) $lit
        foreach($d in 2,3){Paint-Cell $n ($x+$dx*$d) $y $v;Paint-Cell $n $x ($y+$dy*$d) $v}
    }}
}
Paint-Cell 14 2 0 '.....xx...../...xxkjxx.../..xkjllkix../.xkjjkjjigx./xigiggggigix/.xxxxxxxxxx./...xsrrx..../....xrx...../.....x......'
Paint-Cell 15 1 1 '..e.........p./.efe.......pfp/..e....q....p./......qfq...../.......q......'
$atlas.Save((Join-Path $PSScriptRoot '../assets/supports.png'),[Drawing.Imaging.ImageFormat]::Png)
$atlas.Dispose()

# Open carpenter's supply box. Cut planks, rolled plan, iron corners and a brass clasp.
$size=20
$atlas=[Drawing.Bitmap]::new(20,22)
Paint-Cell 0 0 0 '....xxx............./...xeddx....xxx...../...xdecx...xefdxx.../...xcdbxx..xeccbx.../..xxcdaxedxxcbaxx.../..xedcaxdcxcbaxtxx../.xxddcaxcbxbaxtedbx./.xabcbaxcaxaxdbbax../xkixabaxbaxxcbbaxgix/xjghxxxxxxxzaxxhhgix/xkjgedddddddeddcgkjx/xigacbcbbcabcbcbagix/xlkigzzxxxxxxzzgikkx/xjgxdedxteedxddcxijx/xigxcbaxdxxcxcbbxggx/xkixzabxcttbxabaxjix/xjgxdddcxxxxccbcxigx/xigxcbbacbcbbcbaxggx/xkjigzzzzazzzzggijkx/.xigghhhzzhhhhgggix./~.xxxxxxxxxxxxxxxx.~/..~~~~~~~~~~~~~~~~..'
# A tied roll of blue linen tucked in on the right.
Paint-Cell 0 11 2 '...xxx../..xkllx./.xkpqqpx/.xqnmmpx/xpnmmpnx/xngkkgx./xgghhx..'
Paint-Cell 0 4 5 'edc/byg/cbb'
Paint-Cell 0 4 13 'edd/ccb/baz'
$atlas.Save((Join-Path $PSScriptRoot '../assets/supply-crate.png'),[Drawing.Imaging.ImageFormat]::Png)
$atlas.Dispose()
