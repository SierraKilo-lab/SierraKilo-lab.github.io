param([ValidatePattern('^[a-zA-Z0-9._-]+\.exe$')][string]$OutputName = 'Redacter.exe')
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $compiler = Get-Command gcc.exe -ErrorAction SilentlyContinue
    if ($compiler) { $compilerPath = $compiler.Source }
    elseif (Test-Path -LiteralPath 'C:\msys64\ucrt64\bin\gcc.exe') { $compilerPath = 'C:\msys64\ucrt64\bin\gcc.exe' }
    else { throw 'MSYS2 UCRT64のGCCとbinutilsを用意し、gcc.exeをPATHに追加してください。' }
    $compilerDirectory = Split-Path -Parent $compilerPath
    $savedPath = $env:PATH
    $env:PATH = $compilerDirectory + ';' + $env:PATH
    New-Item -ItemType Directory -Path build -Force | Out-Null
    & (Join-Path $compilerDirectory 'windres.exe') --input app.rc --output build/app-resource.o --codepage=65001
    if ($LASTEXITCODE -ne 0) { throw 'リソースのコンパイルに失敗しました。' }
    & $compilerPath -std=c11 -O2 -Wall -Wextra -Werror -finput-charset=UTF-8 tests/test_redact.c redact.c textfile.c -o build/test_redact.exe -static-libgcc
    if ($LASTEXITCODE -ne 0) { throw 'テストのビルドに失敗しました。' }
    & .\build\test_redact.exe
    if ($LASTEXITCODE -ne 0) { throw '自動テストが失敗しました。' }
    & $compilerPath -std=c11 -O2 -Wall -Wextra -Werror -finput-charset=UTF-8 tests/test_aliases.c aliases.c redact.c -o build/test_aliases.exe -static-libgcc
    if ($LASTEXITCODE -ne 0) { throw '対応表テストのビルドに失敗しました。' }
    & .\build\test_aliases.exe
    if ($LASTEXITCODE -ne 0) { throw '対応表テストが失敗しました。' }
    $outputFile = Join-Path 'build' $OutputName
    & $compilerPath -std=c11 -O2 -Wall -Wextra -Werror -finput-charset=UTF-8 -municode -mwindows main.c redact.c textfile.c aliases.c build/app-resource.o -o $outputFile -static-libgcc '-Wl,--nxcompat,--dynamicbase' -lcomctl32 -lcomdlg32 -lgdi32
    if ($LASTEXITCODE -ne 0) { throw 'アプリのビルドに失敗しました。' }
    Write-Output "Build OK: $outputFile"
} finally {
    if ($null -ne $savedPath) { $env:PATH = $savedPath }
    Pop-Location
}
