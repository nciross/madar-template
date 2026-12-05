#Requires -Version 7
# Generates apps with easy and awkward names, then builds and tests them.
param([string[]] $Names = @('LeavePlanner', 'leave-planner', '3d-tools'),
  [ValidateSet('test', 'prod')] [string[]] $Environments = @('test', 'prod'))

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
  foreach ($index in 0..($Names.Count - 1)) {
    $name = $Names[$index]
    $environment = $Environments[$index % $Environments.Count]
    Write-Host "== $name ($environment)"
    $app = Join-Path $work $name
    $gitops = "$app-gitops"
    dotnet new madar-app -n $name -o $app --environment $environment --debug:custom-hive $hive | Out-Null
    dotnet new madar-gitops -n $name -o $gitops --environment $environment --debug:custom-hive $hive | Out-Null

    $left = Get-ChildItem $app, $gitops -Recurse -File -Force |
      Select-String -CaseSensitive -Pattern 'MadarApp', 'madar_app_schema', 'madar-app-resource', 'madar-target-env', 'MADAR_APP_DESCRIPTION'
    if ($left) { throw "Placeholders left:`n$($left -join "`n")" }

    Push-Location $app
    try { dotnet test } finally { Pop-Location }

    Push-Location (Join-Path $app 'src/web')
    try {
      bun install --frozen-lockfile
      bun run lint
      bun test
      bun run build
      bun run preview (Join-Path $work "$name-preview") (Join-Path $work "$name-preview-page")
      if (-not (Test-Path (Join-Path $work "$name-preview/screens.js"))) { throw "No preview screens for $name" }
    } finally { Pop-Location }

    az bicep build --file (Join-Path $gitops 'main.bicep') --stdout | Out-Null
    az bicep build-params --file (Join-Path $gitops "environments/$environment.bicepparam") --stdout | Out-Null

    if ($index -eq 0) {
      $previewHost = Get-ChildItem (Join-Path $app 'src') -Filter '*.PreviewHost.csproj' -Recurse | Select-Object -First 1
      $server = Join-Path $work 'server'
      dotnet publish $previewHost.FullName --configuration Release --output $server | Out-Null
      $package = Join-Path $work 'server.zip'
      Compress-Archive -Path (Join-Path $server '*') -DestinationPath $package
    }
  }

  # The preview runner starts the first app's server package on a fresh database and serves its sample data.
  $engine = (Get-Command docker, podman -ErrorAction SilentlyContinue | Select-Object -First 1).Name
  if (-not $engine) { throw 'The preview runner check needs Docker or Podman.' }
  Write-Host "== preview runner ($engine)"
  & $engine build --quiet --tag madar-runner:verify --file "$PSScriptRoot/runner/Dockerfile" "$PSScriptRoot/runner" | Out-Null
  $container = & $engine run --detach --publish 127.0.0.1:18080:8080 madar-runner:verify
  try {
    $runner = 'http://127.0.0.1:18080'
    $health = $null
    foreach ($attempt in 1..60) {
      try { $health = Invoke-RestMethod "$runner/health"; break } catch { Start-Sleep -Seconds 1 }
    }
    if ($health.state -ne 'Empty') { throw "The runner did not start: $($health | ConvertTo-Json -Compress)" }

    Invoke-RestMethod -Method Put -Uri "$runner/package" -InFile $package -ContentType 'application/zip' | Out-Null
    foreach ($attempt in 1..120) {
      $health = Invoke-RestMethod "$runner/health"
      if ($health.state -ne 'Starting') { break }
      Start-Sleep -Seconds 1
    }
    if ($health.state -ne 'Ready') { throw "The app did not start in the runner: $($health | ConvertTo-Json -Compress)" }

    $notes = @(Invoke-RestMethod "$runner/app/api/notes")
    if ($notes.Count -eq 0) { throw 'The runner served no sample data.' }
  } finally {
    & $engine rm --force $container | Out-Null
  }
} finally {
  Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}
Write-Host 'Template verified.'
