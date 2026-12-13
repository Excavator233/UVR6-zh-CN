using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Microsoft.Win32;
using System.Diagnostics;
using System.Windows.Forms;
using System.Drawing;
[assembly: AssemblyVersion("1.2.1.0")]
[assembly: AssemblyCompany("Excavator233")]
[assembly: AssemblyProduct("UVR6 简体中文语言包")]
[assembly: AssemblyDescription("简体中文语言包安装与卸载 · 制作：Excavator233")]

static class Finder {
    public static List<string> Find() {
        var found = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        Action<string> add = delegate(string p) {
            if (String.IsNullOrWhiteSpace(p)) return;
            try {
                p = Environment.ExpandEnvironmentVariables(p.Trim().Trim('"'));
                if (p.Length < 3 || p[1] != ':' || p[2] != '\\') return;
                p = Path.GetFullPath(p).TrimEnd('\\');
                if (File.Exists(Path.Combine(p,"UVR.exe")) && Directory.Exists(Path.Combine(p,Pack.Sub))) found.Add(p);
            } catch (Exception) { /* Ignore malformed discovery metadata. */ }
        };
        foreach (var hive in new[]{RegistryHive.CurrentUser,RegistryHive.LocalMachine})
        foreach (var view in new[]{RegistryView.Registry32,RegistryView.Registry64}) try {
            using (var baseKey=RegistryKey.OpenBaseKey(hive,view))
            using (var list=baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")) {
                if (list==null) continue;
                foreach (string key in list.GetSubKeyNames()) try {
                    using (var item=list.OpenSubKey(key)) {
                        if (item==null) continue;
                        string name=Convert.ToString(item.GetValue("DisplayName"));
                        if (name.IndexOf("Ultimate Vocal Remover",StringComparison.OrdinalIgnoreCase)<0 && !name.StartsWith("UVR",StringComparison.OrdinalIgnoreCase)) continue;
                        add(item.GetValue("InstallLocation") as string);
                        string icon=Convert.ToString(item.GetValue("DisplayIcon"));
                        if (icon.Length>0) add(Path.GetDirectoryName(icon.Split(',')[0].Trim('"')));
                    }
                } catch (Exception) { continue; }
            }
        } catch (Exception) { continue; }
        try {
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            foreach (var f in new[]{Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.CommonDesktopDirectory,Environment.SpecialFolder.Programs,Environment.SpecialFolder.CommonPrograms}) {
                var path=Environment.GetFolderPath(f);
                if (Directory.Exists(path)) Links(path,shell,add,f==Environment.SpecialFolder.Programs || f==Environment.SpecialFolder.CommonPrograms ? 3 : 0);
            }
        } catch (Exception) { /* A policy may disable Windows Script Host. */ }
        foreach (var f in new[]{Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.ProgramFilesX86,Environment.SpecialFolder.LocalApplicationData}) {
            string p=Environment.GetFolderPath(f);
            add(Path.Combine(p,"Ultimate Vocal Remover 6"));
            add(Path.Combine(p,"Programs","Ultimate Vocal Remover 6"));
        }
        return found.ToList();
    }
    static void Links(string dir,object com,Action<string> add,int depth) {
        try {
            dynamic shell=com;
            foreach (string link in Directory.GetFiles(dir,"*.lnk")) try {
                var name=Path.GetFileNameWithoutExtension(link).ToLowerInvariant();
                if (!name.Contains("uvr") && !name.Contains("vocal remover")) continue;
                string target=shell.CreateShortcut(link).TargetPath;
                if (String.Equals(Path.GetFileName(target),"UVR.exe",StringComparison.OrdinalIgnoreCase)) add(Path.GetDirectoryName(target));
            } catch (Exception) { continue; }
            if (depth>0) foreach (string child in Directory.GetDirectories(dir))
                if ((File.GetAttributes(child)&FileAttributes.ReparsePoint)==0) Links(child,com,add,depth-1);
        } catch (Exception) { return; }
    }
}

