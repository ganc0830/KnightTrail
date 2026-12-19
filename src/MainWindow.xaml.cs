using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Automation;
using ShapePath = System.Windows.Shapes.Path;

namespace KnightTrail;

public partial class MainWindow : Window
{
    readonly SaveFile store=new(SaveFile.Home);
    readonly Profile user;
    Puzzle p;
    Run R=>user.Current;
    bool Won=>R.Steps.Count==p.Route.Length;
    int page,tip=-1;
    readonly string[] chapters=["初见","环行","远望"];
    static Brush ColorOf(string hex)=>(Brush)new BrushConverter().ConvertFromString(hex)!;
    static readonly Brush Pale=ColorOf("#e5f1ff"),Quiet=ColorOf("#f5f5f7"),Dim=ColorOf("#d2d2d7");
    const string Horse="M 6,29 L 27,29 L 26,25 L 22,24 C 29,14 23,6 14,6 L 12,2 L 10,8 L 3,17 L 6,21 L 13,17 L 14,15 C 15,20 8,20 8,25 L 6,25 Z M 10,11 A 1.4,1.4 0 1 0 12.8,11 A 1.4,1.4 0 1 0 10,11";
    const string Star="M16,1 L20,12 L31,16 L20,20 L16,31 L12,20 L1,16 L12,12 Z";
    const string Flag="M5,30 V2 H8 V4 Q13,0 19,4 Q23,7 29,3 V18 Q24,22 18,19 Q13,16 8,20 V30 Z";

