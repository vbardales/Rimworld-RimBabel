# Shared: the Workshop folders of the mods a mod declares as dependencies in its About.xml (owner, 2026-11-05, from the Adaptive Storage Neolithic
# conversion: its defs inherit from the Adaptive Storage Framework, so Check-DefRefs and Check-ConfigErrors came back with false findings).
#
#   . scripts/lib/Dependencies.ps1
#   $roots = Get-DependencyRoots -ModPath <mod>\Mod          # folders to give to -AlsoScan (DefRefs, ConfigErrors) or -StatDefFolders (XmlFields)
#
# Read: <modDependencies>/<li> and <modDependenciesByVersion>//<li> that carry a steamWorkshopUrl. The id is taken from "id=123" (the web form)
# or from the last number of "steam://url/CommunityFilePage/123". A dependency that is not installed in the Workshop folder is left out (the caller
# says which ones were found); one level only, a dependency's own dependencies are not followed. Ludeon's DLC are the game's, never listed.
# Copied into the mods by CI/CD since 2027-01-02: Check-Textures dot-sources it. On a runner no Workshop folder exists, so it returns nothing.

function Get-DependencyRoots {
  param(
    [Parameter(Mandatory)][string]$ModPath,
    [string]$WorkshopRoot = 'C:\Program Files (x86)\Steam\steamapps\workshop\content\294100'
  )
  $about = Join-Path $ModPath 'About\About.xml'
  if (-not (Test-Path -LiteralPath $about)) { return @() }
  $doc = New-Object System.Xml.XmlDocument
  try { $doc.Load($about) } catch { return @() }
  $found = New-Object System.Collections.Generic.List[string]
  foreach ($li in $doc.SelectNodes('//modDependencies/li|//modDependenciesByVersion//li[packageId]')) {
    $pkg = [string]$li.packageId
    if ($pkg -match '^(?i)Ludeon\.') { continue }
    $url = [string]$li.steamWorkshopUrl
    $id = $null
    if ($url -match 'id=(\d+)') { $id = $Matches[1] }
    elseif ($url -match '(\d{6,})/?$') { $id = $Matches[1] }
    if (-not $id) { continue }
    $folder = Join-Path $WorkshopRoot $id
    if ((Test-Path -LiteralPath $folder) -and -not $found.Contains($folder)) { $found.Add($folder) }
  }
  return $found.ToArray()
}

# The same, with a line saying what was added, for a check that prints it (a Brief run stays quiet).
function Add-DependencyRoots {
  param([string[]]$Existing = @(), [Parameter(Mandatory)][string]$ModPath, [switch]$Quiet, [string]$WorkshopRoot = 'C:\Program Files (x86)\Steam\steamapps\workshop\content\294100')
  $roots = @(Get-DependencyRoots -ModPath $ModPath -WorkshopRoot $WorkshopRoot)
  $new = @($roots | Where-Object { $Existing -notcontains $_ })
  if ($new.Count -and -not $Quiet) { Write-Host ("dependencies scanned: " + (($new | ForEach-Object { Split-Path $_ -Leaf }) -join ', ')) }
  return @($Existing) + $new
}
