using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Net;
using System.Net.Http;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Runtime.InteropServices;

static class NativeApp {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string cls,string title);
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
 [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd,int cmd);
 [STAThread] static void Main(string[] args){if(args.Length==2&&args[0]=="--snapshot-demo")Environment.SetEnvironmentVariable("CHRONOS_NATIVE_DEMO","1");Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);using(var mutex=new System.Threading.Mutex(false,"Local\\ChronosAgentNativeUI"+(Environment.GetEnvironmentVariable("CHRONOS_NATIVE_DEMO")=="1"?".Demo":""))){if(!mutex.WaitOne(0,false)){var window=FindWindow(null,"Chronos Agent · 电脑采集器");ShowWindow(window,9);SetForegroundWindow(window);return;}if(args.Length==2&&args[0]=="--snapshot-demo"&&Environment.GetEnvironmentVariable("CHRONOS_NATIVE_DEMO")=="1"){using(var form=new ControlWindow()){form.Show();var until=DateTime.UtcNow.AddSeconds(2);while(DateTime.UtcNow<until){Application.DoEvents();System.Threading.Thread.Sleep(10);}using(var bitmap=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(bitmap,new Rectangle(Point.Empty,form.Size));bitmap.Save(args[1],System.Drawing.Imaging.ImageFormat.Png);}form.Close();}}else Application.Run(new ControlWindow());}}
}
sealed class AgentSkin {
 public Color Ink, Muted, Surface, Background, Accent, Line, Edge, Edge2, Good, Warning, Danger;
 public bool Dark, Tactical;
 public string Key;
 public int Radius { get { return Tactical ? 2 : 16; } }
 public int ControlRadius { get { return Tactical ? 2 : 8; } }

 public static string ReadTheme(){
  if(Environment.GetEnvironmentVariable("CHRONOS_NATIVE_DEMO")=="1")
   return Environment.GetEnvironmentVariable("CHRONOS_NATIVE_THEME") ?? "arknightsDark";
  using(var key=Registry.CurrentUser.OpenSubKey(@"Software\ChronosAgents"))
   return key==null?"arknightsDark":Convert.ToString(key.GetValue("Theme","arknightsDark"));
 }
 public AgentSkin(string theme){Apply(theme);}
 public void Apply(string theme){
  Key=Array.IndexOf(new[]{"workbenchLight","workbenchDark","arknightsLight","arknightsDark"},theme)<0?"arknightsDark":theme;
  Dark=Key.EndsWith("Dark",StringComparison.Ordinal);Tactical=Key.StartsWith("arknights",StringComparison.Ordinal);
  Ink=Tone("ink");Muted=Tone("muted");Surface=Tone("surface");Background=Tone("canvas");
  Accent=Tone("accent");Line=Tone("line");Edge=Tone("edge");Edge2=Tone("edge2");
  Good=Tone("good");Warning=Tone("warning");Danger=Tone("danger");
 }
 Color Tone(string role){return ColorTranslator.FromHtml(DesktopDesign.Palette(Key,role));}
 public static Color Blend(Color a,Color b,float t){
  return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));
 }
 public GraphicsPath CardOutline(Rectangle r){
  if(!Tactical)return Round(r,Radius);
  var outline=new GraphicsPath();
  outline.AddPolygon(new[]{new Point(r.Left,r.Top),new Point(r.Right-11,r.Top),
   new Point(r.Right,r.Top+11),new Point(r.Right,r.Bottom),new Point(r.Left,r.Bottom)});
  return outline;
 }
 public static GraphicsPath Round(Rectangle r,int radius){
  var p=new GraphicsPath();int d=Math.Max(2,Math.Min(radius*2,Math.Min(r.Width,r.Height)));
  p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);
  p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
 }
}

