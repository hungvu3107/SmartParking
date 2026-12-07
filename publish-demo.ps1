$ErrorActionPreference = "Stop"

Write-Host ""
Write-Host "============================================"
Write-Host "       SMART PARKING - RELEASE PUBLISH"
Write-Host "============================================"
Write-Host ""

# ============================================================
# PATHS
# ============================================================

$Root = Split-Path -Parent $MyInvocation.MyCommand.Path

$Project = Join-Path `
    $Root `
    "SmartParking.DesktopApp\SmartParking.DesktopApp.csproj"

$PublishRoot = Join-Path `
    $Root `
    "publish"

$PublishFolder = Join-Path `
    $PublishRoot `
    "SmartParking"

$ZipFile = Join-Path `
    $PublishRoot `
    "SmartParking-Windows-x64.zip"


# ============================================================
# STOP RUNNING APP
# ============================================================

Write-Host "[1/7] Dang tat SmartParking neu dang chay..."

Get-Process SmartParking.DesktopApp `
    -ErrorAction SilentlyContinue |
    Stop-Process -Force `
    -ErrorAction SilentlyContinue


# ============================================================
# DELETE OLD PUBLISH
# ============================================================

Write-Host "[2/7] Xoa ban publish cu..."

if (Test-Path $PublishFolder)
{
    Remove-Item `
        $PublishFolder `
        -Recurse `
        -Force
}

if (Test-Path $ZipFile)
{
    Remove-Item `
        $ZipFile `
        -Force
}

New-Item `
    -ItemType Directory `
    -Path $PublishFolder `
    -Force |
    Out-Null


# ============================================================
# BUILD RELEASE
# ============================================================

Write-Host "[3/7] Build Release..."

dotnet build `
    $Project `
    -c Release

if ($LASTEXITCODE -ne 0)
{
    throw "Build Release that bai."
}


# ============================================================
# PUBLISH SELF-CONTAINED
# ============================================================

Write-Host "[4/7] Publish Windows x64 self-contained..."

dotnet publish `
    $Project `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=false `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    -o $PublishFolder

if ($LASTEXITCODE -ne 0)
{
    throw "Publish that bai."
}


# ============================================================
# FIND SQLITE DATABASE
# ============================================================

Write-Host "[5/7] Kiem tra database SQLite..."

$DatabaseCandidates = @(
    (Join-Path $Root "smartparking_ef.db"),
    (Join-Path $Root "SmartParking.DesktopApp\smartparking_ef.db")
)

$DatabaseFile = $null

foreach ($Candidate in $DatabaseCandidates)
{
    if (Test-Path $Candidate)
    {
        $DatabaseFile = $Candidate
        break
    }
}


# ============================================================
# FALLBACK SEARCH
# ============================================================

if ($null -eq $DatabaseFile)
{
    $FoundDatabase = Get-ChildItem `
        -Path $Root `
        -Filter "smartparking_ef.db" `
        -File `
        -Recurse `
        -ErrorAction SilentlyContinue |
        Where-Object {
            $_.FullName -notlike "$PublishRoot*"
        } |
        Sort-Object `
            LastWriteTime `
            -Descending |
        Select-Object `
            -First 1

    if ($null -ne $FoundDatabase)
    {
        $DatabaseFile =
            $FoundDatabase.FullName
    }
}


# ============================================================
# COPY DATABASE
# ============================================================

if ($null -ne $DatabaseFile)
{
    Write-Host "Tim thay database:"
    Write-Host $DatabaseFile

    Copy-Item `
        $DatabaseFile `
        (Join-Path $PublishFolder "smartparking_ef.db") `
        -Force

    Write-Host "Da copy smartparking_ef.db vao thu muc publish."
}
else
{
    Write-Warning `
        "Khong tim thay smartparking_ef.db. App co the tao database moi tuy theo DbContext."
}


# ============================================================
# CREATE README
# ============================================================

Write-Host "[6/7] Tao huong dan chay..."

$Readme = @"
SMART PARKING
=============

Phien ban: Release
Nen tang: Windows x64
Kieu publish: Self-contained

CACH CHAY
---------

Mo file:

SmartParking.DesktopApp.exe


TAI KHOAN DEMO MAC DINH
-----------------------

Username:
admin

Password:
123456


DATABASE
--------

File database EF:

smartparking_ef.db

Khong xoa file nay neu muon giu:
- Tai khoan
- Lich su gui xe
- Hoa don
- Thanh toan
- Doanh thu


LUU Y
-----

Nen giu nguyen toan bo cac file trong thu muc SmartParking.

Khong chi copy rieng file EXE sang vi app con phu thuoc
vao cac DLL va native library cua SQLite/.NET.
"@

$ReadmePath = Join-Path `
    $PublishFolder `
    "README.txt"

Set-Content `
    -Path $ReadmePath `
    -Value $Readme `
    -Encoding UTF8


# ============================================================
# CREATE ZIP
# ============================================================

Write-Host "[7/7] Tao file ZIP..."

Compress-Archive `
    -Path "$PublishFolder\*" `
    -DestinationPath $ZipFile `
    -Force


# ============================================================
# RESULT
# ============================================================

$ExePath = Join-Path `
    $PublishFolder `
    "SmartParking.DesktopApp.exe"


Write-Host ""
Write-Host "============================================"
Write-Host "              PUBLISH SUCCESS"
Write-Host "============================================"
Write-Host ""

Write-Host "EXE:"
Write-Host $ExePath

Write-Host ""
Write-Host "ZIP:"
Write-Host $ZipFile

Write-Host ""

if (Test-Path $ExePath)
{
    Write-Host "SmartParking.DesktopApp.exe da san sang."
}
else
{
    Write-Warning "Khong tim thay file EXE sau khi publish."
}

Write-Host ""