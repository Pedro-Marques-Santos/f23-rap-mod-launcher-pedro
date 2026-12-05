using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using System.IO.Compression;
using F123Launcher.Core;
using F123Launcher.Infrastructure;

if(args.Length!=2)throw new ArgumentException("Informe pasta do F1 23 e caminho de um backup original conhecido.");
var game=Path.GetFullPath(args[0]);
const string relative="game_package/gamedatabases/gamedatabases.bin";



var mask=Encoding.ASCII.GetBytes("PxA6v23AL0INY7sA1Ab701AA2A44c7");
var v2=Path.GetFullPath("artifacts/bahrain-ai-aggressive-v2-test.zip");
var v2Hash=HashFile(v2);
var v3=Path.GetFullPath("artifacts/global-ai-defense-v3-test.zip"); var v3Hash=HashFile(v3);
var v4=Path.GetFullPath("artifacts/global-ai-defense-v4-test.zip"); var v4Hash=HashFile(v4);
var preserved=Directory.EnumerateFiles("artifacts","*.zip").ToDictionary(p=>p,HashFile);
var liveInput=Path.Combine(game,relative); var liveHash=HashFile(liveInput);
var input=Path.GetFullPath(args[1]);var bytes=File.ReadAllBytes(input);var originalHash=Hash(bytes);
var expectedBaseline=JsonDocument.Parse(File.ReadAllText("artifacts/global-ai-defense-v3-validation.json")).RootElement.GetProperty("baselineHash").GetString();
if(originalHash!=expectedBaseline)throw new InvalidDataException("Restore the original game database before building V8.");
var records=Parse(bytes);var roundtrip=(byte[])bytes.Clone();
foreach(var record in records)WriteValue(roundtrip,record,record.Value);
if(!roundtrip.SequenceEqual(bytes))throw new InvalidDataException("Database roundtrip diverged");
const string alongside="@v2@minx:0,maxx:1,miny:0,maxy:1,0:0.33,0:0.33,1:0.33,1:0.33";
var specs=new (string field,string from,string to,byte tag)[]{
 ("ai_driver_config.alongside.min_presence_within_buffer",alongside,alongside.Replace(":0.33",":1.00"),9),
 ("ai_driver_config.overtake.braking_zone_abort_overtake_time","0.6667","1.3334",1),
 ("ai_driver_config.overtake.close_range_car_lengths_to_continue_overtake","2","4",1),
 ("ai_driver_config.overtake.close_range_car_lengths_to_start_overtake","1.5","3.0",1),
 ("ai_driver_config.overtake.concede_slowdown_speed_diff","1.75","3.50",1)
};
var targets=new Dictionary<ulong,(string path,string from,string to,byte tag)>();
for(int i=0;i<512;i++)foreach(var spec in specs){var path=$"entrants.drivers.driver_{i}.{spec.field}";targets.Add(Key(path),(path,spec.from,spec.to,spec.tag));}
var changed=new List<object>();var output=(byte[])bytes.Clone();
foreach(var record in records){
 if(!targets.TryGetValue(record.Key,out var spec))continue;
 if(record.Tag!=spec.tag || Encoding.ASCII.GetString(record.Value)!=spec.from)throw new InvalidDataException("Unexpected baseline: "+spec.path);
 WriteValue(output,record,Encoding.ASCII.GetBytes(spec.to));
 changed.Add(new{spec.path,spec.from,spec.to});
}
if(changed.Count!=760)throw new InvalidDataException($"Expected 760 known records (5 per driver), found {changed.Count}. Review this game database first.");
var reread=Parse(output);
if(records.Count!=reread.Count)throw new InvalidDataException("Record count changed");
int confirmed=0;
for(int i=0;i<records.Count;i++){
 var a=records[i];var b=reread[i];
 if(a.Key!=b.Key||a.Tag!=b.Tag||a.Offset!=b.Offset||a.MaskOffset!=b.MaskOffset)throw new InvalidDataException("Record structure changed");
 if(!a.Value.SequenceEqual(b.Value)){
  if(!targets.ContainsKey(a.Key)||Encoding.ASCII.GetString(b.Value)!=targets[a.Key].to)throw new InvalidDataException("Unrelated record changed");
  confirmed++;
 }
}
if(confirmed!=changed.Count)throw new InvalidDataException("Change count mismatch");
var folder=Path.GetFullPath("artifacts/global-ai-defense-v8-test");Directory.CreateDirectory(folder);
var content=Path.Combine(folder,"content",relative);Directory.CreateDirectory(Path.GetDirectoryName(content)!);File.WriteAllBytes(content,output);
var manifest=new ModManifest(1,"local.global-ai-defense-v8-test","IA global V8 - cinco parametros extremos (teste)","Local","0.8.0","f1-23","Cinco parametros globais: presence 1.00, abort 1.3334, continue 4, start 3.0, concede 3.50, em 152 pilotos. Global, todas as pistas. Sem alteracoes de pista; demais parametros originais. Valores altos experimentais, nao maximos confirmados. Pneus e falhas preservados; efeito em corrida experimental.",[new("content/"+relative,relative,Hash(output))]);
File.WriteAllText(Path.Combine(folder,"manifest.json"),JsonSerializer.Serialize(manifest,LauncherStore.Json));
var zip=Path.GetFullPath("artifacts/global-ai-defense-v8-test.zip");
if(File.Exists(zip))throw new IOException("O ZIP V8 ja existe. Preserve-o antes de gerar outro.");
ZipFile.CreateFromDirectory(folder,zip);
var temporary=Path.Combine(Path.GetTempPath(),"F123V8Validation-"+Guid.NewGuid().ToString("N"));
try{
 var store=new LauncherStore(Path.Combine(temporary,"data"));var imported=new ModImporter(store).Import(zip);var importedV2=new ModImporter(store).Import(v2);
 var importedV3=new ModImporter(store).Import(v3);
 var importedV4=new ModImporter(store).Import(v4);
 if(InstallPlanner.Create([imported,importedV4],new("V4 + V8",[manifest.Id,importedV4.Manifest.Id])).CanApply)throw new InvalidDataException("Expected conflict between V4 and V8");
 if(InstallPlanner.Create([imported,importedV3],new("V3 + V8",[manifest.Id,importedV3.Manifest.Id])).CanApply)throw new InvalidDataException("Expected conflict between V3 and V8");
 if(!InstallPlanner.Create([imported,importedV2],new("V2 + V8",[manifest.Id,importedV2.Manifest.Id])).CanApply)throw new InvalidDataException("V2 conflict");
 var fake=Path.Combine(temporary,"game");Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(fake,relative))!);File.WriteAllText(Path.Combine(fake,"F1_23.exe"),"synthetic executable");File.WriteAllBytes(Path.Combine(fake,relative),bytes);
 var installer=new ModInstaller(store,new IdleRuntime());installer.Apply(fake,InstallPlanner.Create([imported],new("V8",[manifest.Id])));
 if(HashFile(Path.Combine(fake,relative))!=Hash(output))throw new InvalidDataException("Install failed");
 installer.Restore();if(HashFile(Path.Combine(fake,relative))!=originalHash)throw new InvalidDataException("Restore failed");
}finally{if(Directory.Exists(temporary))Directory.Delete(temporary,true);}
if(HashFile(input)!=originalHash||HashFile(v2)!=v2Hash||HashFile(v3)!=v3Hash||HashFile(v4)!=v4Hash)throw new InvalidDataException("Source game or V2 changed");
if(HashFile(liveInput)!=liveHash)throw new InvalidDataException("Live game changed during generation");
foreach(var previous in preserved)if(HashFile(previous.Key)!=previous.Value)throw new InvalidDataException("Previous package changed: "+previous.Key);
File.WriteAllText("artifacts/global-ai-defense-v8-validation.json",JsonSerializer.Serialize(new{liveGameHash=liveHash,preservedPackages=preserved,baselineHash=originalHash,modHash=Hash(output),v2ZipHash=v2Hash,v3ZipHash=v3Hash,v4ZipHash=v4Hash,records=records.Count,changedRecords=confirmed,changes=changed,otherRecordsUnchanged=true,roundtripExact=true,isolatedImportApplyRestorePassed=true,v2Compatible=true,gameAndV2Unchanged=true},LauncherStore.Json));
Console.WriteLine($"PASS: {confirmed}/{records.Count} records changed; other records byte-identical after decoding");
Console.WriteLine("PASS: exact roundtrip, isolated import/apply/restore, V2 compatibility and source hashes");Console.WriteLine(zip);

