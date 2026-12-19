using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Automation;
using System.Windows.Threading;

namespace DesktopGremlin
{
    internal sealed class PetMenu : Window
    {
        static readonly string Root = AppDomain.CurrentDomain.BaseDirectory;
        static readonly string LanguageFile = Path.Combine(Root, "menu-language.txt");
        static PetMenu current;
        internal static event Action LanguageChanged;
        internal static bool English { get; private set; } = ReadLanguage();
        static bool ReadLanguage()
        {
            try { return File.Exists(LanguageFile) && File.ReadAllText(LanguageFile).Trim()=="en"; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
        internal static string T(string zh,string en) { return English ? en : zh; }
        static SolidColorBrush ColorOf(string hex) { return (SolidColorBrush)new BrushConverter().ConvertFromString(hex); }
        static readonly Brush Pink=ColorOf("#E86A9B"), Ink=ColorOf("#5A2C40"), Soft=ColorOf("#FFEAF3"),
            Accent=ColorOf("#C8447B"), Line=ColorOf("#F2A7C3"), Light=ColorOf("#F5D5E2"),
            Paper=ColorOf("#FFF8FB"), Muted=ColorOf("#A15878");
        readonly MainWindow pet;
        readonly Action restart, outro;
        readonly Popup flyout = new Popup { AllowsTransparency=true, StaysOpen=false, Placement=PlacementMode.Right,
            PopupAnimation=PopupAnimation.Fade };
        readonly Dictionary<string,BitmapSource> icons=new Dictionary<string,BitmapSource>();
        Button modelButton;
        int request;
        bool closed;
        static readonly ControlTemplate Rounded = (ControlTemplate)XamlReader.Parse(@"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
  <Border x:Name='Card' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='10' Padding='{TemplateBinding Padding}'>
    <ContentPresenter VerticalAlignment='Center' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}'/>
  </Border>
  <ControlTemplate.Triggers>
    <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Card' Property='Background' Value='#FFEAF3'/><Setter TargetName='Card' Property='BorderBrush' Value='#ED87B0'/></Trigger>
    <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Card' Property='BorderBrush' Value='#DC5189'/></Trigger>
    <Trigger Property='IsPressed' Value='True'><Setter TargetName='Card' Property='Background' Value='#FFD6E8'/></Trigger>
  </ControlTemplate.Triggers>
</ControlTemplate>");

        internal static void ShowFor(MainWindow owner,Action restart,Action outro)
        {
            if (current==null)
            {
                current=new PetMenu(owner,restart,outro);
                current.Owner=owner;
                current.Show();
            }
            current.Activate();
        }

        internal PetMenu(MainWindow owner, Action onRestart, Action onOutro)
        {
            pet=owner; restart=onRestart; outro=onOutro;
            WindowStyle=WindowStyle.None;
            ResizeMode=ResizeMode.NoResize;
            AllowsTransparency=true; Background=Brushes.Transparent;
            Topmost=true; ShowInTaskbar=false; SizeToContent=SizeToContent.Height;
            FontFamily=new FontFamily("Microsoft YaHei UI"); FontSize=14;
            UseLayoutRounding=true;
            Build();
            SourceInitialized+=delegate { PositionNearCursor(); };
            ContentRendered+=delegate { ClampPosition(); };
            LocationChanged+=delegate { flyout.IsOpen=false; };
            Closed+=delegate { closed=true; flyout.IsOpen=false; if(current==this) current=null; };
            PreviewKeyDown+=(s,e)=> {
                if(e.Key==Key.Escape) { if(flyout.IsOpen) flyout.IsOpen=false; else Close(); e.Handled=true; }
            };
            flyout.Closed+=delegate { request++; };
            flyout.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape) { flyout.IsOpen=false; e.Handled=true; }};
        }

