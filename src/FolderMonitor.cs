using System.Threading;

sealed partial class Library
{
    readonly Dictionary<string,FileSystemWatcher> watchers=new(StringComparer.OrdinalIgnoreCase);
    readonly object gate=new();
    readonly List<(string File,string Old)> changes=[];
    readonly HashSet<string> dirty=new(StringComparer.OrdinalIgnoreCase);
    DispatcherTimer monitor;
    CancellationTokenSource follow;
    long firstChange,lastChange,nextCheck,nextScan;
    bool reconciling;

    void StopFolders()
    {
        monitor?.Stop();
        follow?.Cancel();follow?.Dispose();follow=null;
        foreach(var watch in watchers.Values)watch.Dispose();
        watchers.Clear();
        lock(gate){changes.Clear();dirty.Clear();}
    }
    void SyncFolders()
    {
        if(!Data.Watch||lifetime.IsCancellationRequested){
            if(follow!=null)StopFolders();
            return;
        }
        if(follow==null){
            follow=new();
            if(monitor==null){
                monitor=new(){Interval=TimeSpan.FromMilliseconds(500)};
                monitor.Tick+=(_,_)=>_ = Reconcile();
            }
            monitor.Start();
            nextScan=Environment.TickCount64+1800000;
        }
        nextCheck=0;
    }
    void Attach(string folder,CancellationToken token)
    {
        FileSystemWatcher watcher=null;
        try{
            watcher=new(folder){IncludeSubdirectories=true,NotifyFilter=NotifyFilters.FileName|NotifyFilters.DirectoryName|NotifyFilters.LastWrite|NotifyFilters.Size};
            void Changed(object sender,FileSystemEventArgs args)
            {
                lock(gate){
                    if(token.IsCancellationRequested)return;
                    lastChange=Environment.TickCount64;
                    if(changes.Count==0)firstChange=lastChange;
                    if(changes.Count>=2048)dirty.Add(folder);
                    else changes.Add((args.FullPath,(args as RenamedEventArgs)?.OldFullPath));
                }
            }
            watcher.Created+=Changed;watcher.Changed+=Changed;watcher.Renamed+=Changed;watcher.Deleted+=Changed;
            watcher.Error+=(_,_)=>{lock(gate){if(!token.IsCancellationRequested)dirty.Add(folder);}};
            watcher.EnableRaisingEvents=true;
            watchers[folder]=watcher;
        }catch{watcher?.Dispose();}
    }

    async Task Reconcile()
    {
        if(reconciling||Indexing||follow==null)return;
        reconciling=true;
        var token=follow.Token;
        try{
            long now=Environment.TickCount64;
            var roots=Data.Folders.Where(x=>x.Length>=3&&x[1]==':'&&Path.IsPathFullyQualified(x))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            List<(string File,string Old)> batch;
            HashSet<string> scan;
            lock(gate){
                if(now-lastChange<800&&changes.Count>0&&now-firstChange<5000)return;
                batch=[..changes];changes.Clear();
                scan=new(dirty,StringComparer.OrdinalIgnoreCase);dirty.Clear();
            }
            bool check=false;
            if(now>=nextCheck||scan.Count>0){
                nextCheck=now+15000;
                var online=await Task.Run(()=>roots.Where(Directory.Exists).ToHashSet(StringComparer.OrdinalIgnoreCase),token);
                token.ThrowIfCancellationRequested();
                foreach(var root in watchers.Keys.ToArray()){
                    if(online.Contains(root)&&!scan.Contains(root))continue;
                    watchers.Remove(root,out var previous);previous.Dispose();check=true;
                }
                scan.IntersectWith(online);
                foreach(var root in online)
                    if(!watchers.ContainsKey(root)){Attach(root,token);scan.Add(root);}
            }
            if(now>=nextScan){nextScan=now+1800000;scan.UnionWith(watchers.Keys);}
            if(Indexing){
                lock(gate){
                    if(batch.Count+changes.Count<=2048)changes.InsertRange(0,batch);
                    else dirty.UnionWith(roots);
                    dirty.UnionWith(scan);
                }
                return;
            }
            if(batch.Count==0&&scan.Count==0){if(check)await CheckFiles();return;}
            // A rename is an identity change of path, never of the song ID.
            var pending=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var files=Items.ToDictionary(x=>x.Path,StringComparer.OrdinalIgnoreCase);
            bool moved=false,whole=check;
            foreach(var (path,old) in batch){
                if(old!=null){
                    if(Allowed(old))pending.Add(old);
                    else whole=true;
                    var names=files.ContainsKey(old)?new[]{old}:files.Keys.Where(k=>k.StartsWith(old+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)).ToArray();
                    foreach(var name in names){
                        var dest=path+name[old.Length..];
                        if(!Allowed(dest)||files.ContainsKey(dest))continue;
                        files.Remove(name,out var song);
                        files[dest]=song with{Path=dest,Stamp=0};
                        pending.Add(dest);moved=true;
                    }
                }
                if(Allowed(path))pending.Add(path);
                else if(Directory.Exists(path))scan.Add(path);
                else if(files.Keys.Any(k=>k.StartsWith(path+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)))whole=true;
            }
            if(moved){Items=files.Values.ToList();Reindex();_ = SaveIndex();}
            IEnumerable<string> Candidates(){
                foreach(var file in pending)if(File.Exists(file))yield return file;
                foreach(var folder in scan){
                    token.ThrowIfCancellationRequested();
                    if(!Directory.Exists(folder)||(File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)continue;
                    foreach(var file in Files(folder))yield return file;
                }
            }
            if(!whole && pending.Count==0 && scan.Count==0)return;
            await Import(Candidates(),token,automatic:true,affected:whole||scan.Count>0?null:pending);
        }catch(OperationCanceledException) when(token.IsCancellationRequested){}
        catch(Exception err){Diagnostic.Event("monitor.refresh",err);}
        finally{reconciling=false;}
    }
}
