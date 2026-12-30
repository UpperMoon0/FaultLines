Add-Type -AssemblyName System.Drawing
$ErrorActionPreference='Stop'
$pal=@{}
function Set-Inks($letters,$colors){
    $i=0
    foreach($hex in $colors.Split(' ')){
        $pal[[string]$letters[$i++]]=[Drawing.ColorTranslator]::FromHtml("#$hex")
    }
}
Set-Inks 'kbcdoywqsnitvfg' '25172e 50243a 963a31 c96031 f49138 ffce68 fffbe1 3d3558 61577a 9893aa d0dcde 296174 3fa69b 84efd1 f75227'
function Stamp-Pixels($x,$bottom,$grid) {
    $rows=$grid.Trim().Split([char]10)
    for($j=0;$j -lt $rows.Count;$j++){
        $row=$rows[$j].Trim()
        if($row.Length -gt 16){throw $row}
        for($i=0;$i -lt $row.Length;$i++){
            $letter=[string]$row[$i]
            if($letter -ne '.'){
                if(!$pal.ContainsKey($letter)){throw $letter}
                $b.SetPixel($x+$i,$bottom-$rows.Count+$j,$pal[$letter])
            }
        }
    }
}
function Save-Art($name){
    $b.Save((Join-Path $PSScriptRoot "../assets/$name.png"),[Drawing.Imaging.ImageFormat]::Png)
    $b.Dispose()
}
