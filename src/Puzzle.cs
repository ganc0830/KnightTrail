using System.Numerics;
using System.Globalization;

namespace KnightTrail;

public sealed class Puzzle
{
    public const int Count = 36;
    public readonly int Side;
    public readonly int[] Route;
    public readonly ulong Mask;
    public readonly ulong[] Links;
    public int Finish => Route[^1];
    public static ulong Bit(int i) => 1UL << i;
    public static string Today => DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8)).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
    public string Label(int i) => $"{(char)('A'+i%Side)}{i/Side+1}";

    public static Puzzle Open(string key)
    {
        if (int.TryParse(key,NumberStyles.None,CultureInfo.InvariantCulture,out int n) && n is >= 1 and <= Count && n.ToString()==key)
        {
            int chapter=(n-1)/12;
            return new(5+chapter, 8+chapter*6+(n-1)%12/2, (uint)n*7919+137);
        }
        if (DateOnly.TryParseExact(key,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var day))
            return new(6,18, (uint)day.DayNumber+31007);
        throw new FormatException("无法识别关卡");
    }

    public Puzzle(int side,int length,uint seed)
    {
        Side=side;
        Links=new ulong[side*side];
        for(int i=0;i<Links.Length;i++)
            for(int j=0;j<Links.Length;j++)
                if(Math.Abs(i%side-j%side)*Math.Abs(i/side-j/side)==2)
                    Links[i]|=Bit(j);
        uint Next(){seed^=seed<<13; seed^=seed>>17; seed^=seed<<5; return seed;}
        Route=new int[length];
        for(int trial=0;trial<512;trial++)
        {
            int at=(int)(Next()%Links.Length);
            ulong seen=Bit(at);
            Route[0]=at;
            int step=1;
            while(step<length)
            {
                var possible=Indices(Links[at]&~seen).ToArray();
                if(possible.Length==0)break;
                at=possible[Next()%possible.Length];
                Route[step++]=at;
                seen|=Bit(at);
            }
            if(step!=length) continue;
            if(trial<100 && BitOperations.PopCount(Links[Route[0]]&seen&~Bit(at))<2) continue;
            Mask=seen;
            return;
        }
        throw new InvalidOperationException("未找到地图");
    }

    public static IEnumerable<int> Indices(ulong b)
    {
        while(b!=0){yield return BitOperations.TrailingZeroCount(b); b&=b-1;}
    }

    public bool Legal(IReadOnlyList<int> path,int to)
        => to>=0 && to<Links.Length && (Links[path[^1]]&Mask&Bit(to))!=0
           && !path.Contains(to) && (to!=Finish || path.Count==Route.Length-1);

    public bool Valid(List<int>? path)
    {
        if(path==null || path.Count<1 || path.Count>Route.Length || path[0]!=Route[0])return false;
        List<int> seen=[path[0]];
        foreach(int to in path.Skip(1)){if(!Legal(seen,to))return false;seen.Add(to);}
        return true;
    }

    // Only suggest a step backed by a full continuation. A budget timeout is distinct from a dead end.
    public (int Next,bool Timeout) Hint(IReadOnlyList<int> path,int budget=40000)
    {
        if(path.Count>=Route.Length)return (-1,false);
        if(path.SequenceEqual(Route.Take(path.Count)))return (Route[path.Count],false);
        ulong left=Mask;
        foreach(int i in path) left &= ~Bit(i);
        var failed=new HashSet<(int,ulong)>();
        int found=-1;
        bool Search(int at,ulong rest)
        {
            if(rest==0)return at==Finish;
            if(--budget<0 || failed.Contains((at,rest)))return false;
            ulong connected=Bit(at),front=connected;
            while(front!=0){
                ulong union=0;
                foreach(int i in Indices(front))union|=Links[i];
                front=union&rest&~connected;
                connected|=front;
            }
            if((rest&~connected)!=0)return false;
            foreach(int i in Indices(rest&~Bit(Finish)))
                if(BitOperations.PopCount(Links[i]&(rest|Bit(at)))<2)return false;
            ulong choices=Links[at]&rest;
            if(rest!=Bit(Finish))choices&=~Bit(Finish);
            foreach(int i in Indices(choices).OrderBy(i=>BitOperations.PopCount(Links[i]&rest)))
            {
                if(Search(i,rest&~Bit(i))){if(rest==left)found=i;return true;}
                if(budget<0)return false;
            }
            failed.Add((at,rest));
            return false;
        }
        Search(path[^1],left);
        return (found,budget<0);
    }
}
