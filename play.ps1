# F5: builds the game if something changed, then runs it full screen, outside Unity.
$root = $PSScriptRoot; $project = "$root\Unity5D"; $exe = "$root\Build\Game5D.exe"; $stamp = "$root\Build\built.txt"
function Stop-Here($text) { Write-Host $text -ForegroundColor Red; Start-Sleep 5; exit 1 }

if (Get-Process Game5D -ErrorAction SilentlyContinue) { Stop-Here 'The game is already running. Close it first, then press F5.' }

# Unity writes built.txt at the end of a good build. The build itself rewrites some settings files, so its start time cannot be used.
$last = @(Get-Item "$project\Packages\manifest.json", "$project\ProjectSettings\ProjectSettings.asset") +
    @(Get-ChildItem "$project\Assets" -Recurse -File) | Sort-Object LastWriteTimeUtc | Select-Object -Last 1
if (-not (Test-Path $exe) -or -not (Test-Path $stamp) -or $last.LastWriteTimeUtc -gt (Get-Item $stamp).LastWriteTimeUtc) {
    Write-Host 'The game changed. Building it, this takes about a minute...'
    if (Test-Path $stamp) { Remove-Item $stamp }      # Unity writes it again when the build succeeds
    $open = $false      # Unity keeps this file locked while the project is open
    try { [IO.File]::Open("$project\Temp\UnityLockfile", 'Open', 'ReadWrite', 'None').Close() } catch [IO.FileNotFoundException], [IO.DirectoryNotFoundException] { } catch { $open = $true }
    if ($open) {
        Push-Location $project
        $state = (unity command editor status) -join "`n"
        if ($state -notmatch 'playMode: stopped') { Pop-Location; Stop-Here 'Unity is busy or in Play Mode. Stop Play Mode, then press F5 again.' }
        unity command script recompile | Out-Null
        for ($i = 0; $i -lt 120; $i++) { $s = (unity command script recompile_status) -join "`n"; if ($s -match 'status: (completed|up_to_date)') { break }; Start-Sleep -Milliseconds 700 }
        if ($s -match 'failed: true') { Pop-Location; Stop-Here "The code has errors:`n$s" }
        unity command script eval 'ProjectBuilder.BuildWindows(); return 1;' --timeout 900
        Pop-Location
    } else {
        $version = ((Get-Content "$project\ProjectSettings\ProjectVersion.txt")[0] -split ' ')[1]
        $unity = "$env:ProgramFiles\Unity\Hub\Editor\$version\Editor\Unity.exe"
        if (-not (Test-Path $unity)) { Stop-Here "Unity $version was not found." }
        Start-Process $unity -Wait -ArgumentList '-batchmode', '-quit', '-projectPath', "`"$project`"", '-executeMethod', 'ProjectBuilder.BuildWindows', '-logFile', "`"$root\Build\build.log`""
    }
    if (-not (Test-Path $stamp)) { Stop-Here 'The build failed. Look at the Unity Console, or at Build\build.log if Unity was closed.' }
}

Add-Type -AssemblyName System.Windows.Forms
Add-Type 'using System.Runtime.InteropServices; public class Dpi { [DllImport("user32.dll")] public static extern bool SetProcessDPIAware(); }'
[Dpi]::SetProcessDPIAware() | Out-Null
$screen = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
Start-Process $exe -ArgumentList "-screen-fullscreen 1 -screen-width $($screen.Width) -screen-height $($screen.Height)"
Write-Host "Running full screen, $($screen.Width) x $($screen.Height)."