static class Pack {
    public const string Sub=@"uvr6\ui\translations";
    public const string Template="0A525AE62B5985181E043119F1A92BD615845211F8CEAC1CD9703EAA92E47F00";
    public static readonly string[] Names={"uvr6_zh.qm","qtbase_zh.qm"};
    const string Previous="5E2B5DF736D9582A4540AE180D5B00E8972F5D75E062371B6CFEE4328AAC78EE";
    const string Original="9BB93AE069DE9F3DD46FA5FAC4BFE72155C25E896FFFF91650EF5BDB1FA001BA", Patched="0D5C8123E31DEC112666C8D2FCAE13988F9357B0207948192820D6CE137C683F", PriorStyle="03587ADF1C76657D0246DA3B6259120620EE865BDED41620E06672D01A559E1C";
    const string BeforeA="    if _available(wanted) or QGuiApplication.instance() is None:", AfterA="    if _fonts_loaded.get(\"__zh_dengxian__\"):\r\n        return _fonts_loaded[\"__zh_dengxian__\"]\r\n    if _available(wanted) or QGuiApplication.instance() is None:";
    const string BeforeB="    _fonts_loaded = loaded or {\"__none__\": \"\"}", AfterB="    _fonts_loaded = loaded or {\"__none__\": \"\"}\r\n    if sys.platform == \"win32\":\r\n        windir = os.environ.get(\"WINDIR\")\r\n        families = []\r\n        if windir:\r\n            for file in (\"Deng.ttf\", \"Dengb.ttf\"):\r\n                font_id = QFontDatabase.addApplicationFont(str(Path(windir) / \"Fonts\" / file))\r\n                if font_id >= 0:\r\n                    families.extend(QFontDatabase.applicationFontFamilies(font_id))\r\n        for family in (\"DengXian\", \"\\u7b49\\u7ebf\"):\r\n            if family in families or family in QFontDatabase.families():\r\n                _fonts_loaded[\"__zh_dengxian__\"] = family\r\n                break";
    const string PriorB="    _fonts_loaded = loaded or {\"__none__\": \"\"}\r\n    if \"DengXian\" in QFontDatabase.families():\r\n        _fonts_loaded[\"__zh_dengxian__\"] = \"DengXian\"";
    static string Theme(string root) { return Path.Combine(root,@"uvr6\ui\theme.py"); }
    public static string Fingerprint(string path) {
        if (!File.Exists(path) || (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0) return "";
        return Hash(File.OpenRead(path));
    }
    public static bool CanStyle(string root) {string h=Fingerprint(Theme(root));return h==Original || h==Patched || h==PriorStyle;}
    public static bool Styled(string root) {string h=Fingerprint(Theme(root));return h==Patched || h==PriorStyle;}
    public static bool OldFont(string root) {return Fingerprint(Theme(root))==PriorStyle;}
    public static bool Legacy(string root) {return Fingerprint(Path.Combine(root,Sub,Names[0]))==Previous;}
    static void ReplaceChecked(string path,byte[] bytes,string expected) {
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) output.Write(bytes,0,bytes.Length);
            if(Fingerprint(tmp)!=Hash(new MemoryStream(bytes)) || Fingerprint(path)!=expected) throw new IOException("文件已变化，请重新检查。");
            File.Replace(tmp,path,null);
        } finally { if(File.Exists(tmp))File.Delete(tmp); }
    }
    static void SetFont(string root,bool enable) {
        string path=Theme(root), hash=Fingerprint(path);
        if(hash==(enable?Patched:Original))return;
        if(hash!=Original && hash!=Patched && hash!=PriorStyle)throw new IOException("主题文件不是已验证的版本，未修改字体。");
        var text=File.ReadAllText(path);
        var original=hash==Original?text:text.Replace(AfterA,BeforeA).Replace(hash==PriorStyle?PriorB:AfterB,BeforeB);
        var result=enable?original.Replace(BeforeA,AfterA).Replace(BeforeB,AfterB):original;
        var bytes=System.Text.Encoding.UTF8.GetBytes(result);
        if(Hash(new MemoryStream(bytes))!=(enable?Patched:Original))throw new IOException("字体变更校验失败。");
        ReplaceChecked(path,bytes,hash);
    }
    static string Hash(Stream stream) {
        using (stream) using (var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
    }
    static Stream Resource(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }
    static string Expected(string name) {
        string hash=Hash(Resource(name));
        using (var sr=new StreamReader(Resource("SHA256SUMS"))) {
            if (!sr.ReadToEnd().ToUpperInvariant().Split('\n').Any(x=>x.Trim()==hash+"  "+name.ToUpperInvariant())) throw new IOException("安装包校验失败，请重新下载。");
        }
        return hash;
    }
    public static int Inspect(string root,out bool compatible) {
        if (!File.Exists(Path.Combine(root,"UVR.exe"))) throw new IOException("请选择包含 UVR.exe 的目录。");
        string dir=root;
        foreach (var part in Sub.Split('\\')) {
            dir=Path.Combine(dir,part);
            if (!Directory.Exists(dir)) throw new IOException("未找到 UVR6 翻译目录。");
            if ((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0) throw new IOException("翻译目录为链接，为安全起见已停止。");
        }
        var ts=Path.Combine(dir,"uvr6_template.ts");
        compatible=File.Exists(ts) && Hash(File.OpenRead(ts))==Template;
        int count=0;
        foreach (string n in Names) {
            string dest=Path.Combine(dir,n), expected=Expected(n);
            if (Directory.Exists(dest)) throw new IOException("同名目录冲突："+n);
            if (!File.Exists(dest)) continue;
            if ((File.GetAttributes(dest)&FileAttributes.ReparsePoint)!=0 || (Hash(File.OpenRead(dest))!=expected && !(n==Names[0] && Legacy(root))))
                throw new IOException("已有其他版本的 "+n+"，不会覆盖或删除。");
            count++;
        }
        return count;
    }
    static void Write(string file,string name) {
        using (Stream input=Resource(name)) using (var output=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
            input.CopyTo(output);
        }
    }
    public static void Apply(string root,bool remove,bool useFont=false) {
        bool ok; Inspect(root,out ok);
        if (!remove && !ok) throw new IOException("模板不匹配，未安装。");
        string dir=Path.Combine(root,Sub);
        var changed=new Stack<string>();
        bool hadFont=Styled(root);
        byte[] fontBackup=null;
        byte[] previous=null;
        string oldPath=Path.Combine(dir,Names[0]);
        try {
            foreach (string n in Names) {
                var dest=Path.Combine(dir,n);
                if (n==Names[0] && Legacy(root)) {
                    var backup=File.ReadAllBytes(dest);
                    if(Hash(new MemoryStream(backup))!=Previous)throw new IOException("旧版文件已变化。");
                    if(remove)File.Delete(dest);
                    else using(var input=Resource(n))using(var buffer=new MemoryStream()) {
                        input.CopyTo(buffer);ReplaceChecked(dest,buffer.ToArray(),Previous);
                    }
                    previous=backup;continue;
                }
                if (remove) {
                    if (!File.Exists(dest)) continue;
                    if (Hash(File.OpenRead(dest))!=Expected(n)) throw new IOException("文件已变化："+n);
                    File.Delete(dest);
                } else {
                    if (File.Exists(dest)) continue;
                    string tmp=Path.Combine(dir,Guid.NewGuid().ToString("N")+".tmp");
                    try {
                        Write(tmp,n);
                        if (Hash(File.OpenRead(tmp))!=Expected(n)) throw new IOException("写入校验失败。");
                        File.Move(tmp,dest);
                    } finally { if (File.Exists(tmp)) File.Delete(tmp); }
                }
                changed.Push(n);
            }
            if(hadFont!=(!remove && useFont) || (!remove && useFont && OldFont(root))) {
                var backup=File.ReadAllBytes(Theme(root));
                SetFont(root,!remove && useFont);fontBackup=backup;
            }
            if ((!remove && Legacy(root)) || Inspect(root,out ok)!=(remove?0:2)) throw new IOException("安装状态发生变化，请重试。");
        } catch (Exception error) {
            var failed=new List<string>();
            if(fontBackup!=null)try {ReplaceChecked(Theme(root),fontBackup,remove||!useFont?Original:Patched);}catch(Exception){failed.Add("theme.py");}
            if(previous!=null)try {
                if(remove) {using(var tmp=new FileStream(oldPath,FileMode.CreateNew))tmp.Write(previous,0,previous.Length);}
                else ReplaceChecked(oldPath,previous,Expected(Names[0]));
            }catch(Exception){failed.Add(Names[0]);}
            foreach (var n in changed) try {
                var file=Path.Combine(dir,n);
                if (remove) Write(file,n);
                else if (Hash(File.OpenRead(file))==Expected(n)) File.Delete(file);
                else failed.Add(n);
            } catch (Exception) { failed.Add(n); }
            if (failed.Count>0) throw new IOException(error.Message+"\n回滚未完成，请检查："+String.Join(", ",failed));
            throw;
        }
    }
}

sealed class Setup : Form {
    readonly CheckBox deng=new CheckBox { Text="UVR 界面使用等线（调整主题文件）",AutoSize=true,Enabled=false,Margin=new Padding(0,0,0,8) };
    readonly ComboBox paths=new ComboBox();
    readonly TextBox fullPath=new TextBox();
    readonly Label status, detail, pathHelp, note;
    readonly Button install,remove;
    readonly TableLayoutPanel body;
    readonly Panel scroll;
    static readonly Color Ink=Color.FromArgb(21,42,56), Teal=Color.FromArgb(0,105,100), Muted=Color.FromArgb(76,95,106), Paper=Color.FromArgb(243,247,248);
    static TableLayoutPanel Stack() {
        var t=new TableLayoutPanel { AutoSize=true, AutoSizeMode=AutoSizeMode.GrowAndShrink, Dock=DockStyle.Top, ColumnCount=1, GrowStyle=TableLayoutPanelGrowStyle.AddRows, Margin=Padding.Empty };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100)); return t;
    }
    static Label Copy(string text,Color color,Font font,int after) {
        return new Label { Text=text, ForeColor=color, Font=font, AutoSize=true, UseMnemonic=false, Margin=new Padding(0,0,0,after), Anchor=AnchorStyles.Left };
    }
    static void Add(TableLayoutPanel t,Control c) {
        int row=t.RowCount++; t.RowStyles.Add(new RowStyle(SizeType.AutoSize));t.Controls.Add(c,0,row);
    }
    Button ActionButton(string title,bool primary,EventHandler action) {
        var b=new Button { Text=title,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(14,7,14,7),BackColor=primary?Teal:Color.White,ForeColor=primary?Color.White:Ink,FlatStyle=FlatStyle.Flat,UseVisualStyleBackColor=false,Margin=new Padding(0,0,10,0) };
        b.FlatAppearance.BorderColor=primary?Teal:Color.FromArgb(197,213,219);b.Click+=action;return b;
    }
    public Setup() : this(true) {}
    internal Setup(bool discover) {
        SuspendLayout();Text="UVR6 简体中文语言包 · v1.2.1";StartPosition=FormStartPosition.CenterScreen;
        AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        Font=new Font(FontFamily.Families.Any(f=>f.Name=="等线" || f.Name=="DengXian")?"DengXian":"Microsoft YaHei UI",10);ClientSize=new Size(620,530);ShowIcon=false;BackColor=Color.White;
        var titleFont=new Font(Font.FontFamily,17,FontStyle.Bold);
        var sectionFont=new Font(Font.FontFamily,12,FontStyle.Bold);
        var shell=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Margin=Padding.Empty };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));shell.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(shell);
        var header=Stack();header.Padding=new Padding(30,18,30,16);header.BackColor=Ink;header.Dock=DockStyle.Fill;
        Add(header,Copy("简体中文语言包",Color.White,titleFont,6));
        Add(header,Copy("制作：Excavator233",Color.FromArgb(181,212,219),Font,0));
        shell.Controls.Add(header,0,0);

        scroll=new Panel { Dock=DockStyle.Fill,AutoScroll=true,Margin=Padding.Empty,BackColor=Paper };
        shell.Controls.Add(scroll,0,1);
        body=Stack();body.Padding=new Padding(30,17,30,14);scroll.Controls.Add(body);

        pathHelp=Copy("核对目录，或浏览选择 UVR.exe。",Muted,Font,10);
        var chooser=new TableLayoutPanel {AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Dock=DockStyle.Top,ColumnCount=2,Margin=new Padding(0,0,0,12)};
        chooser.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));chooser.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        paths.DropDownStyle=ComboBoxStyle.DropDownList;paths.Dock=DockStyle.Top;paths.Margin=new Padding(0,0,0,10);paths.AccessibleName="选择已找到的 UVR6 安装目录";
        paths.Visible=false;
        paths.SelectedIndexChanged+=delegate{RefreshState();};
        var browse=ActionButton("浏览…",false,Browse);browse.Margin=Padding.Empty;chooser.Controls.Add(browse,1,0);chooser.Controls.Add(Copy("安装位置",Ink,sectionFont,0),0,0);Add(body,chooser);Add(body,pathHelp);Add(body,paths);
        fullPath.Multiline=true;fullPath.ReadOnly=true;fullPath.WordWrap=true;fullPath.ScrollBars=ScrollBars.Vertical;
        fullPath.BackColor=Color.White;fullPath.ForeColor=Ink;fullPath.AccessibleName="完整安装路径，可选中复制";
        fullPath.Dock=DockStyle.Top;fullPath.Height=43;fullPath.Margin=new Padding(0,0,0,13);Add(body,fullPath);

        var panel=Stack();panel.Dock=DockStyle.Top;panel.Padding=new Padding(16,12,16,13);panel.Margin=new Padding(0,0,0,14);panel.BackColor=Color.White;
        status=Copy("正在查找 UVR6…",Teal,sectionFont,4);detail=Copy("",Muted,Font,0);
        Add(panel,status);Add(panel,detail);Add(body,panel);
        Add(body,deng);
        deng.CheckedChanged+=delegate {if(deng.Enabled && paths.SelectedIndex>=0) RefreshState(false);};
        note=Copy("请先退出 UVR。卸载时会还原本版修改的字体。",Muted,Font,0);Add(body,note);
        scroll.SizeChanged+=delegate { FitText(); };

        var footer=new TableLayoutPanel { Dock=DockStyle.Fill,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=4,Padding=new Padding(30,14,30,17),Margin=Padding.Empty };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        remove=ActionButton("卸载语言包",false,delegate{Run(true);});footer.Controls.Add(remove,0,0);
        var close=ActionButton("关闭",false,delegate{Close();});close.DialogResult=DialogResult.Cancel;CancelButton=close;footer.Controls.Add(close,2,0);
        install=ActionButton("安装中文",true,delegate{Run(false);});install.Margin=Padding.Empty;footer.Controls.Add(install,3,0);
        shell.Controls.Add(footer,0,2);install.Enabled=remove.Enabled=false;
        Shown+=delegate {
            fullPath.Height=fullPath.Font.Height*3+6;
            var area=Screen.FromControl(this).WorkingArea;
            Size=new Size(Math.Min(Width,area.Width),Math.Min(Height,area.Height));
            MinimumSize=new Size(Math.Min(Width,ScalePx(540)),Math.Min(Height,ScalePx(365)));
            if (discover) {
                LoadPaths(Finder.Find());
            }
            FitText();
        };
        ResumeLayout(true); FitText();
    }
    int ScalePx(int value) {return (int)Math.Ceiling(value*CurrentAutoScaleDimensions.Width/96f);}
    void FitText() {
        int width=Math.Max(1,scroll.ClientSize.Width-body.Padding.Horizontal-SystemInformation.VerticalScrollBarWidth);
        foreach (var label in new[]{pathHelp,note,status,detail}) {
            if (label==null) continue;
            int available=width-(label==status||label==detail?label.Parent.Padding.Horizontal:0);
            var max=new Size(Math.Max(1,available),0);
            if (label.MaximumSize!=max) label.MaximumSize=max;
        }
        int dropWidth=Math.Max(paths.Width,scroll.ClientSize.Width-body.Padding.Horizontal-4);
        if (dropWidth>0) paths.DropDownWidth=dropWidth;
    }
    internal void LoadPaths(IEnumerable<string> candidates) {
        paths.Items.AddRange(candidates.ToArray());
        paths.Visible=paths.Items.Count>1;
        if (paths.Items.Count==1) paths.SelectedIndex=0;
        else {
            fullPath.Text="未选择安装位置";
            ShowStatus(paths.Items.Count==0?"未找到 UVR6":"找到多个安装位置",paths.Items.Count==0?"点击“浏览”，选择安装目录中的 UVR.exe。":"从下拉列表选择要安装中文的 UVR6。",false);
        }
    }
    void Browse(object sender,EventArgs e) {
        using (var d=new OpenFileDialog { Title="请选择 UVR6 目录中的 UVR.exe",Filter="UVR 主程序 (UVR.exe)|UVR.exe",CheckFileExists=true,DereferenceLinks=true }) {
            if(d.ShowDialog(this)!=DialogResult.OK)return;
            var root=Path.GetDirectoryName(d.FileName);
            if(!paths.Items.Contains(root))paths.Items.Add(root);
            paths.Visible=paths.Items.Count>1;
            paths.SelectedItem=root;
        }
    }
    void ShowStatus(string heading,string description,bool error) {
        status.ForeColor=error?Color.Firebrick:Teal;status.Text=heading;detail.Text=description;FitText();
    }
    void RefreshState(bool reset=true) {
        if(reset)deng.Enabled=false;
        install.Enabled=remove.Enabled=false;install.Text="安装中文";
        fullPath.Text=paths.Text;fullPath.Select(0,0);fullPath.ScrollToCaret();
        if(paths.SelectedIndex<0)return;
        try {
            bool ok;int n=Pack.Inspect(paths.Text,out ok);
            bool old=Pack.Legacy(paths.Text), styled=Pack.Styled(paths.Text), refreshFont=Pack.OldFont(paths.Text);
            if(reset) {
                deng.Checked=styled;
                deng.Enabled=ok && Pack.CanStyle(paths.Text) && (styled || Font.FontFamily.Name=="DengXian" || Font.FontFamily.Name=="等线");
            }
            install.Enabled=ok && (n<2 || old || styled!=deng.Checked || refreshFont);remove.Enabled=n>0 || styled;
            if(n==2)install.Text=old?"更新中文":refreshFont && deng.Checked?"修复等线":"应用字体";
            if(n==1)install.Text="补全安装";
            if(!ok)ShowStatus("版本不兼容",n>0?"模板不匹配。仍可卸载本版语言文件。":"模板不匹配，未写入任何文件。",true);
            else if(old)ShowStatus("可更新中文语言包","已识别旧版，更新时会保留模型、预设和音频。",false);
            else if(n==2 && refreshFont && deng.Checked)ShowStatus("检测到旧版字体补丁","点击“修复等线”，重启 UVR 后生效。",false);
            else if(n==2 && styled!=deng.Checked)ShowStatus("字体设置已更改","点击“应用字体”，重启 UVR 后生效。",false);
            else if(n==2)ShowStatus("中文已安装","启动 UVR，在 Settings → Language 选择中文。",false);
            else if(n==1)ShowStatus("可以补全安装","已找到一个匹配的文件，点击“补全安装”继续。",false);
            else ShowStatus("版本匹配，可以安装","确认上面的路径后，点击“安装中文”。",false);
        } catch(Exception e) {ShowStatus("无法使用此目录",e.Message,true);}
    }
    void Run(bool uninstall) {
        string root=paths.Text;
        try {
            if (Process.GetProcessesByName("UVR").Length>0) {MessageBox.Show(this,"请先退出 UVR，再重试。","UVR 正在运行");return;}
            string action=uninstall?"卸载匹配本版哈希的语言文件（含手动安装的文件）":"安装简体中文语言包";
            if(!uninstall && Pack.Legacy(root))action="更新简体中文语言包";
            if(!uninstall && deng.Checked)action+="，并将 UVR 主界面字体设为等线（修改 theme.py，影响所有语言）";
            else if(Pack.Styled(root))action+="，并还原原始 theme.py";
            if (MessageBox.Show(this,action+"？\n\n"+root,"确认目标",MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK) return;
            Pack.Apply(root,uninstall,deng.Checked);
            MessageBox.Show(this,uninstall?"已移除本版语言文件。":"安装成功。请启动 UVR，打开 Settings → Language，选择中文。","UVR6 简体中文语言包");
        } catch(Exception e) {MessageBox.Show(this,e.Message+(e is UnauthorizedAccessException?"\n目标目录不可写，请检查目录权限。":""),"操作未完成",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        RefreshState();
    }
    [STAThread] static void Main() {Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Setup());}
}
