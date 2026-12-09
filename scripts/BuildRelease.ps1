# 배포 폴더(bin\Release)를 만들고, -Package를 주면 bin\KoiKoiKoreanPatcher_vYYMMDD.zip 도 만든다.
#   pwsh -File scripts\BuildRelease.ps1 [-Version v261208] [-Package]
param([string]$Version, [switch]$Package)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$projectRoot = Split-Path -Parent ([IO.Path]::GetFullPath($PSScriptRoot))
$binRoot = Join-Path $projectRoot 'bin'
$outputRoot = Join-Path $binRoot 'Release'
$assetsOut = Join-Path $outputRoot 'Assets'
$dataOut = Join-Path $assetsOut 'data'
$docsOut = Join-Path $outputRoot 'docs'
$releaseDocs = Join-Path $projectRoot 'docs'

if (-not $Version) { $Version = 'v' + [DateTimeOffset]::UtcNow.ToOffset([TimeSpan]::FromHours(9)).ToString('yyMMdd') }
if ($Version -notmatch '^v\d{6}$') { throw "Version must look like v261208: $Version" }

# 배포 폴더에 넣는 사용방법.txt 내용 (README.md와는 따로 관리)
$UsageText = @'
[준비물]

1) Steam판 「恋来い温泉物語VR」 (VR판·Non-VR판 모두 지원)
2) (선택) 성인 DLC (https://koi2onsen.com/download/)


[사용방법]

1) 게임을 끄고, 압축을 푼 폴더의 KoiKoiKoreanPatcher.exe를 실행합니다.
2) 게임 폴더를 확인하고(자동 검색), 설치할 판을 고릅니다.
3) [한글패치 설치]를 누릅니다. 지울 때는 [한글패치 제거]를 누릅니다.


[옵션]

- 가림 마크 제거
- 대사창 높이·글꼴·줄 간격


[면책조항]

본 프로젝트는 비영리 목적의 팬 번역 프로젝트이며, 원작의 저작권은 해당 권리자에게 있습니다.

본 프로젝트는 게임 데이터, 실행 파일 또는 기타 저작권이 있는 원본 데이터를 포함하거나 배포하지 않습니다.

패치를 사용하려면 사용자가 합법적으로 취득한 원본 게임이 필요합니다.

프로젝트 운영자는 본 패치의 사용으로 인해 발생하는 어떠한 손해나 문제에 대해서도 책임을 지지 않습니다.

권리자의 요청이 있을 경우 본 프로젝트는 관련 자료의 공개를 중단하거나 삭제하는 등 필요한 조치를 취할 수 있습니다.


[라이선스]

이 프로그램은 MIT License를 따릅니다. 자세한 내용은 docs\LICENSE.txt 파일을 참고해 주세요.

Copyright (c) 2026 Gideon

이 프로그램은 아래 서드 파티 구성요소를 포함하고 있으며, 각 구성요소는 해당 저작권자의 라이선스를 따릅니다.

- Mono.Cecil (게임 파일 패치): Copyright (c) 2008 - 2015 Jb Evain, Copyright (c) 2008 - 2011 Novell, Inc., MIT License

각 구성요소의 라이선스 전문은 docs\THIRD_PARTY_NOTICES.txt 파일을 참고해 주세요.
'@

