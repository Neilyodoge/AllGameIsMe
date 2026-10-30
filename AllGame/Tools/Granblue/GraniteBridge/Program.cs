using GraniteLib;
using GraniteLib.TileSet;
using GraniteLib.GDEX;
using System.Text.Json;

var mode=args[0];var tile=new TileSetFile();tile.Initialize(args[1]);
var wanted=JsonSerializer.Deserialize<string[]>(File.ReadAllText(args[2]))!.ToHashSet();
var textures=tile.GetTextures().Select(TextureDescriptor.FromGDEXItem).Where(t=>wanted.Contains(t.Name)).ToList();
var project=tile.GetProject();var jobs=new List<object>();var allPages=new HashSet<string>();
foreach(var t in textures){
 var asset=project?.ImportedAssets.FirstOrDefault(a=>a.Name==t.Name);
 for(int layer=0;layer<tile.LayerInfos.Count;layer++){
  if(asset!=null&&layer>=asset.Layers.Length)continue;
  var source=asset?.Layers[layer].Textures.Texture;
  uint width=source?.Width??t.Width,height=source?.Height??t.Height;
  uint stepX=t.Width/width,stepY=t.Height/height;
  uint tw=tile.TileWidth-2*tile.TileBorder,th=tile.TileHeight-2*tile.TileBorder;
  var pages=new HashSet<string>();int fallbackTiles=0;
  for(uint y=0;y<height/th;y++)for(uint x=0;x<width/tw;x++){
   var level=tile.LevelInfos[0];uint tx=x*stepX+t.X/tw,ty=y*stepY+t.Y/th;
   int id=level.TileInfos[layer+tile.LayerInfos.Count*(ty*level.NumTilesX+tx)].FlatTileIndex;
   if((id&unchecked((int)0x80000000))!=0)fallbackTiles++;
   var flat=tile.FlatTileInfos[id&0xffffff];pages.Add(tile.PageFileInfos[flat.PageFileIndex].FileName);
  }
  allPages.UnionWith(pages);string name=source==null?$"{t.Name}_{layer}":Path.GetFileNameWithoutExtension(source.Src);
  jobs.Add(new{hash=t.Name,layer,name,width,height,pages=pages.Order().ToArray(),fallbackTiles});
 }
}
if(mode=="plan")File.WriteAllText(args[3],JsonSerializer.Serialize(new{tileSet=Path.GetFullPath(args[1]),pages=allPages.Order().ToArray(),jobs,missingTextures=wanted.Except(textures.Select(t=>t.Name)).ToArray()},new JsonSerializerOptions{WriteIndented=true}));
else if(mode=="extract"){
 Directory.CreateDirectory(args[3]);using var proc=new GraniteProcessor(Path.GetDirectoryName(Path.GetFullPath(args[1]))!,tile);
 foreach(var texture in textures){Console.WriteLine("TEXTURE "+texture.Name);var dir=Path.Combine(args[3],texture.Name);Directory.CreateDirectory(dir);proc.Extract(-1,texture.Name,dir);}
}
else throw new ArgumentException("Expected plan or extract");
Console.WriteLine(JsonSerializer.Serialize(new{mode,textures=textures.Count,layers=jobs.Count,pages=allPages.Count}));
