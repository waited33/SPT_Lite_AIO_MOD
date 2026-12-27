$dirs = @('48982', '489821')
foreach ($d in $dirs) {
    $base = "E:\SPT-AK\Client.1.3.5.1.$d\SPT_Runtime"
    foreach ($name in @('SPT.Server.dll', 'SPTarkov.Server.Core.dll', 'SPTarkov.Common.dll', 'SPTarkov.DI.dll', 'SemanticVersioning.dll')) {
        $p = Join-Path $base $name
        if (Test-Path $p) {
            $v = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($p)
            Write-Output "$d $name Product=$($v.ProductVersion) File=$($v.FileVersion)"
        } else {
            Write-Output "$d $name MISSING"
        }
    }
}
