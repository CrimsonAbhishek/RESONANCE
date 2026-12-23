using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

record CaptionTrack(string Path, string Label, bool Imported);
static class Captions
{
    const string Stamp = @"(?:\d{1,3}:)?[0-5]?\d:[0-5]\d(?:[.,]\d{1,3})?";
    static readonly Regex Range = new(@"^("+Stamp+@")\s*(?:-->|,)\s*("+Stamp+@")(?:\s+.*)?$",RegexOptions.NonBacktracking);
    static readonly Regex Transcript = new(@"^\[?("+Stamp+@")\]?\s+(.+)$",RegexOptions.NonBacktracking);
    static readonly Regex Tags = new(@"<[^>\n]{1,256}>",RegexOptions.NonBacktracking);
    static double Seconds(string stamp) => stamp.Replace(',','.').Split(':').Aggregate(0d,(v,part)=>v*60+double.Parse(part,CultureInfo.InvariantCulture));
    public static Verse[] Parse(string raw)
    {
        if (raw.Length > 524288 || raw.Contains('\0')) throw new FormatException();
        var events = new SortedDictionary<double,List<(int Id,string Text)>>();
        void Add(double at,int id,string text)
        {
            if (!events.TryGetValue(at,out var list)) events[at]=list=[];
            list.Add((id,text));
        }
        int id=0;
        var rows=raw.TrimStart('\uFEFF').ReplaceLineEndings("\n").Split('\n');
        for (int i=0;i<rows.Length;i++)
        {
            var match=Range.Match(rows[i].Trim());
            if (!match.Success) continue;
            double start=Seconds(match.Groups[1].Value), end=Seconds(match.Groups[2].Value);
            int first=++i;
            while(i<rows.Length && !string.IsNullOrWhiteSpace(rows[i]) && !Range.IsMatch(rows[i].Trim())) i++;
            int count=i-first;
            if (i<rows.Length && count>1 && int.TryParse(rows[i-1],out _) && Range.IsMatch(rows[i].Trim())) count--;
            i--;
            string text=System.Net.WebUtility.HtmlDecode(Tags.Replace(string.Join("\n",rows,first,count),"")).Trim();
            if (end<=start || text.Length==0) continue;
            if(text.Length>4096 || ++id>10000) throw new FormatException();
            Add(start,id,text); Add(end,id,null);
        }
        if (events.Count==0)
        {
            double last=-1;
            foreach(var row in rows.Where(s=>!string.IsNullOrWhiteSpace(s)))
            {
                var match=Transcript.Match(row.Trim());
                if(!match.Success) throw new FormatException();
                double start=Seconds(match.Groups[1].Value);
                if(start<=last || row.Length>4096 || ++id>10000)throw new FormatException();
                if(id>1)Add(start,id-1,null);
                Add(start,id,match.Groups[2].Value);last=start;
            }
        }
        // Half-open cue ranges become non-overlapping states, including empty gaps.
        var active=new SortedDictionary<int,string>();
        var lines=new List<Verse>();
        int total=0;
        foreach(var (at,changes) in events)
        {
            foreach(var (key,text) in changes)
                if(text==null)active.Remove(key);else active[key]=text;
            if(active.Count>16)throw new FormatException();
            string body=string.Join("\n",active.Values);
            if(body.Length>4096 || (total+=body.Length)>2000000)throw new FormatException();
            lines.Add(new(at,body,[]){Caption=true});
        }
        if(lines.Count==0)throw new FormatException();
        return lines.ToArray();
    }
    static string Folder(Track t,double seconds)
    {
        var hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(t.LocalPath??t.Key)));
        return Path.Combine(Preferences.Root,"Captions",hash+"-"+(long)Math.Round(seconds));
    }
    static bool Supported(string f)=> Path.GetExtension(f).ToLowerInvariant() is ".srt" or ".vtt" or ".sbv" or ".txt" or ".webvtt";
    public static CaptionTrack[] Find(Track t,double seconds)
    {
        var files=new List<CaptionTrack>();
        if(t==null || t.Stream!=null) return [];
        try
        {
            string folder=Folder(t,seconds);
            if(Directory.Exists(folder))foreach(var f in Directory.EnumerateFiles(folder).Where(Supported).Take(32))
                files.Add(new(f,Path.GetFileNameWithoutExtension(f),true));
            if(t.LocalPath is string path)
            {
                var stem=Path.GetFileNameWithoutExtension(path);
                foreach(var f in Directory.EnumerateFiles(Path.GetDirectoryName(path),stem+".*").Where(Supported).Take(64))
                {
                    var name=Path.GetFileNameWithoutExtension(f);
                    if(!name.StartsWith(stem,StringComparison.OrdinalIgnoreCase))continue;
                    var suffix=name[stem.Length..];
                    if(suffix!="" && !Regex.IsMatch(suffix,@"^\.[a-zA-Z]{2,3}(?:-[a-zA-Z0-9]{2,8})*$"))continue;
                    files.Add(new(f,suffix==""?"Default":suffix[1..],false));
                }
            }
        }
        catch(Exception e){Diagnostic.Event("caption.files",e);}
        return files.OrderByDescending(x=>x.Imported).ThenBy(x=>x.Label).ThenBy(x=>x.Path).ToArray();
    }
    public static Verse[] Read(string file)
    {
        using var s=File.OpenRead(file);
        if(s.Length>1048576)throw new FormatException();
        using var reader=new StreamReader(s,new UTF8Encoding(false,true),true);
        return Parse(reader.ReadToEnd());
    }
    public static string Import(Track t,double duration,string path)
    {
        _=Read(path);
        string folder=Folder(t,duration);
        Directory.CreateDirectory(folder);
        var name=Path.GetFileNameWithoutExtension(path);
        var file=Path.Combine(folder,Path.GetFileName(path));
        if(!string.Equals(Path.GetFullPath(path),Path.GetFullPath(file),StringComparison.OrdinalIgnoreCase))
        {
            string tmp=file+Guid.NewGuid()+".part";
            try { File.Copy(path,tmp); File.Move(tmp,file,true); }
            finally { File.Delete(tmp); }
        }
        return name;
    }
}