    public MainWindow()
    {
        InitializeComponent();
        user=store.Load();
        p=user.Select(user.Key);
        if(int.TryParse(user.Key,out int n))page=(n-1)/12;
        Status.Text=store.Notice==""?"进度仅保存在本机":store.Notice;
        Render();
        Closing+=(_,e)=>{ if(!Save() && !Ui.Confirm(this,"仍然关闭","进度尚未保存。取消后可返回棋盘。"))e.Cancel=true; };
        PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Z && Keyboard.Modifiers==ModifierKeys.Control)Undo(this,e);
            else if(e.Key==Key.Y && Keyboard.Modifiers==ModifierKeys.Control)Redo(this,e);
            else if(e.Key==Key.H && Keyboard.Modifiers==ModifierKeys.None)Hint(this,e);
            else return;
            e.Handled=true;
        };
    }
    bool Save(){
        try{store.Save(user); Status.Text="已保存到本机"; return true;}
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or NotSupportedException){
            Status.Text="保存失败，请检查存档目录";Status.ToolTip=e.Message;return false;
        }
    }
    void Change(string key){
        p=user.Select(key);
        if(int.TryParse(key,out int n))page=(n-1)/12;
        Update();
    }
    void Update(){tip=-1;Render();Save();}
    void Daily(object sender,RoutedEventArgs e)=>Change(Puzzle.Today);
    void Undo(object sender,RoutedEventArgs e){if(R.Steps.Count>1){R.Undo();Update();}}
    void Redo(object sender,RoutedEventArgs e){if(R.Redo.Count>0){R.Forward(p);Update();}}
    void Reset(object sender,RoutedEventArgs e){
        if(R.Steps.Count>1 && !Won && !Ui.Confirm(this,"重玩本关","本次路线和提示次数会清空，通关记录保留。"))return;
        R.Restart(p);Update();
    }
    void ToggleLines(object sender,RoutedEventArgs e){user.Lines=!user.Lines;Render();Save();}
    void Help(object sender,RoutedEventArgs e)=>Ui.Confirm(this,"玩法","从马所在的位置出发，横走两格再竖走一格，或竖走两格再横走一格。中间可以跨过任何格子。\n\n蓝圈标出可跳的位置。每格只停一次，走完所有星位再去旗帜。按 H 提示，Ctrl+Z 撤销，Ctrl+Y 重做。",false);
    void Hint(object sender,RoutedEventArgs e){
        if(Won){
            if(int.TryParse(user.Key,out var n) && n<Puzzle.Count) Change((n+1).ToString());
            else Change(Enumerable.Range(1,36).Select(i=>i.ToString()).FirstOrDefault(k=>user.Runs.GetValueOrDefault(k)?.Best==null)??"1");
            return;
        }
        if(tip>=0){Render();return;}
        var hint=p.Hint(R.Steps);
        if(hint.Next<0){Message.Text=hint.Timeout?"搜索暂未完成，试试撤销一步。":"这条路线走不到终点，试试撤销一步。";return;}
        tip=hint.Next;
        R.Hints++;
        Render();Save();
    }
    void Tap(int i){
        if(Won)return;
        if(R.Move(p,i)){Update();return;}
        Message.Text=i==p.Finish?"旗帜要留到最后一跳。":R.Steps.Contains(i)?"这里已经点亮，请选蓝圈。":"走“日”字，跳到蓝圈中的星位。";
    }

    void Navigation(){
        Tabs.Children.Clear(); Levels.Children.Clear();
        for(int t=0;t<3;t++){
            int tab=t;
            var b=new Button{Content=chapters[t],Padding=new Thickness(5),Margin=new Thickness(2),Background=t==page?Pale:Quiet,Foreground=t==page?Ui.Blue:Ui.Ink};
            b.Click+=(_,_)=>{page=tab;Navigation();};Tabs.Children.Add(b);
        }
        int cleared=Enumerable.Range(1,36).Count(n=>user.Runs.GetValueOrDefault(n.ToString())?.Best!=null);
        Cleared.Text=$"已通过  {cleared} / 36";
        for(int i=0;i<12;i++){
            int number=page*12+i+1;
            string k=number.ToString();
            bool current=k==user.Key,done=user.Runs.GetValueOrDefault(k)?.Best!=null;
            var b=new Button{Content=number.ToString("00")+(done?" ✓":""),Style=(Style)FindResource("Slot"),FontWeight=FontWeights.SemiBold,
                Background=current?Ui.Blue:done?Pale:Quiet,Foreground=current?Brushes.White:done?Ui.Blue:Ui.Ink,BorderThickness=new Thickness(0)};
            AutomationProperties.SetName(b,"第 "+k+" 关");
            b.Click+=(_,_)=>Change(k);Levels.Children.Add(b);
        }
    }

    void Render(){
        bool normal=int.TryParse(user.Key,out int n);
        TitleLabel.Text=normal?$"{chapters[(n-1)/12]}  ·  第 {n:00} 关":$"每日一局  ·  {user.Key}";
        Score.Text=$"{R.Steps.Count} / {p.Route.Length}";
        Meter.Width=264.0*R.Steps.Count/p.Route.Length;
        Best.Text=$"提示 {R.Hints} 次    ·    "+(R.Best==null?"尚未通过":R.Best==0?"独立通关":$"最少提示 {R.Best} 次");
        UndoBtn.IsEnabled=R.Steps.Count>1;RedoBtn.IsEnabled=R.Redo.Count>0;
        Trail.Content=user.Lines?"隐藏轨迹":"显示轨迹";
        HintBtn.Content=Won?(normal&&n<36?"下一关":"返回闯关"):"提示";
        Navigation();
        Board.Children.Clear();Layer.Children.Clear();
        Board.Rows=Board.Columns=p.Side;
        double cell=480.0/p.Side;
        Point Center(int i)=>new((i%p.Side+0.5)*cell,(i/p.Side+0.5)*cell);
        var valid=new List<int>();
        for(int i=0;i<p.Links.Length;i++){
            int pos=i;
            if((p.Mask&Puzzle.Bit(i))==0){
                Board.Children.Add(new Ellipse{Fill=Dim,Width=6,Height=6});continue;
            }
            int order=R.Steps.IndexOf(i);
            bool active=i==R.Steps[^1],available=p.Legal(R.Steps,i),flag=i==p.Finish;
            if(available)valid.Add(i);
            var button=new Button{Style=(Style)FindResource("Slot"),Background=tip==i?Pale:Quiet,BorderThickness=new Thickness(0),Focusable=available,ToolTip=p.Label(i)};
            string mark=active?"骑士":flag?"终点":order>=0?"已点亮":"星位";
            AutomationProperties.SetName(button,$"{p.Label(i)} {mark}");
            button.Click+=(_,_)=>Tap(pos);
            Board.Children.Add(button);
        }
        if(user.Lines)
            for(int j=1;j<R.Steps.Count;j++){
                var a=Center(R.Steps[j-1]);var b=Center(R.Steps[j]);
                Layer.Children.Add(new Line{X1=a.X,Y1=a.Y,X2=b.X,Y2=b.Y,Stroke=Ui.Blue,StrokeThickness=3,Opacity=0.33});
            }
        foreach(int i in Puzzle.Indices(p.Mask)){
            var c=Center(i);int order=R.Steps.IndexOf(i);
            bool here=i==R.Steps[^1],can=valid.Contains(i),flag=i==p.Finish;
            double size=cell*0.62;
            var disk=new Border{Width=size,Height=size,CornerRadius=new(size/2),
                Background=here||tip==i?Ui.Blue:order>=0?Pale:can?Brushes.White:Quiet,
                BorderBrush=can?Ui.Blue:Brushes.Transparent,BorderThickness=new Thickness(can?2.5:0)};
            if(order>=0&&!here)disk.Child=new TextBlock{Text=(order+1).ToString(),FontSize=17,FontWeight=FontWeights.SemiBold,Foreground=Ui.Blue,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
            else {
                double scale=here?0.64:flag?0.53:0.39;
                disk.Child=new ShapePath{Data=Geometry.Parse(here?Horse:flag?Flag:Star),Stretch=Stretch.Uniform,
                  Fill=here||tip==i?Brushes.White:flag?Ui.Ink:can?Ui.Blue:ColorOf("#95959b"),Width=size*scale,Height=size*scale};
            }
            Canvas.SetLeft(disk,c.X-size/2);Canvas.SetTop(disk,c.Y-size/2);Layer.Children.Add(disk);
        }
        Message.Text=Won?(R.Hints==0?"一气呵成！全程没有使用提示。":"全图点亮，已抵达终点。"):
          valid.Count==0?"暂时无路可走，撤销一步试试。":tip>=0?$"试试 {p.Label(tip)}，蓝色实心星位能通向终点。":
          R.Steps.Count==p.Route.Length-1?"最后一跳，前往旗帜。":$"还有 {valid.Count} 个落点可选，跳到蓝圈里。";
    }
}
