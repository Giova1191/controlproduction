$file = "ProductionClient\DbConfig.cs"
if (Test-Path $file) {
    $content = Get-Content $file -Raw
    if ($content -match 'AppVersion = \"v(\d+)\.(\d+)\.(\d+)\";') {
        $major = $Matches[1]
        $minor = $Matches[2]
        $patch = [int]$Matches[3] + 1
        $newVer = "v$major.$minor.$patch"
        $cleanVer = "$major.$minor.$patch"
        $content = $content -replace 'AppVersion = \"v\d+\.\d+\.\d+\";', "AppVersion = `"$newVer`";"
        Set-Content $file $content -NoNewline
        Write-Output "$newVer,$cleanVer"
    } else {
        Write-Output "v2.0.0,2.0.0"
    }
} else {
    Write-Output "v2.0.0,2.0.0"
}
