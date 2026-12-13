using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Json;
namespace DPlayer;
internal sealed class PlayerWindow : Form {
    const string Website="https://www.ddownloader.tech/dplayer";
    static readonly Color Surface=Color.FromArgb(27,35,48), Ink=Color.FromArgb(234,240,248), Accent=Color.FromArgb(33,117,201);
    static readonly HttpClient Http=new(){Timeout=TimeSpan.FromSeconds(15)};
    readonly Panel video=new(){BackColor=Color.Black,Dock=DockStyle.Fill,AllowDrop=true};
    readonly Panel side=new(){Dock=DockStyle.Right,Width=260,BackColor=Surface};
    readonly ListBox playlist=new(){Dock=DockStyle.Fill,BackColor=Surface,ForeColor=Ink,BorderStyle=BorderStyle.None,AllowDrop=true};
    readonly TrackBar seek=new(){Minimum=0,Maximum=1000,Dock=DockStyle.Fill,TickStyle=TickStyle.None,AutoSize=false,Height=30};
    readonly TrackBar volume=new(){Minimum=0,Maximum=100,Value=70,Width=100,TickStyle=TickStyle.None,AutoSize=false,Height=30};
    readonly Label clock=new(){Text="00:00 / 00:00",AutoSize=true,ForeColor=Ink,Padding=new(0,9,0,0)};
    readonly Label welcome=new(){Text="DPlayer\r\n\r\nOpen or drop a media file",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,ForeColor=Color.FromArgb(180,194,213),BackColor=Color.Black,Font=new("Segoe UI",18),AllowDrop=true};
    readonly ToolTip hints=new();
    bool light;
    readonly Label status=new(){Text="Ready — Open a media file",Dock=DockStyle.Bottom,Height=26,ForeColor=Ink,Padding=new(10,5,0,0)};
    readonly ComboBox speed=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=80};
    readonly System.Windows.Forms.Timer playbackTimer=new(){Interval=350},updateTimer=new(){Interval=300000};
    readonly List<string> files=new(); readonly CancellationTokenSource lifetime=new();
    Mpv? mpv; MenuStrip? menu; int current=-1; bool dragging,fullscreen,updateBusy; string? notified;
    Rectangle previousBounds; FormWindowState previousState;
    internal int GuiTestExit {get; private set;} = 5;
    public PlayerWindow(string[] args, bool guiTest = false) {
        Text="DPlayer — by Muhammad Daud"; BackColor=Surface; ForeColor=Ink; MinimumSize=new(760,440); Size=new(1120,720); StartPosition=FormStartPosition.CenterScreen; Font=new("Segoe UI",10); KeyPreview=true; AllowDrop=true;
        try { Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch {}
        BuildUi();
        video.Controls.Add(welcome); welcome.BringToFront();
        welcome.Click+=(_,_)=>OpenFiles();
        welcome.Cursor=Cursors.Hand;
        Shown+=(_,_)=>{ try { mpv=new Mpv(video.Handle); mpv.Set("volume","70"); playbackTimer.Start(); AddFiles(args.Where(File.Exists)); if(!guiTest){updateTimer.Start(); _=CheckUpdate(false);} } catch(Exception e){if(!guiTest)MessageBox.Show(this,e.Message,"DPlayer playback error"); Close();} };
        playbackTimer.Tick+=(_,_)=>TickPlayback();
        if(guiTest){var start=Stopwatch.StartNew(); playbackTimer.Tick+=(_,_)=>{ if(mpv!=null && (mpv.Number("time-pos")??0)>0.25 && (mpv.Number("video-params/w")??0)==320 && current>=0 && !welcome.Visible && video.IsHandleCreated){GuiTestExit=0;Close();} else if(start.Elapsed>TimeSpan.FromSeconds(20)){Close();} };} updateTimer.Tick+=async(_,_)=>await CheckUpdate(false);
        FormClosed+=(_,_)=>{lifetime.Cancel();playbackTimer.Stop();updateTimer.Stop();playbackTimer.Dispose();updateTimer.Dispose();mpv?.Dispose();mpv=null;hints.Dispose();lifetime.Dispose();};
        KeyDown+=(_,e)=>{if(e.Control&&e.KeyCode==Keys.O){OpenFiles();e.SuppressKeyPress=true;} if(e.KeyCode==Keys.F11||(fullscreen&&e.KeyCode==Keys.Escape)){ToggleFullscreen();e.SuppressKeyPress=true;} if(e.KeyCode==Keys.Space&&ActiveControl is not ListBox&&ActiveControl is not Button&&ActiveControl is not ComboBox){TogglePlay();e.SuppressKeyPress=true;}};
        foreach(Control c in new Control[]{this,video,playlist,welcome}){c.DragEnter+=(_,e)=>{if(e.Data?.GetDataPresent(DataFormats.FileDrop)==true)e.Effect=DragDropEffects.Copy;};c.DragDrop+=(_,e)=>{if(e.Data?.GetData(DataFormats.FileDrop)is string[] dropped)AddFiles(dropped);};}
    }
    void BuildUi(){
        menu=new MenuStrip{BackColor=Surface,ForeColor=Ink}; ToolStripMenuItem file=new("File"),playback=new("Playback"),view=new("View"),help=new("Help");
        file.DropDownItems.Add("Open files…",null,(_,_)=>OpenFiles());file.DropDownItems.Add("Open subtitles…",null,(_,_)=>OpenSubtitle());file.DropDownItems.Add("Exit",null,(_,_)=>Close());
        playback.DropDownItems.Add("Play / Pause",null,(_,_)=>TogglePlay());playback.DropDownItems.Add("Stop",null,(_,_)=>Stop());playback.DropDownItems.Add("Next audio track",null,(_,_)=>Safe(()=>mpv?.Command("cycle","aid")));playback.DropDownItems.Add("Next subtitle track",null,(_,_)=>Safe(()=>mpv?.Command("cycle","sid")));playback.DropDownItems.Add("Fullscreen (F11)",null,(_,_)=>ToggleFullscreen());
        help.DropDownItems.Add("Check for updates",null,async(_,_)=>await CheckUpdate(true));help.DropDownItems.Add("Official website",null,(_,_)=>OpenWebsite());help.DropDownItems.Add("About DPlayer",null,(_,_)=>MessageBox.Show(this,$"DPlayer {Application.ProductVersion}\nby Muhammad Daud\nPowered by mpv and its contributors.\n{Website}","About DPlayer"));
        view.DropDownItems.Add("Switch light / dark theme",null,(_,_)=>ToggleTheme());view.DropDownItems.Add("Show / hide playlist",null,(_,_)=>side.Visible=!side.Visible);
        menu.Items.AddRange(new ToolStripItem[]{file,playback,view,help});MainMenuStrip=menu;
        side.Controls.Add(playlist);side.Controls.Add(new Label{Text="PLAYLIST",Dock=DockStyle.Top,Height=40,ForeColor=Ink,Padding=new(12,12,0,0)});playlist.DoubleClick+=(_,_)=>PlayAt(playlist.SelectedIndex);
        var controls=new Panel{Dock=DockStyle.Bottom,Height=80,BackColor=Surface,Padding=new(10,5,10,5)};
        var timeline=new TableLayoutPanel{Dock=DockStyle.Top,Height=32,ColumnCount=2};timeline.ColumnStyles.Add(new(SizeType.Percent,100));timeline.ColumnStyles.Add(new(SizeType.AutoSize));timeline.Controls.Add(seek,0,0);timeline.Controls.Add(clock,1,0);
        var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,AutoScroll=true};
        Button B(string label,string glyph,Action action){var b=new Button{Text=glyph,AccessibleName=label,Font=new("Segoe MDL2 Assets",15),Width=42,Height=34,FlatStyle=FlatStyle.Flat,BackColor=Accent,ForeColor=Color.White};b.FlatAppearance.BorderSize=0;b.Click+=(_,_)=>action();hints.SetToolTip(b,label);return b;}
        speed.Items.AddRange(new object[]{"0.5×","0.75×","1×","1.25×","1.5×","2×"});speed.SelectedIndex=2;speed.SelectedIndexChanged+=(_,_)=>Safe(()=>mpv?.Set("speed",((string?)speed.SelectedItem??"1×").TrimEnd('×')));
        volume.Scroll+=(_,_)=>Safe(()=>mpv?.Set("volume",volume.Value.ToString(CultureInfo.InvariantCulture)));seek.MouseDown+=(_,_)=>dragging=true;seek.MouseUp+=(_,_)=>{dragging=false;SeekToSlider();};seek.KeyUp+=(_,_)=>SeekToSlider();
        buttons.Controls.AddRange(new Control[]{B("Open","\uE8E5",OpenFiles),B("Previous","\uE892",()=>PlayAt(current-1)),B("Play / Pause","\uE768",TogglePlay),B("Next","\uE893",()=>PlayAt(current+1)),B("Stop","\uE71A",Stop),B("Mute","\uE74F",()=>Safe(()=>mpv?.Command("cycle","mute"))),volume,speed,B("Fullscreen","\uE740",ToggleFullscreen)});
        controls.Controls.Add(buttons);controls.Controls.Add(timeline);Controls.Add(video);Controls.Add(side);Controls.Add(controls);Controls.Add(status);Controls.Add(menu);
    }
    void ToggleTheme(){
        light=!light; var bg=light?Color.FromArgb(240,244,249):Surface; var fg=light?Color.FromArgb(26,35,48):Ink;
        void Apply(Control c){if(c==video||c==welcome||c is Button)return;c.BackColor=bg;c.ForeColor=fg;foreach(Control child in c.Controls)Apply(child);}
        Apply(this);
    }
    void Safe(Action action){try{action();}catch(Exception e){status.Text=e.Message;}}
    void OpenFiles(){using var d=new OpenFileDialog{Multiselect=true,Filter="Media files|*.mp4;*.mkv;*.avi;*.mov;*.webm;*.mp3;*.flac;*.wav;*.aac;*.m4a;*.ogg;*.wmv;*.ts|All files|*.*"};if(d.ShowDialog(this)==DialogResult.OK)AddFiles(d.FileNames);}
    void OpenSubtitle(){using var d=new OpenFileDialog{Filter="Subtitle files|*.srt;*.ass;*.ssa;*.vtt|All files|*.*"};if(d.ShowDialog(this)==DialogResult.OK)Safe(()=>mpv?.Command("sub-add",d.FileName,"select"));}
    void AddFiles(IEnumerable<string> paths){int first=files.Count;foreach(var p in paths.Where(File.Exists)){var full=Path.GetFullPath(p);files.Add(full);playlist.Items.Add(Path.GetFileName(full));}if(files.Count>first&&current<0)PlayAt(first);}
    void PlayAt(int index){if(index<0||index>=files.Count||mpv==null)return;Safe(()=>{current=index;welcome.Visible=false;playlist.SelectedIndex=index;mpv.Command("loadfile",files[index],"replace");mpv.Set("pause","no");Text=$"{Path.GetFileName(files[index])} — DPlayer";status.Text=$"Opening {Path.GetFileName(files[index])}";});}
    void Stop(){Safe(()=>mpv?.Command("stop"));current=-1;welcome.Visible=true;}
    void TogglePlay(){if(current<0){if(files.Count>0)PlayAt(Math.Max(0,playlist.SelectedIndex));else OpenFiles();}else Safe(()=>mpv?.Command("cycle","pause"));}
    void SeekToSlider(){if(mpv?.Number("duration")is double d&&d>0)Safe(()=>mpv.Command("seek",(d*seek.Value/1000).ToString(CultureInfo.InvariantCulture),"absolute+exact"));}
    void TickPlayback(){if(mpv==null)return;foreach(var e in mpv.Events()){if(e.Error<0)status.Text=Mpv.Error(e.Error);else if(e.Id==8)status.Text="Playing · DPlayer";else if(e.Id==7&&e.Reason==0){if(current>=0&&current+1<files.Count)PlayAt(current+1);else{current=-1;welcome.Visible=true;status.Text="Playback finished";}}}var t=mpv.Number("time-pos")??0;var d=mpv.Number("duration")??0;clock.Text=$"{FormatTime(t)} / {FormatTime(d)}";if(!dragging)seek.Value=d>0?(int)Math.Clamp(t/d*1000,0,1000):0;}
    static string FormatTime(double s){var t=TimeSpan.FromSeconds(Math.Clamp(s,0,10000000));return t.TotalHours>=1?$"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}":$"{t.Minutes:00}:{t.Seconds:00}";}
    void ToggleFullscreen(){fullscreen=!fullscreen;if(fullscreen){previousBounds=Bounds;previousState=WindowState;WindowState=FormWindowState.Normal;FormBorderStyle=FormBorderStyle.None;WindowState=FormWindowState.Maximized;}else{WindowState=FormWindowState.Normal;FormBorderStyle=FormBorderStyle.Sizable;Bounds=previousBounds;WindowState=previousState;}if(menu!=null)menu.Visible=!fullscreen;side.Visible=!fullscreen;status.Visible=!fullscreen;}
    void OpenWebsite()=>Safe(()=>Process.Start(new ProcessStartInfo(Website){UseShellExecute=true}));
    sealed record Feed(string Version);
    async Task CheckUpdate(bool manual){if(updateBusy)return;updateBusy=true;try{using var req=new HttpRequestMessage(HttpMethod.Get,Website+"/updates/latest.json");req.Headers.CacheControl=new(){NoCache=true};using var res=await Http.SendAsync(req,lifetime.Token);res.EnsureSuccessStatusCode();var feed=await res.Content.ReadFromJsonAsync<Feed>(cancellationToken:lifetime.Token);if(!Version.TryParse(feed?.Version,out var latest)||!Version.TryParse(Application.ProductVersion.Split('+')[0],out var installed))throw new InvalidDataException("Invalid version feed.");if(latest>installed){if((manual||notified!=latest.ToString())&&!IsDisposed){notified=latest.ToString();if(MessageBox.Show(this,$"DPlayer {latest} is available. Open official download page?","DPlayer update",MessageBoxButtons.YesNo,MessageBoxIcon.Information)==DialogResult.Yes)OpenWebsite();}}else if(manual&&!IsDisposed)MessageBox.Show(this,"You are using the latest available version.","DPlayer update");}catch(Exception)when(!manual||IsDisposed){}catch(Exception){MessageBox.Show(this,"Unable to check for updates. Visit the official website or try again later.","DPlayer update");}finally{updateBusy=false;}}
}
