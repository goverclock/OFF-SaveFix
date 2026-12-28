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
    static void Require(bool ok){if(!ok)throw new InvalidDataException(Ui.InvalidFile);}
    int Number(ref int p,int end){
        long n=0;
        for(int j=0;j<5;j++){
            Require(p<end);
            byte v=data[p++];
            n=n*128+(v&127);
            Require(n<=int.MaxValue);
            if(v<128)return (int)n;
        }
        throw new InvalidDataException(Ui.InvalidNumber);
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
            throw new InvalidDataException(Ui.UnknownGame);
        Part flags=sys[32], speed=hero[37];
        Require(Value(sys[31])==flags.end-flags.start && speed.end==speed.start+1 && Value(hero[11])>0);
        int v=Value(speed);
        if(v==4)return -1;
        if(v!=2)throw new InvalidDataException(Ui.Speed+v+Ui.Mismatch);
        if(flags.end-flags.start<224 || data[flags.start+222]!=1 || data[flags.start+223]!=0 || Value(hero[11])==234)
            throw new InvalidDataException(Ui.Story);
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
            if(!Path.GetExtension(path).Equals(".lsd",StringComparison.OrdinalIgnoreCase))return Ui.WrongType;
            var attr=File.GetAttributes(path);
            if((attr & (FileAttributes.Directory|FileAttributes.ReparsePoint))!=0)return Ui.RegularFile;
            data=Load(path);
            int pos=Locate();
            if(pos<0){code=0;return Ui.Normal;}
            if((attr & FileAttributes.ReadOnly)!=0)return Ui.ReadOnly;
            string id=Guid.NewGuid().ToString("N");
            string bak=path+"."+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+id.Substring(0,8)+".bak";
            Write(bak,data);backup=bak;
            var fixedData=(byte[])data.Clone();fixedData[pos]=4;
            temp=Path.Combine(Path.GetDirectoryName(path),id+".tmp");
            Write(temp,fixedData);
            if(!Load(path).SequenceEqual(data))throw new IOException(Ui.Changed);
            File.Replace(temp,path,null);
            temp=null;
            if(!Load(path).SequenceEqual(fixedData))throw new IOException(Ui.Verify);
            code=1;
            return Ui.Fixed+Path.GetFileName(backup);
        }catch(Exception ex){
            return (backup==null?Ui.Skipped:Ui.Check)+ex.Message+(backup==null?"":Ui.Backup+backup);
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
        var l=new Label{Text=t,Bounds=new Rectangle(x,y,w,h),Font=new Font(Ui.FontName,size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=c,TextAlign=ContentAlignment.MiddleLeft};
        Controls.Add(l);return l;
    }
    ComboBox dirs=new ComboBox();
    ListBox slots=new ListBox();
    List<string> paths=new List<string>();
    Label status;
    bool manual;
    Button ActionButton(string title,int x,int y,int w,Color bg){
        var b=new Button{Text=title,Bounds=new Rectangle(x,y,w,43),BackColor=bg,ForeColor=bg==green?ink:Color.White,Cursor=Cursors.Hand,FlatStyle=FlatStyle.Flat,Font=new Font(Ui.FontName,10,FontStyle.Bold)};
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
                slots.Items.Add(Ui.Slot+name+"     "+Path.GetFileName(file)+"       "+(state==1?Ui.Slow:state==0?Ui.Healthy:Ui.Unknown));
                paths.Add(file);
            }
            status.Text=paths.Count==0?Ui.Empty:
                Ui.Found+paths.Count+Ui.Files+(match>=0?Ui.Select:Ui.NoneSlow);
            if(match>=0)slots.SelectedIndex=match;
        }catch(Exception){status.Text=Ui.Unreadable;}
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
        Text=Ui.Title;StartPosition=FormStartPosition.CenterScreen;
        AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(680,559);BackColor=ink;MinimumSize=Size;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Caption(Ui.Heading,22,10,430,40,17,Color.White,true);
        Caption(Ui.Zone,475,12,186,36,10,green);
        Caption(Ui.Location,24,53,635,26,10,Color.White);
        Caption(Ui.Shortcut,24,79,635,26,10,Color.Silver);
        status=Caption(Ui.Scanning,24,115,635,27,10,green,true);
        dirs.SetBounds(27,148,625,30);dirs.Font=new Font(Ui.FontName,10);dirs.DropDownStyle=ComboBoxStyle.DropDownList;
        dirs.SelectedIndexChanged+=delegate{RefreshSlots();};Controls.Add(dirs);
        slots.SetBounds(27,185,625,98);slots.IntegralHeight=false;slots.BackColor=Color.FromArgb(35,41,41);slots.ForeColor=Color.White;slots.BorderStyle=BorderStyle.None;slots.Font=new Font(Ui.FontName,11);
        slots.SelectedIndexChanged+=delegate{int i=slots.SelectedIndex;drop.Enabled=i>=0 && i<paths.Count && new Fix().Inspect(paths[i])==1;};Controls.Add(slots);
        drop=ActionButton(Ui.Repair,27,296,228,green);drop.Enabled=false;
        drop.Click+=delegate{if(slots.SelectedIndex>=0)AcceptPaths(new[]{paths[slots.SelectedIndex]});};
        ActionButton(Ui.Folder,266,296,183,Color.FromArgb(55,65,62)).Click+=delegate{
            using(var dlg=new FolderBrowserDialog{Description=Ui.ChooseFolder,ShowNewFolderButton=false})
                if(dlg.ShowDialog(this)==DialogResult.OK)SelectDir(dlg.SelectedPath);
        };
        ActionButton(Ui.PickFiles,460,296,192,Color.FromArgb(55,65,62)).Click+=delegate{
            using(var dlg=new OpenFileDialog{Filter=Ui.Filter,Multiselect=true,Title=Ui.ChooseFiles,InitialDirectory=dirs.Text})
                if(dlg.ShowDialog(this)==DialogResult.OK)AcceptPaths(dlg.FileNames);
        };
        Caption(Ui.Drag,24,345,640,30,9,Color.Silver);
        count=Caption(Ui.Log,24,381,638,27,10,green,true);
        log.Bounds=new Rectangle(27,414,625,93);log.BackColor=Color.FromArgb(35,41,41);
        log.ForeColor=Color.White;log.BorderStyle=BorderStyle.None;log.ReadOnly=true;log.DetectUrls=false;
        log.Font=new Font(Ui.FontName,9);log.Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
        log.Text=Ui.Notice;Controls.Add(log);
        Caption(Ui.Restore,24,511,646,41,9,Color.Silver).Anchor=AnchorStyles.Bottom|AnchorStyles.Left;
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
                else status.Text=Ui.Manual;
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
        count.Text=String.Format(Ui.Summary,changed,good,skip);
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
