using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;

class Fix {
    struct Part {
        public int start,end;
        public Part(int a,int b){start=a;end=b;}
    }
    byte[] data;
    const int MaxSize=16777216;
    static void Require(bool ok){if(!ok)throw new InvalidDataException("存档结构不完整或不受支持");}
    int Number(ref int p,int end){
        long n=0;
        for(int j=0;j<5;j++){
            Require(p<end);
            byte v=data[p++];
            n=n*128+(v&127);
            Require(n<=int.MaxValue);
            if(v<128)return (int)n;
        }
        throw new InvalidDataException("存档数值编码错误");
    }
    Dictionary<int,Part> Read(Part part,bool root=false){
        var d=new Dictionary<int,Part>();
        int p=part.start;
        while(p<part.end){
            int id=Number(ref p,part.end);
            if(id==0){Require(p==part.end);return d;}
            int len=Number(ref p,part.end);
            Require(len<=part.end-p && !d.ContainsKey(id) && d.Count<4096);
            d.Add(id,new Part(p,p+len));p+=len;
        }
        Require(root);return d;
    }
    int Value(Part a){
        int p=a.start,n=Number(ref p,a.end);
        Require(p==a.end);return n;
    }
    string TextOf(Part a){return Encoding.ASCII.GetString(data,a.start,a.end-a.start);}
    int Locate(){
        Require(data.Length>12 && data[0]==11 && TextOf(new Part(1,12))=="LcfSaveData");
        var root=Read(new Part(12,data.Length),true);
        foreach(int k in new[]{100,101,104,108,109,111,113,114})Require(root.ContainsKey(k));
        var title=Read(root[100]);
        var sys=Read(root[101]);
        var hero=Read(root[104]);
        Require(title.ContainsKey(21) && sys.ContainsKey(32) && sys.ContainsKey(31) && hero.ContainsKey(11) && hero.ContainsKey(37));
        if(!TextOf(title[21]).Equals("le batteur",StringComparison.OrdinalIgnoreCase) ||
           !sys.Any(x=>x.Key>=72 && x.Key<=82 && TextOf(x.Value).Contains("OFF - ")))
            throw new InvalidDataException("未识别为支持的 OFF 原版存档");
        Part flags=sys[32], speed=hero[37];
        Require(Value(sys[31])==flags.end-flags.start && speed.end==speed.start+1 && Value(hero[11])>0);
        int v=Value(speed);
        if(v==4)return -1;
        if(v!=2)throw new InvalidDataException("速度 "+v+" 与此故障不符");
        if(flags.end-flags.start<224 || data[flags.start+222]!=1 || data[flags.start+223]!=0 || Value(hero[11])==234)
            throw new InvalidDataException("未确认已完成单轨车剧情");
        return speed.start;
    }
    static byte[] Load(string path){
        using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
            Require(f.Length>0 && f.Length<=MaxSize);
            var b=new BinaryReader(f).ReadBytes((int)f.Length);
            Require(b.Length==f.Length);return b;
        }
    }
    static void Write(string path,byte[] bytes){
        using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
            f.Write(bytes,0,bytes.Length);f.Flush(true);
        }
        Require(Load(path).SequenceEqual(bytes));
    }
    public int Inspect(string file){try{data=Load(file);return Locate()<0?0:1;}catch{return -1;}}
    public string Run(string path,out int code){
        code=2;
        string backup=null,temp=null;
        try{
            path=Path.GetFullPath(path);
            if(!Path.GetExtension(path).Equals(".lsd",StringComparison.OrdinalIgnoreCase))return "跳过    仅支持 .lsd 文件";
            var attr=File.GetAttributes(path);
            if((attr & (FileAttributes.Directory|FileAttributes.ReparsePoint))!=0)return "跳过    请选择普通文件";
            data=Load(path);
            int pos=Locate();
            if(pos<0){code=0;return "正常    速度 4，文件未改动";}
            if((attr & FileAttributes.ReadOnly)!=0)return "跳过    文件为只读";
            string id=Guid.NewGuid().ToString("N");
            string bak=path+"."+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+id.Substring(0,8)+".bak";
            Write(bak,data);backup=bak;
            var fixedData=(byte[])data.Clone();fixedData[pos]=4;
            temp=Path.Combine(Path.GetDirectoryName(path),id+".tmp");
            Write(temp,fixedData);
            if(!Load(path).SequenceEqual(data))throw new IOException("存档已变化，请退出游戏后重试");
            File.Replace(temp,path,null);
            temp=null;
            if(!Load(path).SequenceEqual(fixedData))throw new IOException("写入后校验失败，请检查备份");
            code=1;
            return "已修复    速度 2 → 4     备份  "+Path.GetFileName(backup);
        }catch(Exception ex){
            return (backup==null?"未处理    ":"请检查    ")+ex.Message+(backup==null?"":"    备份  "+backup);
        }finally{
            if(temp!=null)try{File.Delete(temp);}catch{}
        }
    }
}

