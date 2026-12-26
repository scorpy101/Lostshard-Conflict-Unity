$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$build=Join-Path $root '_codex_build/movement-sync/checks'
& dotnet build (Join-Path $root 'protocol/Lostshard.Protocol.csproj') -o $build -v:q
if($LASTEXITCODE-ne 0){throw 'Protocol build failed'}
Add-Type -Path (Join-Path $build 'Lostshard.Protocol.dll')
function Assert($v,$message){if(-not $v){throw $message}}
foreach($dark in 0..1){
 foreach($fraction in @(.15,.41,.7,.9)){
  $angle=-[Math]::PI/2+$dark*[Math]::PI+6*[Math]::PI*$fraction;$floor=.72+13.88*$fraction
  foreach($radius in @(1.22,3.12)){
   $x=2.5+$radius*[Math]::Cos($angle);$z=44.3+$radius*[Math]::Sin($angle)
   Assert ([Lostshard.Protocol.OrderGeometry]::Solid($x,$floor+.45,$z,.05)) "Missing server rail $dark/$fraction/$radius"
  }
  $x=2.5+2.14*[Math]::Cos($angle);$z=44.3+2.14*[Math]::Sin($angle)
  Assert (-not [Lostshard.Protocol.OrderGeometry]::Solid($x,$floor+.8,$z,.12)) 'Server railing obstructs helix center'
 }
}
foreach($sign in @(-1,1)){foreach($distance in @(3.12,4.2,5.3)){
 Assert (-not [Lostshard.Protocol.OrderGeometry]::Solid(2.5,15.3,(44.3+$sign*$distance),.12)) 'Server landing opening blocked'
}}
foreach($radius in @(5.3,8.05)){
 $x=2.5+$radius*[Math]::Cos(.7);$z=44.3+$radius*[Math]::Sin(.7)
 Assert ([Lostshard.Protocol.OrderGeometry]::Solid($x,15.05,$z,.05)) 'Server terrace rail absent'
 Assert (-not [Lostshard.Protocol.OrderGeometry]::Solid($x,15.8,$z,.01)) 'Server rail extends above jump clearance'
}
'PASS: embedded server barriers on both helixes and terrace edges; clear walking centers, landing openings and open-air jump clearance.'
