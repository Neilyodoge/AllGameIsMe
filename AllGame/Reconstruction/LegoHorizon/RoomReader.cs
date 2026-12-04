using System;using System.Linq;using System.IO;using CUE4Parse.FileProvider;using CUE4Parse.Compression;using CUE4Parse.UE4.Versions;using Newtonsoft.Json;
class RoomReader{static void Main(string[] args){
OodleHelper.Initialize(@"D:/other/UE/UE_5.7/Engine/Binaries/DotNET/AutomationTool/oo2core_9_win64.dll");
using var p=new DefaultFileProvider(@"D:/BaiduNetdiskDownload/LEGO.Horizon.Adventures.Deluxe.Edition.v1.04-P2P/Glow/Content/Paks",SearchOption.TopDirectoryOnly,new VersionContainer(EGame.GAME_UE5_3),StringComparer.OrdinalIgnoreCase);
p.Initialize();p.Mount();p.PostMount();var dir="Reconstruction/LegoHorizon/Work";Directory.CreateDirectory(dir);
foreach(var name in args){var pkg=p.LoadPackage(name);var ob=pkg.GetExports().ToArray();var dst=Path.Combine(dir,name.Split('/').Last()+".json");using(var stream=File.CreateText(dst)){var serializer=JsonSerializer.Create(new JsonSerializerSettings{ReferenceLoopHandling=ReferenceLoopHandling.Ignore});serializer.Serialize(stream,ob);}Console.WriteLine(name+" exports="+ob.Length+" bytes="+new FileInfo(dst).Length);}
}}