param([string]$BuildRoot='_codex_build/rocks17')
$ErrorActionPreference='Stop';$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'));$out=Join-Path $root $BuildRoot
Add-Type -Path (Join-Path $out 'server/Lostshard.Protocol.dll')
$id=[Guid]::NewGuid();$other=[Guid]::NewGuid();$public=[Lostshard.Protocol.PlayerIdentity]::PublicId($id)
$save=Join-Path $out ('network-'+[Guid]::NewGuid().ToString('N')+'.json');Copy-Item (Join-Path $out 'review-world.json') $save
$info=[Diagnostics.ProcessStartInfo]::new('dotnet');$info.UseShellExecute=$false;$info.CreateNoWindow=$true;$info.WindowStyle='Hidden';$info.RedirectStandardInput=$true;$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true;$info.Environment['LOSTSHARD_PORT']='26791'
foreach($arg in @((Join-Path $out 'server/Lostshard.Server.dll'),'--owner-public-id',$public.ToString(),'--save',$save)){$info.ArgumentList.Add($arg)}
$hostProcess=[Diagnostics.Process]::Start($info)
function Assert($ok,$why){if(-not $ok){throw $why}}
try{
 $portLine=$hostProcess.StandardOutput.ReadLineAsync();Assert ($portLine.Wait(12000)) 'No solo port';$target=[Lostshard.Protocol.ServerTarget]::Solo(26791)
 $spawn=[Lostshard.Protocol.WorldSites]::BlueSpawn
 function Pose($who,$x,$y,$z,$tx=0,$ty=0,$tz=0){$dx=$tx-$x;$dz=$tz-$z;$dy=$ty-$y-1.38;[Lostshard.Protocol.PlayerPose]::new($who,[single]$x,[single]$y,[single]$z,[single][Math]::Atan2($dx,$dz),[byte]0,0,[single][Math]::Clamp([Math]::Atan2($dy,[Math]::Sqrt($dx*$dx+$dz*$dz)),-1.39,1.39),[byte]7,0,[Lostshard.Protocol.EquipmentLook]::Empty,[Lostshard.Protocol.Alignment]::Lawful,[byte]0,$false)}
 function Exchange($pose,$intent='None',$text=''){[Lostshard.Protocol.PresenceWire]::ExchangeAsync($pose,[Lostshard.Protocol.CombatIntent]$intent,[string]$text,$target).GetAwaiter().GetResult()}
 $stage='register';$pose=Pose $id $spawn.X $spawn.Y $spawn.Z;$s=Exchange $pose RegisterName RockOwner17;Assert ($s.Combat.Notice -eq 'NameRegistered') 'Owner registration'
 $otherPose=Pose $other ($spawn.X+1) $spawn.Y $spawn.Z;$s=Exchange $otherPose RegisterName RockGuest17;Assert ($s.Combat.Notice -eq 'NameRegistered') 'Guest registration'
 $s=Exchange $pose Operator '/give self copperpick 1';Assert ($s.Combat.OperatorReply -like 'Granted*') ('Operator payload offset: '+$s.Combat.OperatorReply)
 $snapshot=[Lostshard.Protocol.ConstructionWire]::RequestAsync([Lostshard.Protocol.BuildAction]::Read,[Activator]::CreateInstance([Lostshard.Protocol.WorldBlock]),0,$id,$target).GetAwaiter().GetResult();Assert ($snapshot.Grades.Count -gt 0) 'Saved grades missing from wire'
 $cached=[Lostshard.Protocol.ConstructionWire]::RequestAsync([Lostshard.Protocol.BuildAction]::Read,[Activator]::CreateInstance([Lostshard.Protocol.WorldBlock]),$snapshot.Revision,$id,$target).GetAwaiter().GetResult();Assert ($null -eq $cached.Blocks) 'Unchanged frame payload'
 $rock=[Lostshard.Protocol.RockField]::Find(74);$x=$rock.X;$z=$rock.Z+2.6;$y=[Lostshard.Protocol.WorldTerrain]::Height($x,$z)
 $stage='travel';$current=[Numerics.Vector3]::new($spawn.X,$spawn.Y,$spawn.Z);$destination=[Numerics.Vector3]::new($x,$y,$z)
 while([Numerics.Vector3]::Distance($current,$destination) -gt 1.2){$current += [Numerics.Vector3]::Normalize($destination-$current)*1.2;$pose=Pose $id $current.X $current.Y $current.Z;$null=Exchange $pose}
 $pose=Pose $id $x $y $z $rock.X ($rock.Y+($rock.MinY+$rock.MaxY)*.5*$rock.Scale) $rock.Z;$null=Exchange $pose
 $stage='harvest';for($i=0;$i -lt 4;$i++){$s=Exchange $pose Harvest CopperPick;if($s.Combat.Notice -eq 'Gathered'){break};Start-Sleep -Milliseconds 600}
 Assert ($s.Combat.Notice -eq 'Gathered') ('Network harvest: '+$s.Combat.Notice)
 $seen=Exchange $otherPose;Assert ($seen.ExhaustedRocks -contains [ushort]$rock.Index) 'Second connection missed rock depletion'
 $s=Exchange $pose Operator '/buildmode off';Assert ($s.ExhaustedRocks -contains [ushort]$rock.Index) 'Rock list shifted operator reply';Assert ($s.Combat.OperatorReply.Length -gt 0) 'Operator reply lost after rock list'
 $result=[ordered]@{result='PASS';secondConnectionDepletion=$true;operatorPayloadAfterRockList=$true;savedGradesWire=$true;cachedSnapshot=$true;protocol=[Lostshard.Protocol.Handshake]::Version}
 $result|ConvertTo-Json|Set-Content (Join-Path $out 'network-results.json');$result|ConvertTo-Json
}catch{throw ($stage+": "+$_)}finally{$hostProcess.StandardInput.Close();if(-not $hostProcess.WaitForExit(10000)){$hostProcess.Kill()};$hostProcess.Dispose()}