        Rect available=SystemParameters.WorkArea;
        void PositionNearCursor()
        {
            var cursor=System.Windows.Forms.Cursor.Position;
            var screen=System.Windows.Forms.Screen.FromPoint(cursor).WorkingArea;
            var transform=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
            available=Rect.Transform(new Rect(screen.X,screen.Y,screen.Width,screen.Height),transform);
            var pt=transform.Transform(new Point(cursor.X,cursor.Y));
            Left=pt.X-Width/2; Top=pt.Y-50;
            MaxHeight=available.Height;
        }
        void ClampPosition()
        {
            Left=Math.Max(available.Left,Math.Min(Left,available.Right-Width));
            Top=Math.Max(available.Top,Math.Min(Top,available.Bottom-ActualHeight));
        }
        static TextBlock Text(string value,double size=14,Brush color=null,bool bold=false)
        {
            return new TextBlock { Text=value,FontSize=size,Foreground=color??Ink,
                FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
                VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis };
        }
        static Button Btn(object content,string title,Action click)
        {
            var b=new Button { Template=Rounded,Content=content,Background=Brushes.Transparent,
                BorderBrush=Brushes.Transparent,BorderThickness=new Thickness(1),Cursor=Cursors.Hand,
                Padding=new Thickness(7,4,7,4),HorizontalContentAlignment=HorizontalAlignment.Stretch };
            AutomationProperties.SetName(b,title);
            b.Click+=delegate { click(); };
            return b;
        }
        static Button Small(string title,Action click)
        {
            var text=Text(title,13,Muted); text.HorizontalAlignment=HorizontalAlignment.Center;
            return Btn(text,title,click);
        }
        static void DockAt(DockPanel row,UIElement child,Dock side=Dock.Left)
        {
            DockPanel.SetDock(child,side); row.Children.Add(child);
        }
        static Border Frame(UIElement child, int radius=18)
        {
            return new Border { CornerRadius=new CornerRadius(radius),BorderBrush=Line,
                BorderThickness=new Thickness(1.4),Background=Paper,Child=child,Margin=new Thickness(12),
                Effect=new DropShadowEffect { Color=Colors.Maroon,BlurRadius=16,ShadowDepth=3,Direction=270,Opacity=.13 } };
        }
        static Border Rule() { return new Border { Height=1, Background=Light, Margin=new Thickness(5,7,5,7) }; }
        static UIElement Mark()
        {
            return new System.Windows.Shapes.Path { Data=Geometry.Parse("M3 17 C3 14 7 9 11 9 C15 9 19 14 19 17 Q19 22 13 20 Q11 19 9 20 Q3 22 3 17 M0 8 A2.4 3.2 0 1 0 4.8 8 A2.4 3.2 0 1 0 0 8 M5 4 A2.5 3.5 0 1 0 10 4 A2.5 3.5 0 1 0 5 4 M12 4 A2.5 3.5 0 1 0 17 4 A2.5 3.5 0 1 0 12 4 M17.2 8 A2.4 3.2 0 1 0 22 8 A2.4 3.2 0 1 0 17.2 8"),
                Fill=Pink,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,10,0) };
        }
        void Build()
        {
            Title=T("桌宠菜单","Pet menu");
            Width=English?492:400;
            var layout=new DockPanel();
            var header=new DockPanel();
            var bar=new Border { Background=Soft, CornerRadius=new CornerRadius(16,16,0,0),Height=56,
                Padding=new Thickness(19,0,13,0),BorderBrush=Light,BorderThickness=new Thickness(0,0,0,1),Child=header };
            bar.MouseLeftButtonDown+=(s,e)=> {if(e.LeftButton==MouseButtonState.Pressed) DragMove();};
            DockAt(layout,bar,Dock.Top);
            DockAt(header,Mark());
            var close=Small("×",Close);
            close.Width=30;close.Height=30;close.Padding=new Thickness(0);
            close.Background=Brushes.White;close.BorderBrush=Line;
            ((TextBlock)close.Content).FontSize=19;
            AutomationProperties.SetName(close,T("关闭菜单","Close menu"));
            DockAt(header,close,Dock.Right);
            var language=Small(T("English","中文"),ChangeLanguage);
            language.Margin=new Thickness(0,0,7,0);language.Height=30;
            DockAt(header,language,Dock.Right);
            header.Children.Add(Text(Title,17,Ink,true));

            var footer=new StackPanel {Margin=new Thickness(14,0,14,10)};
            footer.Children.Add(Rule());
            var buttons=new UniformGrid {Columns=3,Height=34};
            buttons.Children.Add(Small(T("↻  重启桌宠","↻  Restart"),restart));
            Button more=null;
            more=Small(T("•••  更多","•••  More"),()=>OpenMore(more));
            buttons.Children.Add(more);
            buttons.Children.Add(Small(T("⏻  退出","⏻  Exit"),()=>Application.Current.Shutdown()));
            footer.Children.Add(buttons);
            DockAt(layout,footer,Dock.Bottom);

            var body=new StackPanel {Margin=new Thickness(13,16,13,5)};
            var row=new DockPanel {Margin=new Thickness(6,0,6,0)};
            var label=Text(T("模型：","Model"),15,Ink,true);label.Width=67;DockAt(row,label);
            modelButton=Btn(ModelContent(),T("选择模型","Choose model"),OpenModels);
            modelButton.Background=Brushes.White;modelButton.BorderBrush=Pink;
            modelButton.Height=43;modelButton.Padding=new Thickness(13,4,12,4);
            row.Children.Add(modelButton);
            body.Children.Add(row);
            var section=Text(T("角色：","Character"),15,Ink,true);
            section.Margin=new Thickness(6,17,0,9);body.Children.Add(section);
            var cards=new UniformGrid {Columns=2};
            foreach(var id in CharacterMenu.Installed()) cards.Children.Add(CharacterCard(id));
            body.Children.Add(cards);
            if(cards.Children.Count==0) body.Children.Add(Text(T("未找到角色资源","No character files found"),13,Muted));
            layout.Children.Add(new ScrollViewer { VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Content=body,MaxHeight=415 });
            Content=Frame(layout);
        }
        DockPanel ModelContent()
        {
            var row=new DockPanel();
            DockAt(row,new Border {Width=8,Height=8,CornerRadius=new CornerRadius(4),Background=ColorOf("#75D7A4"),Margin=new Thickness(0,0,9,0)});
            DockAt(row,Text("›",22,Pink,true),Dock.Right);
            var name=Text(ModelPreferences.CurrentModel,15,Ink,true);
            name.ToolTip=name.Text;row.Children.Add(name);
            return row;
        }
        void ChangeLanguage()
        {
            try { File.WriteAllText(LanguageFile,English?"zh":"en"); }
            catch(Exception ex) { MessageBox.Show(this,ex.Message,Title);return; }
            flyout.IsOpen=false;
            English=!English;
            Build(); LanguageChanged?.Invoke();
            Dispatcher.BeginInvoke(new Action(ClampPosition),DispatcherPriority.Loaded);
        }
        BitmapSource Portrait(string id)
        {
            BitmapSource source;
            if(icons.TryGetValue(id,out source)) return source;
            var folder=Path.Combine(Root,"SpriteSheet","Gremlins",id);
            var path=Path.Combine(folder,"Misc",id+".ico");
            try
            {
                if(File.Exists(path))
                {
                    var decoder=new IconBitmapDecoder(new Uri(path),BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                    source=decoder.Frames.OrderByDescending(f=>f.PixelWidth).First();
                }
                else
                {
                    var sheet=new BitmapImage();
                    sheet.BeginInit();sheet.CacheOption=BitmapCacheOption.OnLoad;
                    sheet.UriSource=new Uri(Path.Combine(folder,"Actions","idle.png"));
                    sheet.DecodePixelWidth=1300;sheet.EndInit();
                    int n=Math.Min(sheet.PixelHeight,sheet.PixelWidth/10);
                    source=new CroppedBitmap(sheet,new Int32Rect(n/4,n/8,n/2,n/2));
                }
                source.Freeze();
            }
            catch(Exception) { source=null; }
            icons[id]=source;
            return source;
        }
        Button CharacterCard(string id)
        {
            bool selected=id.Equals(Settings.StartingChar,StringComparison.OrdinalIgnoreCase);
            string name=CharacterMenu.Name(id);
            var row=new DockPanel();
            var portrait=Portrait(id);
            var icon=new Border { Width=39,Height=39,CornerRadius=new CornerRadius(20),Margin=new Thickness(0,0,7,0),
                Background=Soft, VerticalAlignment=VerticalAlignment.Center };
            if(portrait!=null) icon.Background=new ImageBrush(portrait){Stretch=Stretch.UniformToFill};
            else icon.Child=Text(name.Substring(0,1));
            RenderOptions.SetBitmapScalingMode(icon,BitmapScalingMode.HighQuality);
            DockAt(row,icon);
            var tick=new Border {Width=18,Height=18,CornerRadius=new CornerRadius(5),BorderBrush=selected?Pink:Line,
                BorderThickness=new Thickness(1.4),Background=selected?Pink:Brushes.White,
                VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(3,0,0,0)};
            if(selected) tick.Child=new System.Windows.Shapes.Path { Data=Geometry.Parse("M0,5 L4,9 12,0"),
                Stroke=Brushes.White,StrokeThickness=2,HorizontalAlignment=HorizontalAlignment.Center,
                VerticalAlignment=VerticalAlignment.Center };
            DockAt(row,tick,Dock.Right);
            var caption=Text(name,English?13:14,selected?Accent:Ink,selected);
            if(English && name.Length>16) caption.FontSize=11;
            row.Children.Add(caption);
            var b=Btn(row,name,()=>CharacterMenu.Switch(this,id,restart));
            b.Background=selected?Soft:Brushes.White;b.BorderBrush=selected?Pink:Light;
            b.BorderThickness=new Thickness(selected?1.5:1);
            b.Margin=new Thickness(5,4,5,4);b.Height=53;b.ToolTip=name;
            if(selected) AutomationProperties.SetItemStatus(b,T("当前角色","Selected"));
            return b;
        }
        void Open(Button anchor,StackPanel panel)
        {
            flyout.IsOpen=false;
            flyout.PlacementTarget=anchor;
            flyout.HorizontalOffset=-5;flyout.VerticalOffset=-12;
            panel.Margin=new Thickness(8);
            var scroll=new ScrollViewer { Content=panel,MaxHeight=Math.Min(390,available.Height-36),
                VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled };
            flyout.Child=Frame(scroll,14);
            flyout.IsOpen=true;
        }
        void OpenMore(Button anchor)
        {
            var items=new StackPanel { Width=200 };
            Action<string,Action> add=(text,fn)=>items.Children.Add(Btn(Text(text,13),text,()=>{flyout.IsOpen=false;fn();}));
            add(T("切换直线移动","Toggle straight movement"),()=>Settings.StraightLine=!Settings.StraightLine);
            add(T("切换分区点击","Toggle hotspots"),pet.HotSpot);
            add(T("显示或隐藏分区","Show or hide hotspots"),pet.ShowHotSpot);
            add(T("切换重力","Toggle gravity"),pet.ToggleGravity);
            add(T("切换点击穿透","Toggle click-through"),pet.ToggleClickThrough);
            items.Children.Add(Rule());
            add(T("播放退场动画并退出","Exit with animation"),()=>{Close();outro();});
            Open(anchor,items);
        }
        async void OpenModels()
        {
            var items=new StackPanel { Width=259 };
            items.Children.Add(Text(T("正在读取模型…","Loading models…"),13,Muted));
            Open(modelButton,items);
            var version=++request;
            List<string> names=null;
            try { names=await Task.Run(()=>ModelPreferences.ListInstalledModels()); }
            catch(Exception) { }
            if(closed || version!=request || !flyout.IsOpen) return;
            items.Children.Clear();
            if(names==null || names.Count==0)
                items.Children.Add(Text(names==null?T("无法连接 Ollama","Cannot reach Ollama"):T("未安装模型","No installed models"),13,Muted));
            else
            {
                string active=ModelPreferences.CurrentModel;
                foreach(var name in names.OrderByDescending(n=>n==active))
                {
                    bool selected=name==active;
                    var row=new DockPanel();
                    if(selected) DockAt(row,Text("✓",15,Pink,true),Dock.Right);
                    row.Children.Add(Text(name,name.Length>22?12:14,selected?Accent:Ink,selected));
                    var option=Btn(row,name,()=>SelectModel(name));
                    option.Height=37;option.ToolTip=name;
                    if(selected) option.Background=Soft;
                    items.Children.Add(option);
                }
            }
            items.Children.Add(Rule());
            items.Children.Add(Small(T("↻  刷新模型列表","↻  Refresh models"),OpenModels));
        }
        void SelectModel(string name)
        {
            try
            {
                ModelPreferences.Save(name);
                modelButton.Content=ModelContent();
                flyout.IsOpen=false;
            }
            catch(Exception ex) { MessageBox.Show(this,ex.Message,T("无法保存模型","Cannot save model")); }
        }
    }
}