List<DbRecord> Parse(byte[] data){
 using var reader=new BinaryReader(new MemoryStream(data));int count=reader.ReadInt32(),maskOffset=0;
 if(count<0||count>data.Length/14)throw new InvalidDataException("Invalid count");var list=new List<DbRecord>(count);var keys=new HashSet<ulong>();
 for(int i=0;i<count;i++){
  var key=reader.ReadUInt64();var tag=reader.ReadByte();int length=reader.ReadInt32();
  if(length<0||length>data.Length-reader.BaseStream.Position-1||!keys.Add(key))throw new InvalidDataException("Invalid record");
  int offset=checked((int)reader.BaseStream.Position);var value=reader.ReadBytes(length);
  for(int j=0;j<length;j++)value[j]=unchecked((byte)(value[j]-mask[(maskOffset+j)%mask.Length]));
  if(reader.ReadByte()!=0)throw new InvalidDataException("Missing terminator");
  list.Add(new(key,tag,offset,maskOffset,value));maskOffset=checked(maskOffset+length);
 }
 if(reader.BaseStream.Position!=data.Length)throw new InvalidDataException("Trailing bytes");return list;
}
void WriteValue(byte[] destination,DbRecord record,byte[] value){
 if(value.Length!=record.Value.Length)throw new InvalidDataException("Only same-length edits allowed");
 for(int j=0;j<value.Length;j++)destination[record.Offset+j]=unchecked((byte)(value[j]+mask[(record.MaskOffset+j)%mask.Length]));
}
static ulong Key(string path){ulong h=0xcbf29ce484222325;foreach(byte b in Encoding.UTF8.GetBytes(path))h=unchecked((h^b)*0x100000001b3);return h;}
static string Hash(byte[] data)=>Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
static string HashFile(string path){using var s=File.OpenRead(path);return Convert.ToHexString(SHA256.HashData(s)).ToLowerInvariant();}
sealed record DbRecord(ulong Key,byte Tag,int Offset,int MaskOffset,byte[] Value);
sealed class IdleRuntime:IGameRuntime{public bool IsRunning=>false;public void Launch(string game,GameLaunchMode mode)=>throw new NotSupportedException();public Task<bool> WaitForExitAsync(Action onStarted,CancellationToken token=default)=>throw new NotSupportedException();}





