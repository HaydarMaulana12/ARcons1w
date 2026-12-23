# Merapikan folder ARCons di laptop dan menyamakan git dengan GitHub.
# Tutup Unity dulu. Tidak ada yang dihapus: file lama dipindahkan ke _Arsip.
# Jalankan dari folder ARCons:
#   powershell -ExecutionPolicy Bypass -File Tools\rapikan_laptop.ps1
Set-Location (Split-Path $PSScriptRoot -Parent)
if (-not (Test-Path 'Assets\ARCons') -or -not (Test-Path '.git')) { Write-Host 'Folder project tidak dikenali. Berhenti.'; exit 1 }
if (Test-Path 'Temp\UnityLockfile') {
    try { $f = [IO.File]::Open((Resolve-Path 'Temp\UnityLockfile'), 'Open', 'ReadWrite', 'None'); $f.Close() }
    catch { Write-Host 'Unity masih terbuka. Tutup dulu, lalu jalankan lagi.'; exit 1 }
}

# 1. Samakan catatan git (isi file di laptop tidak disentuh)
git fetch origin
if ($LASTEXITCODE -ne 0) { Write-Host 'git fetch gagal. Berhenti.'; exit 1 }
if ((git branch --show-current) -ne 'main') { Write-Host 'Branch aktif bukan main. Berhenti.'; exit 1 }
if (git log origin/main..HEAD --oneline) { Write-Host 'Ada commit di laptop yang belum di-push. Berhenti.'; exit 1 }
git reset -q origin/main
if ($LASTEXITCODE -ne 0) { Write-Host 'git reset gagal. Berhenti.'; exit 1 }

# 2. Pindahkan file lama ke _Arsip dengan susunan folder yang sama
$fonts = 'Assets\ARCons\Resources\Fonts'
$list = @('AppUI.cs.bak', 'AppUI.cs.bak2', 'ArConsData.cs.bak2', 'arcons_check.py', 'arcons_check.rsp',
    'UI_Export\ARCons_landscape_783x440_1_beranda.png',
    'Assets\_Recovery', 'Assets\_Recovery.meta',
    'Assets\ARCons\Dokumentasi~', 'Assets\ARCons\Scripts\Cadangan~')
foreach ($n in 'Barlow-Regular.ttf', 'Barlow-Medium.ttf', 'Barlow-SemiBold.ttf', 'Barlow-OFL.txt',
    'IBMPlexSans-Regular.ttf', 'IBMPlexSans-Medium.ttf', 'IBMPlexSans-SemiBold.ttf', 'IBMPlex-OFL.txt',
    'Jost-Medium.ttf', 'Jost-Tabular.ttf') { $list += "$fonts\$n"; $list += "$fonts\$n.meta" }
$arsip = '_Arsip\' + (Get-Date -Format 'yyyyMMdd_HHmmss')
foreach ($p in $list) {
    if (Test-Path -LiteralPath $p) {
        $to = Join-Path $arsip $p
        New-Item -ItemType Directory -Force (Split-Path $to) | Out-Null
        Move-Item -LiteralPath $p -Destination $to
        Write-Host "Dipindahkan: $p"
    }
}
Write-Host "`nSelesai. Sisa perubahan (kosong = sudah sama dengan GitHub):"
git status --short
