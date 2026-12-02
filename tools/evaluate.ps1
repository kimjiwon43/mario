# 그래픽 평가용 파이프라인: 스테이지 재생성 -> 윈도우 빌드 -> 스크린샷 투어 실행 -> 이미지 목록 출력.
# 사용: powershell -File tools\evaluate.ps1 [-SkipBuild]
param([switch]$SkipBuild)

$ErrorActionPreference = "Stop"
$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Unity.exe"
$project = Split-Path -Parent $PSScriptRoot
$logs = Join-Path $project "Logs"
$tour = Join-Path $logs "tour"

Get-Process -Name Unity -ErrorAction SilentlyContinue | ForEach-Object { [void]$_.CloseMainWindow() }
Start-Sleep -Seconds 12
Get-Process -Name Mario -ErrorAction SilentlyContinue | Stop-Process -Force

if (-not $SkipBuild) {
    $p = Start-Process -FilePath $unity -ArgumentList @("-batchmode", "-projectPath", $project, "-executeMethod", "Mario.EditorTools.Stage11Builder.Build", "-logFile", "$logs\eval_scene.log", "-quit") -PassThru -Wait
    if ($p.ExitCode -ne 0) { throw "씬 생성 실패 (exit $($p.ExitCode)). $logs\eval_scene.log 확인" }
    $err = Select-String -Path "$logs\eval_scene.log" -Pattern "error CS" | Select-Object -First 5
    if ($err) { $err | ForEach-Object { $_.Line }; throw "컴파일 오류" }

    $p = Start-Process -FilePath $unity -ArgumentList @("-batchmode", "-projectPath", $project, "-executeMethod", "Mario.EditorTools.BuildTools.BuildWindows", "-logFile", "$logs\eval_build.log", "-quit") -PassThru -Wait
    if ($p.ExitCode -ne 0) { throw "플레이어 빌드 실패 (exit $($p.ExitCode)). $logs\eval_build.log 확인" }
}

if (Test-Path $tour) { Remove-Item "$tour\*" -Force -Recurse }
New-Item -ItemType Directory -Force -Path $tour | Out-Null
$exe = Join-Path $project "Builds\Windows\Mario.exe"
$game = Start-Process -FilePath $exe -ArgumentList @("-screenshotTour", "-tourDir", $tour, "-screen-width", "1600", "-screen-height", "900", "-screen-fullscreen", "0") -PassThru
if (-not $game.WaitForExit(120000)) { $game | Stop-Process -Force; throw "투어가 120초 안에 끝나지 않음" }
Get-ChildItem $tour -Filter *.png | Sort-Object Name | Select-Object Name, Length | Format-Table -AutoSize

# 달리기 모션 확인용 연락 시트(런사이클 네 장을 가로로 이어 붙임)
Add-Type -AssemblyName System.Drawing
$files = 1..4 | ForEach-Object { Join-Path $tour "10_runcycle_$_.png" } | Where-Object { Test-Path $_ }
if ($files.Count -gt 0) {
    $crop = New-Object System.Drawing.Rectangle 330, 470, 520, 430
    $sheet = New-Object System.Drawing.Bitmap (520 * $files.Count), 430
    $g = [System.Drawing.Graphics]::FromImage($sheet)
    $i = 0
    foreach ($f in $files) {
        $b = [System.Drawing.Bitmap]::FromFile($f)
        $g.DrawImage($b, (New-Object System.Drawing.Rectangle ($i * 520), 0, 520, 430), $crop, [System.Drawing.GraphicsUnit]::Pixel)
        $b.Dispose()
        $i++
    }
    $sheet.Save((Join-Path $tour "runcycle_sheet.png"), [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $sheet.Dispose()
}
