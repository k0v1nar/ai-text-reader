$root = (Get-Location).Path
$out  = Join-Path $root "all_code.txt"
if (Test-Path $out) { Remove-Item $out }

$files = Get-ChildItem -Path $root -Recurse -File -Include *.cs,*.razor,*.csproj,*.props,Dockerfile,docker-compose.yml,appsettings.json |
  Where-Object {
    $_.FullName -notmatch '\\(bin|obj|Migrations|tests|\.git)\\'
  } | Sort-Object FullName

$writer = New-Object System.IO.StreamWriter($out, $false, (New-Object System.Text.UTF8Encoding($true)))
foreach ($f in $files) {
  $rel = $f.FullName.Substring($root.Length + 1)
  $writer.WriteLine("=" * 80)
  $writer.WriteLine("FILE: $rel")
  $writer.WriteLine("=" * 80)
  $writer.WriteLine([System.IO.File]::ReadAllText($f.FullName))
  $writer.WriteLine()
}
$writer.Close()

"Готово: $($files.Count) файлов -> $out"
(Get-Item $out).Length / 1KB | ForEach-Object { "Размер: {0:N0} КБ" -f $_ }