sealed class GlassPanel:Panel {
 public AgentSkin Skin;
 public int Tint;
 public GlassPanel(){
  SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.SupportsTransparentBackColor,true);
  BackColor=Color.Transparent;Padding=new Padding(12);
 }
 protected override void OnPaintBackground(PaintEventArgs e){
  base.OnPaintBackground(e);
  var r=new Rectangle(1,1,Width-3,Height-3);
  if(Skin==null||r.Width<14||r.Height<14)return;
  e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
  using(var outline=Skin.CardOutline(r))
  using(var gradient=new LinearGradientBrush(r,AgentSkin.Blend(Skin.Surface,Tint%2==0?Skin.Edge:Skin.Edge2,Skin.Dark?.10f:.36f),Skin.Surface,35f))
  using(var line=new Pen(Skin.Line))
  using(var highlight=new Pen(Skin.Accent)){
   e.Graphics.FillPath(gradient,outline);
   e.Graphics.DrawPath(line,outline);
   e.Graphics.DrawLine(highlight, r.Left+13, r.Top+7, r.Left+44, r.Top+7);
  }
 }
}

class ControlWindow : Form {
 readonly bool demo=Environment.GetEnvironmentVariable("CHRONOS_NATIVE_DEMO")=="1";
 readonly HttpClient client;readonly JavaScriptSerializer json=new JavaScriptSerializer();
 readonly string data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"ChronosAgents");
 TextBox password=new TextBox(),hub=new TextBox(),code=new TextBox();NumericUpDown interval=new NumericUpDown();
 Label status=new Label(),metrics=new Label(),notice=new Label();CheckBox processes=new CheckBox(),addresses=new CheckBox(),hostname=new CheckBox(),battery=new CheckBox(),startup=new CheckBox();
 readonly AgentSkin skin=new AgentSkin(AgentSkin.ReadTheme());readonly Label cpuValue=new Label(),memValue=new Label(),netValue=new Label(),cpuNote=new Label(),memNote=new Label(),netNote=new Label();readonly TextBox device=new TextBox();readonly NumericUpDown timeout=new NumericUpDown();Button login,save,pair,pause,upload;Dictionary<string,object> config;string csrf="";bool busy=false,paused=false;Timer timer=new Timer();
 Dictionary<string,object> Dict(object x){return x as Dictionary<string,object> ?? new Dictionary<string,object>();}
 string Str(Dictionary<string,object> d,string k){return d.ContainsKey(k)&&d[k]!=null?Convert.ToString(d[k]):"";}
 bool Flag(Dictionary<string,object>d,string k){return d.ContainsKey(k)&&d[k] is bool&&(bool)d[k];}
 public ControlWindow(){
 Text="Chronos Agent · 电脑采集器"+(demo?" · 虚构演示":"");ClientSize=new Size(760,640);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.None;Font=new Font(DesktopDesign.FontName,9);DoubleBuffered=true;ForeColor=skin.Ink;try{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);}catch{}
 var shell=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(16),ColumnCount=1,BackColor=Color.Transparent};shell.RowStyles.Add(new RowStyle(SizeType.Absolute,58));shell.RowStyles.Add(new RowStyle(SizeType.Absolute,91));shell.RowStyles.Add(new RowStyle(SizeType.Absolute,55));shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));shell.RowStyles.Add(new RowStyle(SizeType.Absolute,26));Controls.Add(shell);
 var header=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,BackColor=Color.Transparent};header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,155));var brand=Flow(new PictureBox{Image=Icon.ToBitmap(),SizeMode=PictureBoxSizeMode.Zoom,Size=new Size(36,36)},Heading("电脑采集器",16,true));header.Controls.Add(brand,0,0);var themeNames=new[]{"工作台蓝 · 浅色","工作台蓝 · 深色","明日方舟 · 浅色","明日方舟 · 深色"};
 var themes=new[]{"workbenchLight","workbenchDark","arknightsLight","arknightsDark"};
 var appearance=new GlassButton{Skin=skin,Text=themeNames[Array.IndexOf(themes,skin.Key)]+"  ▾",Width=143,Anchor=AnchorStyles.Right};
 appearance.Click+=(sender,e)=>{
  var menu=new ContextMenuStrip();
  {
   menu.BackColor=skin.Surface;menu.ForeColor=skin.Ink;menu.ShowImageMargin=false;
   menu.RenderMode=ToolStripRenderMode.System;
   for(int i=0;i<themes.Length;i++){
    int choice=i;
    var item=new ToolStripMenuItem(themeNames[i]){ForeColor=skin.Ink,BackColor=skin.Surface,Checked=themes[i]==skin.Key};
    item.Click+=(target,click)=>{
     skin.Apply(themes[choice]);appearance.Text=themeNames[choice]+"  ▾";
     if(!demo)using(var key=Registry.CurrentUser.CreateSubKey(@"Software\ChronosAgents"))key.SetValue("Theme",skin.Key);
     ApplyTheme(this);Invalidate(true);
    };
    menu.Items.Add(item);
   }
   appearance.ContextMenuStrip=menu;
   menu.Closed+=(target,closed)=>{appearance.ContextMenuStrip=null;BeginInvoke(new Action(menu.Dispose));};
   menu.Show(appearance,0,appearance.Height);
  }
 };
 header.Controls.Add(appearance,1,0);shell.Controls.Add(header,0,0);
 var metricRow=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,BackColor=Color.Transparent};for(int i=0;i<3;i++)metricRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,33.333f));MetricCard(metricRow,"CPU",cpuValue,cpuNote,0);MetricCard(metricRow,"内存",memValue,memNote,1);MetricCard(metricRow,"网络下载",netValue,netNote,2);shell.Controls.Add(metricRow,0,1);
 status.AutoSize=true;status.Font=new Font(Font.FontFamily,9,FontStyle.Bold);status.Text="等待采集状态";var stateRow=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,BackColor=Color.Transparent};stateRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));stateRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,220));stateRow.Controls.Add(status,0,0);pause=MakeButton("暂停上传",async()=>{var next=new Dictionary<string,object>(config);next["paused"]=!paused;await Api("/api/local/config",next);await Refresh(true);});upload=MakeButton("立即上传",async()=>{await Api("/api/local/upload",new{});notice.Text="已请求采样；重试退避仍然生效";});stateRow.Controls.Add(Flow(pause,upload),1,0);shell.Controls.Add(stateRow,0,2);
 var body=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,BackColor=Color.Transparent};body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,54));body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,46));shell.Controls.Add(body,0,3);
 var left=Stack();var connection=Card(0);connection.Controls.Add(left);body.Controls.Add(connection,0,0);left.Controls.Add(Heading("连接采集中心",13,true));left.Controls.Add(Heading("连接信息由 Windows 加密保存",8,false));Field(left,"服务器 HTTPS 根地址",hub);device.ReadOnly=true;Field(left,"设备 ID（配对后自动绑定）",device);code.UseSystemPasswordChar=true;Field(left,"一次性配对码",code);password.UseSystemPasswordChar=true;Field(left,"本机管理密码（首次解锁）",password);
 login=MakeButton("解锁",async()=>await Login());pair=MakeButton("配对设备",async()=>{await Api("/api/local/pair",new{hub=hub.Text.Trim(),code=code.Text.Trim(),ca_pem=Str(config,"ca_pem")});code.Clear();await Refresh(true);});left.Controls.Add(Flow(login,pair));notice.AutoSize=false;notice.Height=36;notice.Dock=DockStyle.Top;notice.AutoEllipsis=true;notice.ForeColor=skin.Muted;left.Controls.Add(notice);
 var right=Stack();var controls=Card(1);controls.Controls.Add(right);body.Controls.Add(controls,1,0);right.Controls.Add(Heading("采集控制",13,true));right.Controls.Add(Heading("暂停时停止采样与上传",8,false));interval.Minimum=10;interval.Maximum=300;timeout.Minimum=5;timeout.Maximum=60;var numbers=new TableLayoutPanel{Dock=DockStyle.Top,Height=55,ColumnCount=2,BackColor=Color.Transparent};numbers.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));numbers.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));var n1=Stack();var n2=Stack();n1.Controls.Add(Heading("间隔 / 秒",9,false));n1.Controls.Add(interval);n2.Controls.Add(Heading("超时 / 秒",9,false));n2.Controls.Add(timeout);numbers.Controls.Add(n1,0,0);numbers.Controls.Add(n2,1,0);right.Controls.Add(numbers);
 SetCheck(startup,"登录 Windows 后自动运行");startup.Checked=demo || Startup();right.Controls.Add(startup);SetCheck(battery,"电池供电时暂停");right.Controls.Add(battery);SetCheck(processes,"上传进程名称与资源占用");right.Controls.Add(processes);SetCheck(addresses,"上传网卡 IP 地址");right.Controls.Add(addresses);SetCheck(hostname,"上传主机名");right.Controls.Add(hostname);
 save=MakeButton("保存并应用",async()=>{var next=new Dictionary<string,object>(config);next["interval"]=(int)interval.Value;next["timeout"]=(int)timeout.Value;next["processes"]=processes.Checked;next["addresses"]=addresses.Checked;next["hostname"]=hostname.Checked;next["pause_on_battery"]=battery.Checked;await Api("/api/local/config",next);if(!demo)SetStartup(startup.Checked);await Refresh(true);notice.Text="设置已保存";});right.Controls.Add(Flow(save));shell.Controls.Add(Heading("关闭窗口后继续在托盘运行 · 仅主动上传，设备凭据加密保存",8,false),0,4);
 ApplyTheme(this);
 ScaleForDpi();
 client=new HttpClient(new HttpClientHandler{CookieContainer=new CookieContainer(),AllowAutoRedirect=false}){BaseAddress=new Uri("http://127.0.0.1:17860"),Timeout=TimeSpan.FromSeconds(20)};
 timer.Interval=5000;timer.Tick+=async(s,e)=>{if(Visible&&WindowState!=FormWindowState.Minimized&&!busy&&config!=null){busy=true;try{await Refresh(false);}catch{notice.Text="暂时无法读取采集器状态，保留现有设置";}finally{busy=false;}}};
 Shown+=async(s,e)=>{ ApplyTheme(this);try{if(demo){password.Text="fictional-demo-password";await Login();return;}var p=Path.Combine(data,"native-password.dpapi");if(File.Exists(p)){password.Text=Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(p),null,DataProtectionScope.CurrentUser));await Login();}}catch{notice.Text="请重新输入本机管理密码";}timer.Start();};
 FormClosed+=(s,e)=>{timer.Stop();timer.Dispose();client.Dispose();};EnabledControls(false);
 }
 protected override void OnPaintBackground(PaintEventArgs e){
  var r=ClientRectangle;if(r.Width<1||r.Height<1)return;
  using(var brush=new LinearGradientBrush(r,AgentSkin.Blend(skin.Background,skin.Edge,skin.Dark?.055f:.34f),skin.Background,115f))
   e.Graphics.FillRectangle(brush,r);
  if(skin.Tactical)using(var grid=new Pen(Color.FromArgb(skin.Dark?15:22,skin.Muted))){
   for(int x=0;x<r.Width;x+=22)e.Graphics.DrawLine(grid,x,0,x,r.Height);
   for(int y=0;y<r.Height;y+=22)e.Graphics.DrawLine(grid,0,y,r.Width,y);
  }
 }
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr handle,int attribute,ref int value,int size);
 void ApplyTheme(Control root){
  if(root is Label)root.ForeColor=root==status?stateTone:root.Font.Size<=9?skin.Muted:skin.Ink;
  else root.ForeColor=skin.Ink;
  if(root is TextBox || root is NumericUpDown || root is ComboBox)root.BackColor=skin.Surface;
  if(root is TextBox)((TextBox)root).BorderStyle=BorderStyle.FixedSingle;
  foreach(Control child in root.Controls)ApplyTheme(child);
  if(root==this && IsHandleCreated){int dark=skin.Dark?1:0;DwmSetWindowAttribute(Handle,20,ref dark,4);}
 }
 Color stateTone {get{return paused?skin.Warning:online?skin.Good:skin.Muted;}}
 bool online;
 void ScaleForDpi(){float dpi;using(var g=CreateGraphics())dpi=g.DpiX/96f;var work=Screen.FromControl(this).WorkingArea;float f=Math.Min(dpi,Math.Min((work.Width-40)/760f,(work.Height-70)/640f));Scale(new SizeF(f,f));ClientSize=new Size((int)(760*f),(int)(640*f));}
 Label Heading(string text,float size,bool bold){return new Label{Text=text,AutoSize=true,Font=new Font(Font.FontFamily,size,bold?FontStyle.Bold:FontStyle.Regular),BackColor=Color.Transparent,ForeColor=size<=9?skin.Muted:skin.Ink,Margin=new Padding(0,0,0,5)};}
 TableLayoutPanel Stack(){var t=new TableLayoutPanel{AutoSize=true,Dock=DockStyle.Top,ColumnCount=1,BackColor=Color.Transparent};t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));return t;}
 GlassPanel Card(int tint){return new GlassPanel{Skin=skin,Tint=tint,Dock=DockStyle.Fill,Margin=new Padding(0,0,10,8)};}
 void Field(TableLayoutPanel host,string name,Control control){var box=new TableLayoutPanel{Dock=DockStyle.Top,Height=45,ColumnCount=1,BackColor=Color.Transparent,Margin=new Padding(0,2,0,0)};box.RowStyles.Add(new RowStyle(SizeType.Absolute,18));box.RowStyles.Add(new RowStyle(SizeType.Absolute,26));box.Controls.Add(Heading(name,8,false));control.Dock=DockStyle.Top;box.Controls.Add(control);host.Controls.Add(box);}
 void MetricCard(TableLayoutPanel host,string name,Label value,Label note,int column){var card=Card(column);card.Padding=new Padding(12,5,12,5);var stack=Stack();stack.Controls.Add(Heading(name,9,false));value.Text="—";value.Font=new Font("Cascadia Mono",16,FontStyle.Bold);value.Height=34;value.Dock=DockStyle.Top;value.BackColor=Color.Transparent;note.Height=20;note.Dock=DockStyle.Top;note.Font=new Font(Font.FontFamily,8);note.BackColor=Color.Transparent;stack.Controls.Add(value);stack.Controls.Add(note);card.Controls.Add(stack);host.Controls.Add(card,column,0);}
 FlowLayoutPanel Flow(params Control[] controls){var flow=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Top,WrapContents=true,Margin=new Padding(0,3,0,3)};foreach(var c in controls){c.Margin=new Padding(0,2,12,2);flow.Controls.Add(c);}return flow;}
 void SetCheck(CheckBox c,string text){c.Text=text;c.AutoSize=true;c.BackColor=Color.Transparent;c.Margin=new Padding(0,3,0,5);}
 void AddField(TableLayoutPanel table,string text,Control control){int row=table.RowCount++;table.RowStyles.Add(new RowStyle(SizeType.AutoSize));var label=new Label{Text=text,AutoSize=true,Anchor=AnchorStyles.Top|AnchorStyles.Left,Margin=new Padding(0,8,14,6)};control.Margin=new Padding(0,4,0,4);table.Controls.Add(label,0,row);table.Controls.Add(control,1,row);}
 Button MakeButton(string text,Func<Task> action){var b=new GlassButton{Skin=skin,Text=text,AutoSize=true,Padding=new Padding(12,6,12,6),Primary=text=="保存并应用"||text=="立即上传"};b.Click+=async(s,e)=>{if(busy)return;busy=true;b.Enabled=false;try{await action();}catch(Exception ex){notice.Text=ex.Message;}finally{busy=false;b.Enabled=true;}};return b;}
 async Task<Dictionary<string,object>> Api(string path,object body=null){if(demo){await Task.Yield();if(path=="/api/session")return new Dictionary<string,object>{{"initialized",true}};if(path=="/api/login")return new Dictionary<string,object>{{"csrf","fictional"}};if(path=="/api/local/status")return json.Deserialize<Dictionary<string,object>>("{\"config\":{\"hub\":\"https://hub.example.com\",\"device_id\":\"demo-pc\",\"interval\":10},\"status\":{\"state\":\"online · 虚构演示\",\"successes\":128,\"sample\":{\"metrics\":{\"cpu\":{\"status\":\"supported\",\"data\":{\"percent\":12.4}},\"memory\":{\"status\":\"supported\",\"data\":{\"percent\":36.8}},\"network\":{\"status\":\"supported\",\"data\":{\"rx_bytes_per_second\":4718592}}}}}}");return new Dictionary<string,object>();}using(var request=new HttpRequestMessage(body==null?HttpMethod.Get:HttpMethod.Post,path)){if(body!=null){request.Content=new StringContent(json.Serialize(body),Encoding.UTF8,"application/json");request.Headers.Add("Origin","http://127.0.0.1:17860");if(csrf!="")request.Headers.Add("X-CSRF-Token",csrf);}using(var response=await client.SendAsync(request)){var raw=await response.Content.ReadAsStringAsync();if(!response.IsSuccessStatusCode){if(response.StatusCode==HttpStatusCode.Unauthorized){config=null;EnabledControls(false);}throw new Exception("操作未完成（HTTP "+(int)response.StatusCode+"），请检查密码、配对码或连接状态");}return json.Deserialize<Dictionary<string,object>>(raw);}}}
 async Task Login(){var session=await Api("/api/session");var path=Flag(session,"initialized")?"/api/login":"/api/setup";string bootstrap="";if(path=="/api/setup")bootstrap=File.ReadAllText(Path.Combine(data,"bootstrap-secret")).Trim();var result=await Api(path,new{password=password.Text,bootstrap=bootstrap});csrf=Str(result,"csrf");if(!demo){Directory.CreateDirectory(data);File.WriteAllBytes(Path.Combine(data,"native-password.dpapi"),ProtectedData.Protect(Encoding.UTF8.GetBytes(password.Text),null,DataProtectionScope.CurrentUser));}password.Clear();login.Text="重新解锁";await Refresh(true);notice.Text="已解锁，本机设置通过原生窗口管理";}
 async Task Refresh(bool fields){var result=await Api("/api/local/status");config=Dict(result["config"]);var state=Dict(result["status"]);paused=Flag(config,"paused");var current=Str(state,"state");online=current.StartsWith("online",StringComparison.Ordinal);
 status.Text=(paused?"已暂停":online?"上传正常":current=="waiting"?"等待采集":current)+"  ·  成功上报 "+Str(state,"successes")+" 次";
 status.ForeColor=stateTone;pause.Text=paused?"恢复上传":"暂停上传";var sample=Dict(state.ContainsKey("sample")?state["sample"]:null);var metric=Dict(sample.ContainsKey("metrics")?sample["metrics"]:null);cpuValue.Text=Percent(metric,"cpu");memValue.Text=Percent(metric,"memory");cpuNote.Text="当前使用率";memNote.Text="当前使用率";var net=Dict(metric.ContainsKey("network")?metric["network"]:null);var netData=Dict(net.ContainsKey("data")?net["data"]:null);double rx;netValue.Text=double.TryParse(Str(netData,"rx_bytes_per_second"),out rx)?(rx/1048576).ToString("F1")+" MB/s":"—";netNote.Text="实时速率";if(fields){hub.Text=Str(config,"hub");device.Text=Str(config,"device_id");int seconds;timeout.Value=int.TryParse(Str(config,"timeout"),out seconds)?Math.Max(5,Math.Min(60,seconds)):12;interval.Value=int.TryParse(Str(config,"interval"),out seconds)?Math.Max(10,Math.Min(300,seconds)):10;processes.Checked=Flag(config,"processes");addresses.Checked=Flag(config,"addresses");hostname.Checked=Flag(config,"hostname");battery.Checked=Flag(config,"pause_on_battery");}EnabledControls(true);}
 string Percent(Dictionary<string,object> m,string name){if(!m.ContainsKey(name))return "—";var block=Dict(m[name]);if(Str(block,"status")!="supported")return "—";var d=Dict(block.ContainsKey("data")?block["data"]:null);double value;return double.TryParse(Str(d,"percent"),out value)?value.ToString("F1")+"%":"—";}
 void EnabledControls(bool value){save.Enabled=pair.Enabled=pause.Enabled=upload.Enabled=value;}
 bool Startup(){using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))return key!=null&&key.GetValue("ChronosAgent")!=null;}
 void SetStartup(bool value){using(var key=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")){if(value)key.SetValue("ChronosAgent","\""+Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"chronos-agent.exe")+"\" --data \""+data+"\"");else key.DeleteValue("ChronosAgent",false);}}
}
