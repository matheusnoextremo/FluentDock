param([string]$OutputPath)
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$dockSource = Join-Path $PSScriptRoot 'Dock.cs'
$shellSource = Join-Path $PSScriptRoot 'ShellBridge.cs'
$mediaSource = Join-Path $PSScriptRoot 'MediaBridge.cs'
$iconSource = Join-Path $PSScriptRoot 'ShellIcons.cs'
$dockOutput = if ($OutputPath) { $OutputPath } else { Join-Path $PSScriptRoot 'BifrostBar.exe' }
$dockManifest = Join-Path $PSScriptRoot 'app.manifest'
$dockAppIcon = Join-Path $PSScriptRoot 'assets\BifrostBar.ico'
$dockAppImage = Join-Path $PSScriptRoot 'assets\app-icon.png'
& (Join-Path $framework 'csc.exe') /nologo /target:winexe /platform:x64 /optimize+ /out:$dockOutput /win32manifest:$dockManifest "/win32icon:$dockAppIcon" "/resource:$dockAppIcon,BifrostBar.AppIcon.ico" "/resource:$dockAppImage,BifrostBar.AppIcon.png" /reference:"$framework\WPF\PresentationFramework.dll" /reference:"$framework\WPF\PresentationCore.dll" /reference:"$framework\WPF\WindowsBase.dll" /reference:System.Xaml.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll /reference:Microsoft.CSharp.dll /reference:"$framework\System.Runtime.dll" /reference:"$framework\System.Runtime.WindowsRuntime.dll" /reference:"$framework\System.Threading.Tasks.dll" /reference:"$framework\System.Runtime.InteropServices.WindowsRuntime.dll" /reference:"$env:WINDIR\System32\WinMetadata\Windows.Foundation.winmd" /reference:"$env:WINDIR\System32\WinMetadata\Windows.Media.winmd" /reference:"$env:WINDIR\System32\WinMetadata\Windows.Storage.winmd" $dockSource $shellSource $mediaSource $iconSource (Join-Path $PSScriptRoot 'MultiMonitor.cs') (Join-Path $PSScriptRoot 'VisualTheme.cs') (Join-Path $PSScriptRoot 'NativeTrayArea.cs') (Join-Path $PSScriptRoot 'OwnTray.cs') (Join-Path $PSScriptRoot 'DockEffects.cs') (Join-Path $PSScriptRoot 'AudioMixer.cs') (Join-Path $PSScriptRoot 'NetworkPanel.cs') (Join-Path $PSScriptRoot 'SystemPanels.cs') (Join-Path $PSScriptRoot 'PanelToggle.cs') (Join-Path $PSScriptRoot 'TrayBridge.cs') (Join-Path $PSScriptRoot 'TrayProtocolCheck.cs') (Join-Path $PSScriptRoot 'PinnedApps.cs') (Join-Path $PSScriptRoot 'StartMenuControl.cs') (Join-Path $PSScriptRoot 'WindowPreviews.cs') (Join-Path $PSScriptRoot 'SettingsDashboard.cs') (Join-Path $PSScriptRoot 'LockKeyFeedback.cs') (Join-Path $PSScriptRoot 'Branding.cs') (Join-Path $PSScriptRoot 'AppActivation.cs') (Join-Path $PSScriptRoot 'WindowTracker.cs') (Join-Path $PSScriptRoot 'DragHover.cs') (Join-Path $PSScriptRoot 'TrayLayout.cs') (Join-Path $PSScriptRoot 'WindowAppearance.cs') (Join-Path $PSScriptRoot 'VersionInfo.cs')
if ($LASTEXITCODE -ne 0) { throw 'Falha ao compilar o BifrostBar.' }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'App.config') -Destination ($dockOutput + '.config') -Force
Write-Output $dockOutput