function Remove-GeneratedDirectory {
    param([string]$Path, [string]$ExpectedParent)
    if (-not (Test-Path -LiteralPath $Path)) { return }
    $resolved = (Resolve-Path -LiteralPath $Path).Path
    $parent = [IO.Path]::GetFullPath($ExpectedParent)
    if (-not $resolved.StartsWith($parent + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to remove an unexpected directory: $resolved"
    }
    Remove-Item -LiteralPath $resolved -Recurse -Force
}

function Get-InfoVersion([string]$Path) {
    return [Diagnostics.FileVersionInfo]::GetVersionInfo($Path).ProductVersion
}

# 1) 빌드 (게임 안 코드와 패처가 같은 버전을 갖는다)
Write-Output "Building $Version ..."
& dotnet build (Join-Path $projectRoot 'src\KoiKoiKR\KoiKoiKR.csproj') -c Release --nologo -v q "-p:PatchVersion=$Version"
if ($LASTEXITCODE -ne 0) { throw 'KoiKoiKR build failed.' }
& dotnet build (Join-Path $projectRoot 'src\Patcher.Gui\Patcher.Gui.csproj') -c Release --nologo -v q "-p:PatchVersion=$Version"
if ($LASTEXITCODE -ne 0) { throw 'Patcher.Gui build failed.' }
$modDll = Join-Path $projectRoot 'src\KoiKoiKR\bin\Release\net472\KoiKoiKR.dll'
$guiDir = Join-Path $projectRoot 'src\Patcher.Gui\bin\Release\net48'

# 2) 배포 폴더 구성 (매번 새로)
Remove-GeneratedDirectory $outputRoot $binRoot
foreach ($directory in @($outputRoot, $assetsOut, $dataOut, $docsOut)) {
    New-Item -ItemType Directory -Path $directory -Force | Out-Null
}
Copy-Item -LiteralPath (Join-Path $guiDir 'KoiKoiKoreanPatcher.exe') -Destination $outputRoot
Copy-Item -LiteralPath (Join-Path $guiDir 'KoiKoiKoreanPatcher.exe.config') -Destination $outputRoot
Copy-Item -LiteralPath $modDll -Destination $assetsOut
foreach ($name in @('ko_scenario.json', 'ko_names.json', 'ko_tables.json', 'warning_ko.png')) {
    Copy-Item -LiteralPath (Join-Path $projectRoot "Assets\data\$name") -Destination $dataOut
}
[IO.File]::WriteAllText((Join-Path $outputRoot '사용방법.txt'), ($UsageText -replace "`r?`n", "`r`n") + "`r`n", [Text.UTF8Encoding]::new($true))
Copy-Item -LiteralPath (Join-Path $projectRoot 'LICENSE') -Destination (Join-Path $docsOut 'LICENSE.txt')
Copy-Item -LiteralPath (Join-Path $releaseDocs 'THIRD_PARTY_NOTICES.txt') -Destination $docsOut

# 3) 배포 검사: 게임 리소스·원문·글꼴이 들어가지 않았는지, 버전이 맞는지
$expected = @(
    'KoiKoiKoreanPatcher.exe', 'KoiKoiKoreanPatcher.exe.config', '사용방법.txt',
    'Assets\KoiKoiKR.dll',
    'Assets\data\ko_names.json', 'Assets\data\ko_scenario.json', 'Assets\data\ko_tables.json', 'Assets\data\warning_ko.png',
    'docs\LICENSE.txt', 'docs\THIRD_PARTY_NOTICES.txt'
) | Sort-Object
$actual = @(Get-ChildItem -LiteralPath $outputRoot -Recurse -File | ForEach-Object { $_.FullName.Substring($outputRoot.Length + 1) }) | Sort-Object
$diff = Compare-Object $expected $actual
if ($diff) { throw ("Release file list mismatch:`n" + ($diff | Out-String)) }

$forbidden = Get-ChildItem -LiteralPath $outputRoot -Recurse -File | Where-Object {
    $_.Name -match '^(Assembly-CSharp|UnityEngine|Mono\.Cecil)' -or $_.Extension -match '^\.(ttf|otf|ttc|bundle|assets|bak|ini)$'
}
if ($forbidden) { throw ("Forbidden files in release: " + ($forbidden.Name -join ', ')) }

# 번역 파일에는 한국어만 (일본어 원문이 섞이면 안 됨)
foreach ($json in Get-ChildItem -LiteralPath $dataOut -Filter 'ko_*.json') {
    $text = [IO.File]::ReadAllText($json.FullName, [Text.Encoding]::UTF8)
    $kana = [regex]::Matches($text, '[぀-ヿ]').Count
    $kanji = [regex]::Matches($text, '[一-鿿]').Count
    if ($kana -gt 0 -or $kanji -gt 0) { throw "$($json.Name) contains Japanese text (kana $kana, kanji $kanji)." }
}

foreach ($file in @((Join-Path $outputRoot 'KoiKoiKoreanPatcher.exe'), (Join-Path $assetsOut 'KoiKoiKR.dll'))) {
    $v = Get-InfoVersion $file
    if ($v -ne $Version) { throw "Version mismatch: $file has '$v', expected '$Version'." }
}
# 게임 DLL이 참조하는 KoiKoiKR 어셈블리 버전은 고정 (계획서 6장)
$asmVersion = [Reflection.AssemblyName]::GetAssemblyName((Join-Path $assetsOut 'KoiKoiKR.dll')).Version.ToString()
if ($asmVersion -ne '1.0.0.0') { throw "KoiKoiKR.dll AssemblyVersion must stay 1.0.0.0 (was $asmVersion)." }

# 로컬 경로가 남지 않았는지 (PathMap)
foreach ($file in @((Join-Path $outputRoot 'KoiKoiKoreanPatcher.exe'), (Join-Path $assetsOut 'KoiKoiKR.dll'))) {
    $bytes = [IO.File]::ReadAllBytes($file)
    $ascii = [Text.Encoding]::ASCII.GetString($bytes)
    $unicode = [Text.Encoding]::Unicode.GetString($bytes)
    foreach ($needle in @($projectRoot, ('Users\' + $env:USERNAME))) {
        if ($needle.Length -gt 3 -and ($ascii.IndexOf($needle, [StringComparison]::OrdinalIgnoreCase) -ge 0 -or $unicode.IndexOf($needle, [StringComparison]::OrdinalIgnoreCase) -ge 0)) {
            throw "Local path '$needle' found in $file"
        }
    }
}
Write-Output "Build complete: $outputRoot ($Version)"

# 4) zip: 맨 위에 폴더 하나 (KoiKoiKoreanPatcher_vYYMMDD), 같은 이름이 있으면 _2, _3 ...
if ($Package) {
    $baseName = "KoiKoiKoreanPatcher_$Version"
    $name = $baseName
    $n = 2
    while ((Test-Path -LiteralPath (Join-Path $binRoot "$name.zip")) -or (Test-Path -LiteralPath (Join-Path $binRoot $name))) {
        $name = "${baseName}_$n"
        $n++
    }
    $stage = Join-Path $binRoot $name
    Copy-Item -LiteralPath $outputRoot -Destination $stage -Recurse
    try {
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zipPath = Join-Path $binRoot "$name.zip"
        [IO.Compression.ZipFile]::CreateFromDirectory($stage, $zipPath, [IO.Compression.CompressionLevel]::Optimal, $true, [Text.Encoding]::UTF8)
    }
    finally {
        Remove-GeneratedDirectory $stage $binRoot
    }
    Write-Output "Package complete: $zipPath"
}
