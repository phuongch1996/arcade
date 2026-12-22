param([switch]$HomeOnly, [switch]$ShopOnly)
$ErrorActionPreference='Stop'
$base = Split-Path -Parent $PSScriptRoot
Add-Type -AssemblyName PresentationCore,WindowsBase,PresentationFramework
$src=Get-ChildItem -LiteralPath "$PSScriptRoot/PocketArt" -Filter '*.cs' | Select-Object -ExpandProperty FullName
Add-Type -Path $src -ReferencedAssemblies 'System.dll','System.Core.dll',([System.Windows.Point].Assembly.Location),([System.Windows.Media.Brush].Assembly.Location),([System.Windows.Application].Assembly.Location),'System.Xaml.dll'
$outputFolder = Join-Path $base 'Assets/Resources/ArcadeArt/Pocket'
if ($HomeOnly -or $ShopOnly) {
    if ($HomeOnly) { [PocketArt]::HomeSet($outputFolder) }
    if ($ShopOnly) { [PocketArt]::ShopSet($outputFolder); [PocketArt]::ThemeSet($outputFolder) }
} else {
    [PocketArt]::Render($outputFolder)
}
