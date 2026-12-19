using System.IO;
using System.Text.Json;

namespace KnightTrail;
public static class SelfTests
{
    public static string Run()
    {
        var log=new List<string>();
        void Assert(bool ok,string why="test failed"){if(!ok)throw new Exception(why);}
        void Check(string title,Action test){test();log.Add("PASS "+title);}
        int moves=0,dead=0,live=0;
        var sample=Puzzle.Open("1");
        var keys=Enumerable.Range(1,36).Select(n=>n.ToString()).ToArray();
        var days=Enumerable.Range(0,730).Select(i=>new DateOnly(2026,1,1).AddDays(i).ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture));
        bool Jump(int a,int b,int n){
            int dx=a%n-b%n,dy=a/n-b/n;
            return dx*dx+dy*dy==5;
        }
        Check("36 distinct boards and 730 daily routes",()=>{
            var distinct=new HashSet<string>();
            foreach(string key in keys.Concat(days)){
                var p=Puzzle.Open(key);
                if(key.Length<3)Assert(distinct.Add($"{p.Side}/{p.Mask}/{p.Route[0]}/{p.Finish}"));
                Assert(p.Route.Distinct().Count()==p.Route.Length);
                Assert(p.Route.SequenceEqual(Puzzle.Open(key).Route));
                var r=new Run();r.Restart(p);
                foreach(int i in p.Route.Skip(1)){
                    Assert(i>=0 && i<p.Side*p.Side && Jump(r.Steps[^1],i,p.Side));
                    Assert(r.Move(p,i));moves++;
                }
                Assert(r.Best==0 && r.Steps[^1]==p.Finish && r.Valid(p));
            }
        });
        Check("all board edges match distance squared 5",()=>{
            foreach(var key in keys){
                var p=Puzzle.Open(key);
                for(int i=0;i<p.Links.Length;i++)for(int j=0;j<p.Links.Length;j++)
                    Assert(Jump(i,j,p.Side)==((p.Links[i]&Puzzle.Bit(j))!=0));
            }
        });
        Check("no repeat, no early finish, no out-of-range move",()=>{
            var r=new Run();r.Restart(sample);
            foreach(var i in new[]{sample.Route[0],sample.Finish,-1,100})Assert(!r.Move(sample,i));
            Assert(r.Steps.Count==1);
        });
        Check("independent exhaustive oracle for alternate openings",()=>{
            foreach(string key in keys.Take(18)){
                var p=Puzzle.Open(key);
                bool Solve(List<int> prefix){
                    if(prefix.Count==p.Route.Length)return prefix[^1]==p.Finish;
                    return p.Route.Any(i=>!prefix.Contains(i) && (i!=p.Finish||prefix.Count==p.Route.Length-1)
                        && Jump(prefix[^1],i,p.Side) && Solve([..prefix,i]));
                }
                foreach(int i in p.Route.Skip(2).SkipLast(1).Where(i=>Jump(p.Route[0],i,p.Side))){
                    List<int> path=[p.Route[0],i];
                    var hint=p.Hint(path);
                    Assert(!hint.Timeout);
                    if(Solve(path)){
                        live++;Assert(p.Legal(path,hint.Next)&&Solve([..path,hint.Next]));
                    }else{dead++;Assert(hint.Next==-1);}
                    Assert(p.Hint(path,0).Timeout);
                }
            }
            Assert(dead>0);
        });
        Check("all hint chains and completed routes",()=>{
            foreach(string key in keys){
                var p=Puzzle.Open(key);var r=new Run();r.Restart(p);
                while(r.Steps.Count<p.Route.Length)Assert(r.Move(p,p.Hint(r.Steps).Next));
                Assert(p.Hint(r.Steps).Next==-1);
                r.Undo();r.Forward(p);Assert(r.Steps.SequenceEqual(p.Route));
            }
        });
        Check("branch invalidates redo",()=>{
            var r=new Run();r.Restart(sample);
            r.Move(sample,sample.Route[1]);r.Undo();
            Assert(r.Move(sample,sample.Route.Skip(2).First(i=>sample.Legal(r.Steps,i)))&&r.Redo.Count==0);
        });
        Check("best hint record survives replay",()=>{
            var r=new Run();
            foreach(int n in new[]{2,0,3}){
                r.Restart(sample);r.Hints=n;
                foreach(int i in sample.Route.Skip(1))r.Move(sample,i);
                Assert(r.Best==(n==2?2:0));
            }
        });
        var dir=Path.Combine(Path.GetTempPath(),"KnightTrail-tests",Guid.NewGuid().ToString("N"));
        var file=new SaveFile(dir);
        Check("isolated progress and redo persistence",()=>{
            var d=new Profile();var p=d.Select("1");d.Current.Move(p,p.Route[1]);d.Current.Undo();
            d.Select("2026-12-20");file.Save(d);var loaded=file.Load();
            Assert(loaded.Valid() && loaded.Key=="2026-12-20" && loaded.Runs.Count==2);
            loaded.Select("1");loaded.Current.Forward(p);Assert(loaded.Current.Steps[1]==p.Route[1]);
        });
        Check("corrupt primary recovered and archived",()=>{
            var d=file.Load();d.Select("2");file.Save(d);File.WriteAllText(file.FileName,"{broken");
            var recovered=file.Load();Assert(recovered.Key=="2026-12-20");file.Save(recovered);
            Assert(Directory.GetFiles(dir,"*.recovery-*").Any(x=>File.ReadAllText(x)=="{broken"));
        });
        Check("malformed save rejected",()=>{
            var d=file.Load();d.Current.Steps.Add(1000);Assert(!d.Valid());
            d=JsonSerializer.Deserialize<Profile>("{\"Runs\":null}")!;Assert(!d.Valid());
        });
        return string.Join("\n",log)+$"\n{log.Count} checks passed; {moves} jumps; alternate starts {live} solvable, {dead} dead.\n";
    }
}
