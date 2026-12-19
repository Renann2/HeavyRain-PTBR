param([switch]$Desinstalar)
# Tradução PT-BR (fã) para Heavy Rain (Quantic Dream) - instalador
# Não distribui o jogo: lê os arquivos originais da Steam, troca só os textos
# e grava os trechos alterados no fim dos arquivos de dados.

$ErrorActionPreference = 'Stop'
$aqui = Split-Path -Parent $MyInvocation.MyCommand.Path
$pacote = Split-Path -Parent $aqui
$patch = Join-Path $aqui 'heavyrain-ptbr.patch'

function Ok($m)   { Write-Host $m -ForegroundColor Green }
function Aviso($m){ Write-Host $m -ForegroundColor Yellow }
function Erro($m) { Write-Host $m -ForegroundColor Red }

function Eh-Jogo($c) { $c -and (Test-Path -LiteralPath (Join-Path $c 'HeavyRain.exe')) -and (Test-Path -LiteralPath (Join-Path $c 'Resources\BigFile_WIN.idx')) }

function Achar-Jogo {
    $cands = @($pacote, (Split-Path -Parent $pacote))
    $steam = $null
    try { $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction Stop).SteamPath } catch {}
    if ($steam) {
        $libs = @($steam)
        $vdf = Join-Path $steam 'steamapps\libraryfolders.vdf'
        if (Test-Path -LiteralPath $vdf) {
            foreach ($m in (Select-String -LiteralPath $vdf -Pattern '"path"\s+"([^"]+)"')) {
                $libs += ($m.Matches[0].Groups[1].Value -replace '\\\\', '\')
            }
        }
        foreach ($l in $libs) { $cands += (Join-Path $l 'steamapps\common\HEAVY RAIN') }
    }
    foreach ($c in $cands) { if (Eh-Jogo $c) { return $c } }
    Aviso 'Não achei a pasta do Heavy Rain automaticamente.'
    Write-Host 'Na Steam: botão direito no Heavy Rain > Gerenciar > Ver arquivos locais, e copie o endereço da pasta.'
    $r = (Read-Host 'Cole aqui o caminho da pasta do jogo').Trim('"', ' ')
    if (Eh-Jogo $r) { return $r }
    throw 'HeavyRain.exe não encontrado nessa pasta.'
}

function Restaurar($jogo, $bak) {
    [HRPatch]::Desinstalar($jogo, $bak)
    foreach ($p in @(@('Resources\GameData', 'GameData_WIN'), @('Resources', 'BigFile_WIN'))) {
        foreach ($ext in 'idx', 'idm', 'dbg') {
            $src = Join-Path $bak ($p[1] + '.' + $ext)
            if (Test-Path -LiteralPath $src) { Copy-Item -LiteralPath $src -Destination (Join-Path (Join-Path $jogo $p[0]) ($p[1] + '.' + $ext)) -Force }
        }
    }
}

$jogo = $null; $bak = $null; $mexeu = $false
try {
    Add-Type -TypeDefinition ([IO.File]::ReadAllText((Join-Path $aqui 'HRPatch.cs'))) -Language CSharp
    $jogo = Achar-Jogo
    Write-Host "Pasta do jogo: $jogo"
    $bak = Join-Path $jogo '_backup_traducao'

    if ($Desinstalar) {
        if (-not (Test-Path -LiteralPath (Join-Path $bak 'tamanhos.txt'))) {
            Aviso 'Não achei o backup da tradução (_backup_traducao).'
            Write-Host 'Use na Steam: botão direito no Heavy Rain > Propriedades > Arquivos instalados > Verificar integridade dos arquivos.'
            exit 1
        }
        Restaurar $jogo $bak
        if ([HRPatch]::Estado($jogo, $patch, $bak) -eq 0) {
            Remove-Item -LiteralPath $bak -Recurse -Force
            Ok 'Tradução removida. O jogo voltou ao original.'
        } else {
            Aviso 'Arquivos restaurados, mas algo não bateu com o original. Se der problema, verifique a integridade dos arquivos na Steam.'
        }
        exit 0
    }

    $e = [HRPatch]::Estado($jogo, $patch, $bak)
    if ($e -eq 1) { Ok 'A tradução já está instalada neste jogo.'; exit 0 }
    if ($e -ne 0) {
        Erro 'Os arquivos do jogo não são os originais esperados (versão Steam).'
        Write-Host 'Verifique a integridade dos arquivos na Steam (botão direito no Heavy Rain > Propriedades > Arquivos instalados) e rode de novo.'
        exit 1
    }
    Write-Host 'Instalando... isso pode levar alguns minutos. Não feche esta janela.'
    $mexeu = $true
    [HRPatch]::Instalar($jogo, $patch, $bak)
    $mexeu = $false
    Ok 'Tradução instalada! Pode abrir o Heavy Rain pela Steam.'
    Write-Host 'No jogo, escolha o idioma PT (BRASIL). Para remover, use o DESINSTALAR.bat.'
}
catch {
    $msg = $_.Exception.Message
    if ($_.Exception.InnerException) { $msg = $_.Exception.InnerException.Message }
    Erro ("Erro: " + $msg)
    if ($mexeu -and $jogo -and $bak) {
        try { Restaurar $jogo $bak; Aviso 'Nada foi alterado: os arquivos do jogo voltaram ao estado anterior.' }
        catch { Aviso 'Se o jogo não abrir, verifique a integridade dos arquivos na Steam.' }
    }
    exit 1
}
