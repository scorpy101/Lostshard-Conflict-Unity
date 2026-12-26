using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Diagnostics;
var folder=Path.GetFullPath("../_codex_build/wildlife-feedback17");var idPath=Path.Combine(folder,"review-id.txt");var id=File.Exists(idPath)?Guid.Parse(File.ReadAllText(idPath)):Guid.NewGuid();File.WriteAllText(idPath,id.ToString());var digest=SHA256.Create().ComputeHash(id.ToByteArray());var own=new byte[16];Array.Copy(digest,own,16);var publicId=new Guid(own);
var binary=Path.Combine(folder,"server/Lostshard.Server.dll");var save=Path.Combine(folder,"review-world.json");
var start=new ProcessStartInfo("dotnet"){Arguments="\""+binary+"\" --solo-host "+publicId+" --world-seed 317 --save \""+save+"\"",WorkingDirectory=Path.GetFullPath(".."),UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
var process=Process.Start(start);if(process==null)throw new Exception("No isolated review host");AppDomain.CurrentDomain.SetData("wildlife17.server",process);var errors=process.StandardError.ReadToEndAsync();AppDomain.CurrentDomain.SetData("wildlife17.errors",errors);var reading=process.StandardOutput.ReadLineAsync();if(await Task.WhenAny(reading,Task.Delay(12000))!=reading)throw new Exception("Review host startup timed out");var line=await reading;if(!int.TryParse(line,out int port))throw new Exception("No review port: "+line);_=process.StandardOutput.ReadToEndAsync();File.WriteAllText(Path.Combine(folder,"server-port.txt"),port.ToString());File.WriteAllText(Path.Combine(folder,"server.pid"),process.Id.ToString());return new{port,pid=process.Id,isolated=true};