class Window : Form {
    Color ink=Color.FromArgb(23,27,27), green=Color.FromArgb(179,241,111);
    RichTextBox log=new RichTextBox();
    Label count=new Label();
    Button drop=new Button();
    int good,changed,skip;
    Label Caption(string t,int x,int y,int w,int h,float size,Color c,bool bold=false){
        var l=new Label{Text=t,Bounds=new Rectangle(x,y,w,h),Font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=c,TextAlign=ContentAlignment.MiddleLeft};
        Controls.Add(l);return l;
    }
    ComboBox dirs=new ComboBox();
    ListBox slots=new ListBox();
    List<string> paths=new List<string>();
    Label status;
    bool manual;
    Button ActionButton(string title,int x,int y,int w,Color bg){
        var b=new Button{Text=title,Bounds=new Rectangle(x,y,w,43),BackColor=bg,ForeColor=bg==green?ink:Color.White,Cursor=Cursors.Hand,FlatStyle=FlatStyle.Flat,Font=new Font("Microsoft YaHei UI",10,FontStyle.Bold)};
        b.FlatAppearance.BorderSize=0;Controls.Add(b);return b;
    }
    static string[] Saves(string dir){
        return Directory.GetFiles(dir,"*.lsd").Where(f=>System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(f),@"^Save[0-9]{1,3}\.lsd$",System.Text.RegularExpressions.RegexOptions.IgnoreCase)).OrderBy(f=>f).ToArray();
    }
    static List<string> FindGames(){
        var found=new List<string>();
        var q=new Queue<KeyValuePair<string,int>>();
        q.Enqueue(new KeyValuePair<string,int>(Application.StartupPath,0));
        q.Enqueue(new KeyValuePair<string,int>(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),4));
        for(int n=0;n<2500 && q.Count>0;n++){
            var next=q.Dequeue();string dir=next.Key;
            try{
                if(File.Exists(Path.Combine(dir,"RPG_RT.exe"))){
                    if(Saves(dir).Any(f=>new Fix().Inspect(f)>=0) && !found.Contains(dir,StringComparer.OrdinalIgnoreCase))found.Add(dir);
                    continue;
                }
                if(next.Value>0)foreach(string sub in Directory.EnumerateDirectories(dir)){
                    if(q.Count>=2500)break;
                    if((File.GetAttributes(sub)&(FileAttributes.ReparsePoint|FileAttributes.Hidden|FileAttributes.System))==0)
                        q.Enqueue(new KeyValuePair<string,int>(sub,next.Value-1));
                }
            }catch(Exception){}
        }
        return found;
    }
    void RefreshSlots(){
        slots.Items.Clear();paths.Clear();drop.Enabled=false;
        string dir=dirs.SelectedItem as string;
        if(dir==null)return;
        int match=-1;
        try{
            foreach(string file in Saves(dir)){
                int state=new Fix().Inspect(file);
                string name=Path.GetFileNameWithoutExtension(file).Substring(4).TrimStart('0');
                if(state==1 && match<0)match=paths.Count;
                slots.Items.Add("  档案 "+name+"     "+Path.GetFileName(file)+"       "+(state==1?"速度异常，可修复":state==0?"速度正常":"无法确认，已跳过"));
                paths.Add(file);
            }
            status.Text=paths.Count==0?"这里没有找到存档，请选择含有 Save01.lsd 等文件的目录。":
                "找到 "+paths.Count+" 个存档"+(match>=0?"，请选择要修复的档案":"，没有检测到可修复的减速问题");
            if(match>=0)slots.SelectedIndex=match;
        }catch(Exception){status.Text="无法读取该目录，请重新选择。";}
    }
    void SelectDir(string dir){
        manual=true;
        if(!dirs.Items.Contains(dir))dirs.Items.Add(dir);
        dirs.SelectedItem=dir;RefreshSlots();
    }
    void AcceptPaths(string[] files){
        string dir=files.FirstOrDefault(Directory.Exists);
        string game=files.FirstOrDefault(f=>String.Equals(Path.GetFileName(f),"RPG_RT.exe",StringComparison.OrdinalIgnoreCase));
        if(dir!=null || game!=null)SelectDir(dir??Path.GetDirectoryName(Path.GetFullPath(game)));
        var saves=files.Where(f=>File.Exists(f)&&f!=game).ToArray();
        if(saves.Length>0){ProcessFiles(saves);RefreshSlots();}
    }
    public Window(string[] args){
        Text="OFF  /  存档速度修复";StartPosition=FormStartPosition.CenterScreen;
        AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(680,559);BackColor=ink;MinimumSize=Size;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Caption("OFF   /   存档速度修复",22,10,430,40,17,Color.White,true);
        Caption("原版  ·  第三区单轨车",475,12,186,36,10,green);
        Caption("存档在游戏文件夹里，和 RPG_RT.exe 放在一起。档案 1 对应 Save01.lsd。",24,53,635,26,10,Color.White);
        Caption("找不到游戏？右键单击游戏快捷方式，选择「打开文件所在的位置」。",24,79,635,26,10,Color.Silver);
        status=Caption("正在查找桌面和工具目录里的 OFF 存档…",24,115,635,27,10,green,true);
        dirs.SetBounds(27,148,625,30);dirs.Font=new Font("Microsoft YaHei UI",10);dirs.DropDownStyle=ComboBoxStyle.DropDownList;
        dirs.SelectedIndexChanged+=delegate{RefreshSlots();};Controls.Add(dirs);
        slots.SetBounds(27,185,625,98);slots.IntegralHeight=false;slots.BackColor=Color.FromArgb(35,41,41);slots.ForeColor=Color.White;slots.BorderStyle=BorderStyle.None;slots.Font=new Font("Microsoft YaHei UI",11);
        slots.SelectedIndexChanged+=delegate{int i=slots.SelectedIndex;drop.Enabled=i>=0 && i<paths.Count && new Fix().Inspect(paths[i])==1;};Controls.Add(slots);
        drop=ActionButton("备份并修复所选档案",27,296,228,green);drop.Enabled=false;
        drop.Click+=delegate{if(slots.SelectedIndex>=0)AcceptPaths(new[]{paths[slots.SelectedIndex]});};
        ActionButton("选择游戏文件夹",266,296,183,Color.FromArgb(55,65,62)).Click+=delegate{
            using(var dlg=new FolderBrowserDialog{Description="选择包含 RPG_RT.exe 和存档的游戏文件夹",ShowNewFolderButton=false})
                if(dlg.ShowDialog(this)==DialogResult.OK)SelectDir(dlg.SelectedPath);
        };
        ActionButton("选择存档文件修复",460,296,192,Color.FromArgb(55,65,62)).Click+=delegate{
            using(var dlg=new OpenFileDialog{Filter="OFF 存档 (*.lsd)|*.lsd",Multiselect=true,Title="选择要备份并修复的存档",InitialDirectory=dirs.Text})
                if(dlg.ShowDialog(this)==DialogResult.OK)AcceptPaths(dlg.FileNames);
        };
        Caption("请先退出游戏。拖入游戏文件夹可查看档案，直接拖入存档会自动备份并修复。",24,345,640,30,9,Color.Silver);
        count=Caption("处理记录",24,381,638,27,10,green,true);
        log.Bounds=new Rectangle(27,414,625,93);log.BackColor=Color.FromArgb(35,41,41);
        log.ForeColor=Color.White;log.BorderStyle=BorderStyle.None;log.ReadOnly=true;log.DetectUrls=false;
        log.Font=new Font("Microsoft YaHei UI",9);log.Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
        log.Text="自动查找只读取存档。修复时会先在原目录保存 .bak 备份。";Controls.Add(log);
        Caption("还原方法    退出游戏，复制 .bak 备份，按空槽位编号改名，如 Save10.lsd。",24,511,646,41,9,Color.Silver).Anchor=AnchorStyles.Bottom|AnchorStyles.Left;
        foreach(Control c in Controls.Cast<Control>().Concat(new Control[]{this})){
            c.AllowDrop=true;
            c.DragEnter+=delegate(object sender,DragEventArgs e){e.Effect=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;};
            c.DragDrop+=delegate(object sender,DragEventArgs e){var files=e.Data.GetData(DataFormats.FileDrop) as string[];if(files!=null)AcceptPaths(files);};
        }
        Shown+=delegate{
            if(args.Length>0)AcceptPaths(args);
            if(manual)return;
            var worker=new System.ComponentModel.BackgroundWorker();
            worker.DoWork+=delegate(object sender,System.ComponentModel.DoWorkEventArgs e){e.Result=FindGames();};
            worker.RunWorkerCompleted+=delegate(object sender,System.ComponentModel.RunWorkerCompletedEventArgs e){
                if(IsDisposed||manual)return;
                if(e.Error==null)foreach(string dir in (List<string>)e.Result)dirs.Items.Add(dir);
                if(dirs.Items.Count>0)dirs.SelectedIndex=0;
                else status.Text="未自动找到存档，请点击「选择游戏文件夹」或拖入游戏文件夹。";
            };worker.RunWorkerAsync();
        };
    }
    void ProcessFiles(string[] files){
        if(good+changed+skip==0)log.Clear();
        foreach(string file in files){
            int result;string msg=new Fix().Run(file,out result);
            if(result==1)changed++;else if(result==0)good++;else skip++;
            log.SelectionStart=log.TextLength;log.SelectionColor=result==1?green:result==0?Color.White:Color.SandyBrown;
            log.AppendText(file+"\n"+msg+"\n\n");
        }
        count.Text=String.Format("处理记录     /     已修复  {0}        正常  {1}        未处理  {2}",changed,good,skip);
        log.SelectionStart=log.TextLength;log.ScrollToCaret();
    }
    [STAThread] static int Main(string[] args){
        if(args.Length>1 && args[0]=="--batch"){
            int status=0;
            foreach(string file in args.Skip(1)){int c;new Fix().Run(file,out c);status=Math.Max(status,c);}
            return status;
        }
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Window(args));return 0;
    }
}
