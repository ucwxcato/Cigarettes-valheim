# Deploys the DLL to the Gale profile, and with -Servers to test1 and test2. Checks each hash.
# Server addresses come from scripts/servers.local.json, which is git-ignored. See servers.example.json.
# Never restarts anything. A new DLL loads when the game or server restarts.
param(
    [Parameter(Mandatory = $true)][string]$DllPath,
    [string]$GaleProfile = "$env:APPDATA\com.kesomannen.gale\valheim\profiles\Cigarettes",
    [switch]$Servers
)
$ErrorActionPreference = 'Stop'
$mod = 'CigarettesWithBuffs'
$hash = (Get-FileHash $DllPath -Algorithm SHA256).Hash.ToLower()
$failed = @()

$plugins = Join-Path $GaleProfile 'BepInEx\plugins'
if (-not (Test-Path -LiteralPath $plugins)) {
    Write-Warning "NOT deployed: no Gale profile at $GaleProfile. Create it in Gale, install BepInExPack, then build again."
    $failed += 'Gale'
} else {
    try {
        $dir = Join-Path $plugins $mod
        New-Item -ItemType Directory -Force $dir | Out-Null
        $dest = Join-Path $dir "$mod.dll"
        Copy-Item -LiteralPath $DllPath -Destination $dest -Force
        if ((Get-FileHash $dest -Algorithm SHA256).Hash.ToLower() -ne $hash) { throw 'Hash mismatch' }
        Write-Host "OK   Gale profile: $dest"
    } catch { Write-Warning "FAIL Gale profile (is Valheim running?): $_"; $failed += 'Gale' }
}

if ($Servers) {
    $configPath = Join-Path $PSScriptRoot 'servers.local.json'
    if (-not (Test-Path -LiteralPath $configPath)) { throw "Missing $configPath. Copy servers.example.json to that name and fill it in." }
    $config = Get-Content -LiteralPath $configPath -Raw | ConvertFrom-Json
    $sshHost = $config.sshHost
    $owner, $group = $config.fileOwner -split ':'
    foreach ($server in $config.servers.PSObject.Properties) {
        $name = $server.Name
        try {
            # Upload to a temporary name and rename, so a running server's DLL is not overwritten in place.
            $dir = "$($config.pluginsPath.Replace('{id}', $server.Value))/$mod"
            ssh -o BatchMode=yes -o ConnectTimeout=15 $sshHost "install -d -o $owner -g $group -m 2770 $dir"
            if ($LASTEXITCODE -ne 0) { throw 'Could not create the plugin folder' }
            scp -q -o BatchMode=yes -o ConnectTimeout=15 $DllPath "${sshHost}:$dir/$mod.dll.new"
            if ($LASTEXITCODE -ne 0) { throw 'Upload failed' }
            $remote = ssh -o BatchMode=yes -o ConnectTimeout=15 $sshHost "cd $dir && chown ${owner}:$group $mod.dll.new && chmod 660 $mod.dll.new && mv -f $mod.dll.new $mod.dll && sha256sum $mod.dll"
            if ($LASTEXITCODE -ne 0 -or -not "$remote".StartsWith($hash)) { throw 'Hash mismatch' }
            Write-Host "OK   $name"
        } catch { Write-Warning "FAIL ${name}: $_"; $failed += $name }
    }
}
if ($failed.Count -gt 0) { Write-Warning "Build is fine, but NOT deployed to: $($failed -join ', ')" }
