// SPDX-License-Identifier: GPL-3.0-only
// Release privacy inspection, 2026-12-14. Reports rule names, never secret values.
using System.Formats.Tar;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

if(args.Length==1&&args[0]=="--self-test"){Scanner.SelfTest();return;}
if(args.Length<2) throw new ArgumentException("Usage: ReleasePrivacyScan <directory-or-archive> <report.json> | --self-test");
var scanner=new Scanner();
scanner.ScanPath(Path.GetFullPath(args[0]));
scanner.Save(args[1]);

sealed class Scanner
{
    readonly List<Finding> findings=[];
    readonly List<string> incomplete=[];
    readonly HashSet<string> seen=[];
    readonly string[] privateTerms=new[]{Environment.UserName,Environment.MachineName,Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).Split(Path.DirectorySeparatorChar).Last()}
        .Concat((Environment.GetEnvironmentVariable("RELEASE_PRIVATE_TERMS")??"").Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries))
        .Where(x=>!string.IsNullOrWhiteSpace(x)&&!new[]{"root","runner","user","default"}.Contains(x,StringComparer.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    readonly (string Name,Regex Pattern)[] rules=[
        ("personal-profile-path",new(@"(?i)(?:[a-z]:[\\/]+Users[\\/]+|/Users/|/home/)(?!runner(?:admin)?[\\/]|build[\\/]|user[\\/]|<|\$|\*|USERNAME|YOURNAME)[a-z0-9_. -]+[\\/]")),
        ("local-cloud-drive-path",new(@"(?i)[a-z]:[\\/]+(?:Google Drive|My Drive)[\\/]")),
        ("github-access-token",new(@"\b(?:gh[pousr]_[A-Za-z0-9]{30,}|github_pat_[A-Za-z0-9_]{50,})\b")),
        ("private-key",new(@"-----BEGIN (?:RSA |EC |OPENSSH |DSA )?PRIVATE KEY-----")),
        ("aws-access-id",new(@"\b(?:AKIA|ASIA)[A-Z0-9]{16}\b")),
        ("openai-secret",new(@"\bsk-(?:proj-)?[A-Za-z0-9_-]{32,}\b")),
        ("credential-assignment-review",new("(?i)(?:api[_-]?key|access[_-]?token|client[_-]?secret|password)\\s*[=:]\\s*[\"'][A-Za-z0-9+/=_-]{20,}[\"']")),
        ("email-review",new(@"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}\b")),
        ("private-file-name",new(@"(?i)(?:^|/)(?:\.env(?:\.[^/]*)?|id_rsa|id_ed25519|dalamudConfig\.json|accountsList\.json|FileCache\.csv|.*\.rgba|codex-clipboard-[^/]*|autosave-[^/]*)(?:$|/)"))
    ];
    long bytes;
    int files,archives,pdbs;
    const long TotalLimit=2L*1024*1024*1024;
    const int EntryLimit=256*1024*1024;
    public void ScanPath(string path)
    {
        if(Directory.Exists(path)) foreach(var f in Directory.EnumerateFiles(path,"*",SearchOption.AllDirectories).Order()) Visit(Path.GetRelativePath(path,f).Replace('\\','/'),File.ReadAllBytes(f),0);
        else Visit(Path.GetFileName(path),File.ReadAllBytes(path),0);
    }
    void CheckText(string label,string text)
    {
        foreach(var term in privateTerms)
            if(text.Contains(term,StringComparison.OrdinalIgnoreCase)) Add(label,"current-user-identifier");
        foreach(var (name,regex) in rules) if(regex.IsMatch(text)) Add(label,name);
    }
    void Add(string path,string rule)
    {
        if(seen.Add(path+'\0'+rule)) findings.Add(new(path,rule));
    }
    void Visit(string label,byte[] data,int depth)
    {
        files++;bytes+=data.Length;
        if(depth>12||bytes>TotalLimit||data.Length>EntryLimit) {incomplete.Add(label+": inspection budget exceeded");return;}
        CheckText(label+" [entry-name]",label);
        bool zip=data.Length>=4&&data[0]=='P'&&data[1]=='K'&&data[2]==3&&data[3]==4;
        bool gzipHeader=data.Length>2&&data[0]==0x1f&&data[1]==0x8b;
        // Inspect decompressed contents, rather than treating compressed bytes
        // as text and reporting spurious strings spanning binary boundaries.
        if(!zip&&!gzipHeader){
            CheckText(label,Encoding.UTF8.GetString(data));
            if(data.Length>1){
                CheckText(label,Encoding.Unicode.GetString(data));CheckText(label,Encoding.BigEndianUnicode.GetString(data));
                CheckText(label,Encoding.Unicode.GetString(data,1,data.Length-1));CheckText(label,Encoding.BigEndianUnicode.GetString(data,1,data.Length-1));
            }
        }
        // Zstandard content (used by Affinity design files) cannot be opened here. Report it for separate
        // review instead of letting it pass as clean.
        if(data.AsSpan().IndexOf(new byte[]{0x28,0xb5,0x2f,0xfd})>=0) Add(label,"opaque-zstd-content-review");
        // Embedded portable PDBs are deflate-compressed inside PE debug data.
        if(data.Length>64&&data[0]=='M'&&data[1]=='Z'){
            for(int i=0;i+8<data.Length;i++) if(data[i]=='M'&&data[i+1]=='P'&&data[i+2]=='D'&&data[i+3]=='B'){
                int length=BitConverter.ToInt32(data,i+4);
                if(length<4||length>EntryLimit)continue;
                try{
                    using var input=new MemoryStream(data,i+8,data.Length-i-8,false);
                    using var deflate=new DeflateStream(input,CompressionMode.Decompress);
                    using var output=new MemoryStream();
                    deflate.CopyTo(output);
                    if(output.Length==length){pdbs++;Visit(label+"!embedded-portable-pdb",output.ToArray(),depth+1);}
                }catch(InvalidDataException){/* A byte signature outside a debug directory is not necessarily a PDB. */}
            }
        }
        if(zip){
            archives++;
            try{
                using var input=new MemoryStream(data);
                using var archive=new ZipArchive(input,ZipArchiveMode.Read);
                foreach(var entry in archive.Entries){
                    if(entry.FullName.EndsWith('/'))continue;
                    if(entry.Length>EntryLimit){incomplete.Add(label+'!'+entry.FullName+": entry too large");continue;}
                    using var stream=entry.Open();using var output=new MemoryStream();stream.CopyTo(output);
                    Visit(label+'!'+entry.FullName,output.ToArray(),depth+1);
                }
            }catch(InvalidDataException){incomplete.Add(label+": invalid ZIP");}
        }else if(gzipHeader){
            archives++;
            try{
                using var input=new MemoryStream(data);using var gzip=new GZipStream(input,CompressionMode.Decompress);
                using var output=new MemoryStream();gzip.CopyTo(output);
                var unpacked=output.ToArray();
                if(label.EndsWith(".crate",StringComparison.OrdinalIgnoreCase)||label.EndsWith(".tar.gz",StringComparison.OrdinalIgnoreCase)||label.EndsWith(".tgz",StringComparison.OrdinalIgnoreCase)){
                    using var tarStream=new MemoryStream(unpacked);using var reader=new TarReader(tarStream);
                    TarEntry? entry;
                    while((entry=reader.GetNextEntry())!=null){
                        if(entry.DataStream==null)continue;
                        using var file=new MemoryStream();entry.DataStream.CopyTo(file);
                        Visit(label+'!'+entry.Name,file.ToArray(),depth+1);
                    }
                }else Visit(label+"!gzip-content",unpacked,depth+1);
            }catch(InvalidDataException){incomplete.Add(label+": invalid gzip/TAR");}
        }
    }
    public static void SelfTest()
    {
        var scan=new Scanner();
        string fixture="C:/Users/"+Environment.UserName+"/private-file.txt";
        byte[] utf16=[0,..Encoding.Unicode.GetBytes(fixture)];
        using var nested=new MemoryStream();
        using(var zip=new ZipArchive(nested,ZipArchiveMode.Create,true)){
            using var stream=zip.CreateEntry("text.bin").Open();stream.Write(utf16);
        }
        using var outer=new MemoryStream();
        using(var zip=new ZipArchive(outer,ZipArchiveMode.Create,true)){
            using var stream=zip.CreateEntry("nested.nupkg").Open();stream.Write(nested.ToArray());
        }
        scan.Visit("fixture.zip",outer.ToArray(),0);
        if(!scan.findings.Any(x=>x.Rule=="personal-profile-path"&&x.Path.Contains("nested.nupkg!text.bin")))throw new Exception("Nested UTF-16 scan failed.");
        byte[] plain=Encoding.UTF8.GetBytes(fixture);
        using var compressed=new MemoryStream();
        using(var deflate=new DeflateStream(compressed,CompressionLevel.Optimal,true))deflate.Write(plain);
        byte[] pe=[(byte)'M',(byte)'Z',..new byte[62],(byte)'M',(byte)'P',(byte)'D',(byte)'B',..BitConverter.GetBytes(plain.Length),..compressed.ToArray()];
        scan.Visit("fixture.dll",pe,0);
        if(!scan.findings.Any(x=>x.Rule=="personal-profile-path"&&x.Path.EndsWith("!embedded-portable-pdb")))throw new Exception("Embedded PDB scan failed.");
        scan.Visit("token.txt",Encoding.ASCII.GetBytes("ghp_"+new string('A',36)),0);
        if(!scan.findings.Any(x=>x.Rule=="github-access-token"))throw new Exception("Token scan failed.");
        Console.WriteLine("PASS privacy scanner: nested ZIP/NuGet, unaligned UTF-16, compressed embedded PDB, token detection.");
    }
    public void Save(string path)
    {
        var report=new{files,archives,embeddedPortablePdbs=pdbs,expandedBytes=bytes,inspectionComplete=incomplete.Count==0,incomplete,findings,summary=findings.GroupBy(x=>x.Rule).ToDictionary(x=>x.Key,x=>x.Count()),limits="Scans raw UTF-8/UTF-16 strings, embedded portable PDB data, nested ZIP/NuGet/gzip/TAR contents. Public author/license contacts are review findings and must retain required notices. This is a bounded release scan, not a guarantee against every secret format."};
        File.WriteAllText(path,JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine(JsonSerializer.Serialize(new{files,archives,embeddedPortablePdbs=pdbs,inspectionComplete=incomplete.Count==0,summary=report.summary}));
    }
    sealed record Finding(string Path,string Rule);
}
