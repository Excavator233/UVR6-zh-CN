using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
class Tests {
    static System.Collections.Generic.IEnumerable<Control> Children(Control parent) {
        foreach(Control child in parent.Controls) {
            yield return child;
            foreach(var element in Children(child)) yield return element;
        }
    }
    static void Check(bool value){if(!value)throw new Exception("Unexpected state");}
    static void Reject(Action action){try {action();} catch(IOException){return;} throw new Exception("Should reject");}
    [STAThread] static int Main(string[] args) {
        if (args.Length==1 && args[0]=="discover") {
            var found=Finder.Find();
            foreach(string path in found){bool valid;int n=Pack.Inspect(path,out valid);Console.WriteLine("{0} | compatible={1} | matched={2}",path,valid,n);}
            return found.Count==0?1:0;
        }
        string root=Path.GetFullPath(Path.Combine("workbench","测试 UVR "+Guid.NewGuid().ToString("N")));
        string dir=Path.Combine(root,Pack.Sub), ts=Path.Combine(dir,"uvr6_template.ts"), a=Path.Combine(dir,Pack.Names[0]), b=Path.Combine(dir,Pack.Names[1]);
        Directory.CreateDirectory(dir);
        try {
            using (var form=new Setup(false)) {
                Check(Children(form).OfType<Label>().Count(l=>l.Text=="制作：Excavator233")==1);
                form.LoadPaths(new string[0]);
                Check(!Children(form).OfType<Button>().Single(button=>button.Text=="安装中文").Enabled);
            }
            Reject(()=>Pack.Apply(root,false));File.WriteAllText(Path.Combine(root,"UVR.exe"),"test-only");
            File.WriteAllText(ts,"old");Reject(()=>Pack.Apply(root,false));Check(!File.Exists(a));
            File.WriteAllText(b,"old");Reject(()=>Pack.Apply(root,true));Check(File.ReadAllText(b)=="old");File.Delete(b);
            Console.WriteLine("Form construction, invalid path, template mismatch, foreign file: PASS");
            if (!File.Exists(@"workbench\template.ts")) { Console.WriteLine("Local UVR template not provided; integration skipped");return 0; }
            File.Copy(@"workbench\template.ts",ts,true);bool valid;
            Check(Pack.Inspect(root,out valid)==0 && valid);
            if (File.Exists(@"workbench\font-test\theme.py") && File.Exists(@"workbench\font-test\previous.qm")) {
                string theme=Path.Combine(root,@"uvr6\ui\theme.py");
                File.Copy(@"workbench\font-test\theme.py",theme);
                File.Copy(@"workbench\font-test\previous.qm",a);
                File.Copy("qtbase_zh.qm",b);
                string original=Pack.Fingerprint(theme);
                using(var form=new Setup(false)) {
                    form.LoadPaths(new[]{root});
                    var fontBox=Children(form).OfType<CheckBox>().Single();
                    Console.WriteLine("Font: {0}; toggle enabled: {1}",form.Font.Name,fontBox.Enabled);
                    Check(Children(form).OfType<Button>().Single(x=>x.Text=="更新中文").Enabled);
                }
                Check(Pack.Legacy(root));Pack.Apply(root,false,true);
                Check(!Pack.Legacy(root) && Pack.Styled(root));
                File.Copy(theme,@"workbench\font-test\patched.py",true);
                if(File.Exists(@"workbenchont-test\prior_theme.py")) {
                    File.Copy(@"workbenchont-test\prior_theme.py",theme,true);
                    Check(Pack.OldFont(root)); Pack.Apply(root,false,true);
                    Check(!Pack.OldFont(root) && Pack.Styled(root));
                }
                Pack.Apply(root,false,false);Check(Pack.Fingerprint(theme)==original);
                Pack.Apply(root,false,true);Pack.Apply(root,true);Check(Pack.Fingerprint(theme)==original);
                File.WriteAllText(theme,"custom");File.Copy(@"workbench\font-test\previous.qm",a);
                Reject(()=>Pack.Apply(root,false,true));Check(Pack.Legacy(root)&&!File.Exists(b)&&File.ReadAllText(theme)=="custom");File.Delete(a);
                Console.WriteLine("Upgrade, font switch, exact restoration, rollback: PASS");
            }
            Pack.Apply(root,false); Pack.Apply(root,false);Check(Pack.Inspect(root,out valid)==2);
            File.Delete(a);Pack.Apply(root,false);Check(Pack.Inspect(root,out valid)==2);
            File.WriteAllText(b,"custom");Reject(()=>Pack.Apply(root,true));Check(File.Exists(a));
            File.Delete(b);Pack.Apply(root,false);File.WriteAllText(ts,"new");Pack.Apply(root,true);Check(!File.Exists(a)&&!File.Exists(b));
            Check(File.ReadAllText(ts)=="new");Console.WriteLine("Install, repeat, repair, conflict, removal after update: PASS");return 0;
        } finally {Directory.Delete(root,true);}
    }
}

