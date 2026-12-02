#Requires -Version 7
# Generates apps with easy and awkward names, then builds and tests them.
param([string[]] $Names = @('LeavePlanner', 'leave-planner', '3d-tools'))

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$version = (Get-Content "$PSScriptRoot/VERSION").Trim()
foreach ($kind in 'app', 'gitops') {
  $stamped = (Get-Content "$PSScriptRoot/$kind/.madar/template.json" | ConvertFrom-Json).templateVersion
  if ($stamped -ne $version) { throw "$kind is stamped $stamped but VERSION is $version" }
}

$work = Join-Path ([IO.Path]::GetTempPath()) "madar-template-$([guid]::NewGuid().ToString('N'))"
$hive = Join-Path $work 'hive'
New-Item -ItemType Directory $work | Out-Null

try {
  dotnet new install $PSScriptRoot --debug:custom-hive $hive | Out-Null
  foreach ($name in $Names) {
    Write-Host "== $name"
    $app = Join-Path $work $name
    $gitops = "$app-gitops"
    dotnet new madar-app -n $name -o $app --debug:custom-hive $hive | Out-Null
    dotnet new madar-gitops -n $name -o $gitops --debug:custom-hive $hive | Out-Null

    $left = Get-ChildItem $app, $gitops -Recurse -File -Force |
      Select-String -CaseSensitive -Pattern 'MadarApp', 'madar_app_schema', 'madar-app-resource', 'MADAR_APP_DESCRIPTION'
    if ($left) { throw "Placeholders left:`n$($left -join "`n")" }

    Push-Location $app
    try { dotnet test } finally { Pop-Location }

    Push-Location (Join-Path $app 'src/web')
    try {
      bun install --frozen-lockfile
      bun run lint
      bun test
      bun run build
    } finally { Pop-Location }

    az bicep build --file (Join-Path $gitops 'main.bicep') --stdout | Out-Null
    az bicep build-params --file (Join-Path $gitops 'environments/test.bicepparam') --stdout | Out-Null
  }
} finally {
  Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}
Write-Host 'Template verified.'
