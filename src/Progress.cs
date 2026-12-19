using System.IO;
using System.Text.Json;

namespace KnightTrail;

public sealed class Run
{
    public List<int> Steps {get;set;}=[];
    public List<int> Redo {get;set;}=[];
    public int Hints {get;set;}
    public int? Best {get;set;}
    public bool Move(Puzzle p,int i)
    {
        if(!p.Legal(Steps,i))return false;
        Steps.Add(i);
        Redo.Clear();
        Record(p);
        return true;
    }
    void Record(Puzzle p){
        if(Steps.Count==p.Route.Length) Best=Math.Min(Best??int.MaxValue,Hints);
    }
    public void Undo(){
        if(Steps.Count<=1)return;
        Redo.Add(Steps[^1]); Steps.RemoveAt(Steps.Count-1);
    }
    public void Forward(Puzzle p){
        if(Redo.Count==0)return;
        Steps.Add(Redo[^1]);Redo.RemoveAt(Redo.Count-1);Record(p);
    }
    public void Restart(Puzzle p){Steps=[p.Route[0]];Redo.Clear();Hints=0;}
    public bool Valid(Puzzle p) => Steps!=null && Redo!=null && Hints>=0 && Best is not <0 &&
        Steps.Count>0 && p.Valid([..Steps,..Redo.AsEnumerable().Reverse()]);
}

public sealed class Profile
{
    public int Version {get;set;}=1;
    public string Key {get;set;}="1";
    public Dictionary<string,Run> Runs {get;set;}=[];
    public bool Lines {get;set;}=true;
    [System.Text.Json.Serialization.JsonIgnore]
    public Run Current=>Runs[Key];
    public Puzzle Select(string key){
        var p=Puzzle.Open(key);
        Key=key;
        if(!Runs.ContainsKey(Key)) Runs[Key]=new(){Steps=[p.Route[0]]};
        return p;
    }
    public bool Valid(){
        if(Version!=1 || Key==null || Runs==null || !Runs.ContainsKey(Key))return false;
        try{return Runs.All(pair=>pair.Value!=null && pair.Value.Valid(Puzzle.Open(pair.Key)));}
        catch(FormatException){return false;}
    }
}

public sealed class SaveFile(string dir)
{
    public static string Home => Environment.GetEnvironmentVariable("KNIGHTTRAIL_DATA") ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"KnightTrail","data");
    public string FileName=>Path.Combine(dir,"progress.json");
    public string Notice {get;private set;}="";
    bool broken;
    public Profile Load(){
        broken=false;
        foreach(string path in new[]{FileName,FileName+".bak"}){
            if(!File.Exists(path))continue;
            try{
                var data=JsonSerializer.Deserialize<Profile>(File.ReadAllText(path));
                if(data?.Valid()!=true)throw new InvalidDataException();
                if(path!=FileName) Notice="已从备份恢复";
                return data;
            }catch(Exception ex) when(ex is JsonException or InvalidDataException or IOException or UnauthorizedAccessException){
                broken=true;Notice="读取失败，保存时将保留原文件";
            }
        }
        return new();
    }
    public void Save(Profile data){
        Directory.CreateDirectory(dir);
        string tmp=FileName+".tmp";
        File.WriteAllText(tmp,JsonSerializer.Serialize(data));
        if(broken){
            foreach(string path in new[]{FileName,FileName+".bak"})
                if(File.Exists(path))File.Copy(path,path+".recovery-"+Guid.NewGuid().ToString("N"));
            File.Move(tmp,FileName,true);broken=false;
        }else if(File.Exists(FileName))File.Replace(tmp,FileName,FileName+".bak");
        else File.Move(tmp,FileName);
    }
}
