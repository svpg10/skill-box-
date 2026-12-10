using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace SkillBoxApp {
    // One line in the right-hand list: a world, a skill, or a ranked match.
    public sealed class Row {
        public Skill Skill {get;set;}
        public SkillCollection World {get;set;}
        public string Title {get;set;}
        public string Note {get;set;}
        public string Right {get;set;}
        public Brush Dot {get;set;}
        public double Bar {get;set;}
        public double BarWidth {get{return 8+Bar*190;}}
        public Visibility BarVisibility {get{return Bar>0?Visibility.Visible:Visibility.Collapsed;}}
    }

    // ARGO's observatory: star map on the left, "tell ARGO what you need" on the right.
    public sealed class ShelfWindow:Window {
        const double DesignWidth=780,DesignHeight=480;
        static readonly string[] Palette={"#FFB25C","#FF7B54","#F4E3C1","#ECE9E4","#C9A27E","#FF9E80","#B8BCC4","#FFD36E","#E07A5F","#D8C3A5"};
        readonly Action onChanged;
        List<Skill> skills=new List<Skill>();
        List<SkillCollection> collections=new List<SkillCollection>();
        List<Row> rows=new List<Row>();
        readonly Dictionary<string,Brush> colors=new Dictionary<string,Brush>();
        string collectionKey,lastQuery="";
        Skill selected;
        List<KeyValuePair<Skill,double>> ranked;
        bool meaningReady,indexing,shuttingDown;int pending;
        string meaningNote="";
        TextBox search;TextBlock hint,kicker,title,status,summary,command,copyLabel;
        ListBox list;Grid listArea,detail;Button back,groups;bool showCategories;Border root;OrbitMap orbit;
        readonly DispatcherTimer debounce=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(180)};
        public ShelfWindow(Action changed){
            onChanged=changed;
            Title="Skill Box · ARGO";Width=DesignWidth;Height=DesignHeight;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;ShowInTaskbar=false;Topmost=true;FontFamily=new FontFamily("Candara");
            Build();
            PreviewKeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Escape){GoBack();e.Handled=true;}};
            Closing+=delegate(object s,CancelEventArgs e){if(!shuttingDown){e.Cancel=true;Hide();}};
            // Contents stay invisible while hidden, so the first frame after Show is blank and the panel only appears inside the beam.
            IsVisibleChanged+=delegate{orbit.Run(IsVisible);if(IsVisible)Reveal();else{root.BeginAnimation(OpacityProperty,null);root.Opacity=0;}};
            debounce.Tick+=delegate{debounce.Stop();Ask(search.Text.Trim());};
        }
        static Brush B(string color){return (Brush)new BrushConverter().ConvertFromString(color);}
        static TextBlock T(string value,double size,string color){return new TextBlock{Text=value,FontSize=size,Foreground=B(color),TextWrapping=TextWrapping.Wrap};}
        Button Btn(string label,Action action,string style){var b=new Button{Content=label,Style=(Style)Resources[style],Cursor=Cursors.Hand};b.Click+=delegate{action();};return b;}
        void Build(){
            Resources=(ResourceDictionary)XamlReader.Parse(@"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
             <Style x:Key='Ghost' TargetType='Button'><Setter Property='Foreground' Value='#EADFEE'/><Setter Property='Background' Value='Transparent'/><Setter Property='FontSize' Value='12'/><Setter Property='Padding' Value='10,6'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border x:Name='B' Background='{TemplateBinding Background}' CornerRadius='8' Padding='{TemplateBinding Padding}' BorderBrush='#6A5272' BorderThickness='0'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='Background' Value='#45324E'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='B' Property='BorderThickness' Value='1'/><Setter TargetName='B' Property='BorderBrush' Value='#FFB25C'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
             <Style x:Key='Accent' TargetType='Button'><Setter Property='Foreground' Value='#1A1208'/><Setter Property='FontSize' Value='12'/><Setter Property='FontWeight' Value='SemiBold'/><Setter Property='Padding' Value='14,7'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border x:Name='B' Background='#FFB25C' CornerRadius='8' Padding='{TemplateBinding Padding}' BorderBrush='#FFE2BC' BorderThickness='0'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='Background' Value='#FFC47E'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='B' Property='BorderThickness' Value='2'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
             <Style TargetType='TextBox'><Setter Property='Foreground' Value='#F1ECE4'/><Setter Property='CaretBrush' Value='#FFB25C'/><Setter Property='SelectionBrush' Value='#7A4E22'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='TextBox'><Border x:Name='B' Background='#251A2E' BorderBrush='#5A4566' BorderThickness='1' CornerRadius='10'><ScrollViewer x:Name='PART_ContentHost' Margin='{TemplateBinding Padding}' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='B' Property='BorderBrush' Value='#8A5A2B'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
             <Style TargetType='ListBoxItem'><Setter Property='HorizontalContentAlignment' Value='Stretch'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ListBoxItem'><Grid><Border x:Name='B' Background='Transparent' CornerRadius='8'><ContentPresenter/></Border><Border x:Name='Mark' Width='2' HorizontalAlignment='Left' Margin='0,9' Background='#FFB25C' CornerRadius='1' Visibility='Collapsed'/></Grid><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='Background' Value='#3C2B46'/></Trigger><Trigger Property='IsSelected' Value='True'><Setter TargetName='B' Property='Background' Value='#4A3346'/><Setter TargetName='Mark' Property='Visibility' Value='Visible'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
             <Style TargetType='ScrollBar'><Setter Property='Width' Value='5'/><Setter Property='MinWidth' Value='5'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'><Track x:Name='PART_Track' IsDirectionReversed='True'><Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Focusable='False' Opacity='0'/></Track.DecreaseRepeatButton><Track.Thumb><Thumb MinHeight='24'><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='#6A5272' CornerRadius='2'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb><Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Focusable='False' Opacity='0'/></Track.IncreaseRepeatButton></Track></ControlTemplate></Setter.Value></Setter></Style>
             <DataTemplate x:Key='Row'><Grid Margin='12,8,10,8'><Grid.ColumnDefinitions><ColumnDefinition Width='15'/><ColumnDefinition Width='*'/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions>
               <Ellipse Width='9' Height='9' Fill='{Binding Dot}' VerticalAlignment='Top' Margin='0,8,0,0'/>
               <StackPanel Grid.Column='1'><TextBlock Text='{Binding Title}' FontSize='18' FontWeight='Bold' Foreground='#F1ECE4' TextTrimming='CharacterEllipsis'/><TextBlock Text='{Binding Note}' FontSize='15' Foreground='#C3B6C9' TextTrimming='CharacterEllipsis' Margin='0,2,0,0'/><Border Height='2' Width='{Binding BarWidth}' HorizontalAlignment='Left' Background='#FFB25C' CornerRadius='1' Margin='0,6,0,0' Opacity='.75' Visibility='{Binding BarVisibility}'/></StackPanel>
               <TextBlock Grid.Column='2' Text='{Binding Right}' FontSize='16' FontWeight='Bold' Foreground='#FFB25C' Margin='10,1,0,0'/></Grid></DataTemplate>
            </ResourceDictionary>");
            root=new Border{CornerRadius=new CornerRadius(22),BorderThickness=new Thickness(1),BorderBrush=B("#55405D"),Margin=new Thickness(10),ClipToBounds=true,Opacity=0,RenderTransformOrigin=new Point(.5,0),RenderTransform=new ScaleTransform(1,1)};
            root.Background=new LinearGradientBrush(Color.FromRgb(50,33,58),Color.FromRgb(29,20,37),90);
            root.Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=24,ShadowDepth=6,Opacity=.55,Color=Colors.Black};
            Content=new Viewbox{Stretch=Stretch.Uniform,Child=new Grid{Width=DesignWidth,Height=DesignHeight,Children={root}}};
            var layout=new Grid();layout.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});layout.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});root.Child=layout;
            orbit=new OrbitMap{Colors=colors};orbit.SkillClicked+=OpenSkill;layout.Children.Add(orbit);
            var mark=new StackPanel{Margin=new Thickness(24,20,0,0),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,IsHitTestVisible=false};
            var brand=T("SKILL BOX",15,"#FFB25C");brand.FontWeight=FontWeights.SemiBold;mark.Children.Add(brand);
            var line=T("your skills, in orbit",14,"#A898AE");mark.Children.Add(line);layout.Children.Add(mark);
            var divider=new Border{Width=1,HorizontalAlignment=HorizontalAlignment.Right,Background=new LinearGradientBrush(Color.FromArgb(0,60,56,50),Color.FromArgb(0,60,56,50),90){GradientStops={new GradientStop(Color.FromArgb(0,60,56,50),0),new GradientStop(Color.FromArgb(255,96,70,104),.5),new GradientStop(Color.FromArgb(0,60,56,50),1)}}};layout.Children.Add(divider);

            var side=new Grid{Margin=new Thickness(26,20,22,16)};Grid.SetColumn(side,1);layout.Children.Add(side);
            foreach(var h in new[]{GridLength.Auto,GridLength.Auto,new GridLength(1,GridUnitType.Star),GridLength.Auto})side.RowDefinitions.Add(new RowDefinition{Height=h});
            var header=new Grid();header.ColumnDefinitions.Add(new ColumnDefinition());header.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});side.Children.Add(header);
            var heading=new StackPanel();Grid.SetColumnSpan(heading,2);header.Children.Add(heading);
            back=Btn("‹  Back",GoBack,"Ghost");back.HorizontalAlignment=HorizontalAlignment.Left;back.Margin=new Thickness(-10,-4,0,2);back.Visibility=Visibility.Collapsed;heading.Children.Add(back);
            kicker=T("",13,"#BBA9C2");kicker.FontWeight=FontWeights.SemiBold;heading.Children.Add(kicker);
            title=T("What do you need?",33,"#F7EEF3");title.FontFamily=new FontFamily("Candara Light, Candara");title.Margin=new Thickness(0,2,0,0);title.TextTrimming=TextTrimming.CharacterEllipsis;title.TextWrapping=TextWrapping.NoWrap;heading.Children.Add(title);
            var close=Btn("×",()=>Hide(),"Ghost");close.FontSize=18;close.Padding=new Thickness(9,2,9,4);close.VerticalAlignment=VerticalAlignment.Top;close.Margin=new Thickness(0,-6,-8,0);System.Windows.Automation.AutomationProperties.SetName(close,"Close");groups=Btn("Categories",()=>{showCategories=!showCategories;collectionKey=null;Render();},"Ghost");groups.FontSize=15;groups.VerticalAlignment=VerticalAlignment.Top;groups.Margin=new Thickness(0,-4,4,0);System.Windows.Automation.AutomationProperties.SetName(groups,"Switch between all skills and categories");
            var corner=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Top};corner.Children.Add(groups);corner.Children.Add(close);Grid.SetColumn(corner,1);header.Children.Add(corner);
            header.MouseLeftButtonDown+=delegate(object s,MouseButtonEventArgs e){if(e.OriginalSource is TextBlock&&Mouse.LeftButton==MouseButtonState.Pressed)DragMove();};

            var box=new Grid{Margin=new Thickness(0,14,0,10)};Grid.SetRow(box,1);side.Children.Add(box);
            search=new TextBox{Padding=new Thickness(16,0,16,0),FontSize=18,Height=52};System.Windows.Automation.AutomationProperties.SetName(search,"Tell ARGO what you need");box.Children.Add(search);
            hint=T("Try “write a LinkedIn post about”",17,"#9483A0");hint.Margin=new Thickness(16,0,0,0);hint.VerticalAlignment=VerticalAlignment.Center;hint.IsHitTestVisible=false;box.Children.Add(hint);
            search.TextChanged+=delegate{hint.Visibility=search.Text.Length==0?Visibility.Visible:Visibility.Collapsed;debounce.Stop();if(search.Text.Trim().Length==0)Ask("");else debounce.Start();};
            search.PreviewKeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Down&&list.Items.Count>0){list.SelectedIndex=0;var item=list.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem;if(item!=null)item.Focus();e.Handled=true;}else if(e.Key==Key.Enter&&rows.Count>0){Ask(search.Text.Trim());if(rows.Count>0)Open(rows[0]);e.Handled=true;}};

            listArea=new Grid();Grid.SetRow(listArea,2);side.Children.Add(listArea);
            list=new ListBox{Background=Brushes.Transparent,BorderThickness=new Thickness(0),ItemTemplate=(DataTemplate)Resources["Row"],Padding=new Thickness(0),Margin=new Thickness(-12,0,-8,0)};ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);
            list.PreviewMouseLeftButtonUp+=delegate(object s,MouseButtonEventArgs e){var item=ItemsControl.ContainerFromElement(list,e.OriginalSource as DependencyObject) as ListBoxItem;if(item!=null)Open(item.Content as Row);};
            list.PreviewKeyDown+=delegate(object s,KeyEventArgs e){if(e.Key==Key.Enter&&list.SelectedItem!=null){Open((Row)list.SelectedItem);e.Handled=true;}};
            listArea.Children.Add(list);

            detail=new Grid{Visibility=Visibility.Collapsed};Grid.SetRow(detail,1);Grid.SetRowSpan(detail,2);side.Children.Add(detail);
            var stack=new StackPanel{Margin=new Thickness(0,14,0,0)};detail.Children.Add(new ScrollViewer{Content=stack,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            var typeIt=T("TYPE THIS",14,"#BBA9C2");typeIt.FontWeight=FontWeights.SemiBold;stack.Children.Add(typeIt);
            command=T("",22,"#FFC98A");command.FontFamily=new FontFamily("Cascadia Mono, Consolas");command.TextWrapping=TextWrapping.NoWrap;command.TextTrimming=TextTrimming.CharacterEllipsis;
            copyLabel=T("click to copy",14,"#D4A882");copyLabel.VerticalAlignment=VerticalAlignment.Center;copyLabel.Margin=new Thickness(12,0,0,0);
            var chip=new DockPanel{LastChildFill=true};DockPanel.SetDock(copyLabel,Dock.Right);chip.Children.Add(copyLabel);chip.Children.Add(command);
            var chipBox=new Border{Background=B("#33212C"),BorderBrush=B("#7A4C3A"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Padding=new Thickness(14,10,14,10),Margin=new Thickness(0,8,0,0),Child=chip,Cursor=Cursors.Hand,ToolTip="Click to copy"};
            chipBox.MouseLeftButtonUp+=delegate{CopyCommand();};stack.Children.Add(chipBox);
            var does=T("WHAT IT DOES",14,"#BBA9C2");does.FontWeight=FontWeights.SemiBold;does.Margin=new Thickness(0,24,0,0);stack.Children.Add(does);
            summary=T("",21,"#F3EAF0");summary.LineHeight=31;summary.Margin=new Thickness(0,8,0,0);System.Windows.Automation.AutomationProperties.SetName(summary,"What this skill does");stack.Children.Add(summary);

            status=T("",14,"#A898AE");status.Margin=new Thickness(0,10,0,0);status.TextTrimming=TextTrimming.CharacterEllipsis;status.TextWrapping=TextWrapping.NoWrap;Grid.SetRow(status,3);side.Children.Add(status);
        }
        public static Size PanelSize(Rect area){double ratio=DesignWidth/DesignHeight;double height=Math.Floor(Math.Min(DesignHeight,Math.Min(Math.Sqrt(area.Width*area.Height*.22/ratio),Math.Min((area.Width-24)/ratio,area.Height-24))));return new Size(Math.Floor(height*ratio),height);}
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dst,IntPtr pptDst,IntPtr size,IntPtr src,IntPtr pptSrc,int key,ref Blend blend,int flags);
        struct Blend {public byte Op,Flags,Alpha,Format;}
        // A hidden see-through window keeps its last frame and Windows flashes it on Show; make that frame invisible first.
        public new void Show(){var h=new System.Windows.Interop.WindowInteropHelper(this).Handle;if(h!=IntPtr.Zero&&!IsVisible){var blank=new Blend {Alpha=0,Format=1};UpdateLayeredWindow(h,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,0,ref blank,2);}base.Show();}
        void Reveal(){
            if(!SystemParameters.ClientAreaAnimation){root.BeginAnimation(OpacityProperty,null);root.Opacity=1;return;}
            var ease=new CubicEase{EasingMode=EasingMode.EaseOut};var time=new Duration(TimeSpan.FromMilliseconds(420));var start=TimeSpan.FromMilliseconds(380);
            root.Opacity=0;root.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,time){EasingFunction=ease,BeginTime=start});
            var scale=(ScaleTransform)root.RenderTransform;scale.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(.9,1,time){EasingFunction=ease,BeginTime=start});scale.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(.82,1,time){EasingFunction=ease,BeginTime=start});
        }
        public void UpdateSkills(List<Skill> value){
            if(selected!=null)selected=value.FirstOrDefault(s=>String.Equals(s.Path,selected.Path,StringComparison.OrdinalIgnoreCase));
            skills=value;Regroup();
            meaningReady=Meaning.Available&&Meaning.Ready(skills);
            if(!Meaning.Available)meaningNote="word search (meaning model missing)";
            else if((!meaningReady||!Meaning.CategoriesReady)&&!indexing){
                indexing=true;if(!meaningReady)meaningNote="learning your skills…";var snapshot=skills.ToList();
                Task.Run(()=>Meaning.Index(snapshot)).ContinueWith(t=>Dispatcher.BeginInvoke(new Action(()=>{
                    indexing=false;meaningNote=t.IsFaulted?"word search (meaning model failed: "+t.Exception.GetBaseException().Message+")":"meaning search ready";
                    meaningReady=!t.IsFaulted&&Meaning.Ready(skills);Regroup();if(lastQuery.Length>0)Ask(lastQuery,true);else Render();
                })));
            }
            else if(meaningReady)meaningNote="meaning search ready";
            if(lastQuery.Length>0)Ask(lastQuery,true);else Render();
        }
        void Regroup(){
            collections=CollectionBuilder.Build(skills,"","All","All repos");
            for(int i=0;i<collections.Count;i++)if(!colors.ContainsKey(collections[i].Key))colors[collections[i].Key]=B(Palette[colors.Count%Palette.Length]);
            orbit.Worlds=collections;
        }
        void Ask(string query){Ask(query,false);}
        void Ask(string query,bool force){
            if(query==lastQuery&&!force&&(query.Length==0||ranked!=null)){Render();return;}
            lastQuery=query;ranked=null;
            if(query.Length==0){Render();return;}
            if(!meaningReady){ranked=Catalog.Filter(skills,query,"All").Select(s=>new KeyValuePair<Skill,double>(s,0)).ToList();Render();return;}
            var pool=skills.ToList();pending++;
            Task.Run(()=>Meaning.Rank(pool,query,Meaning.Embed(query))).ContinueWith(t=>Dispatcher.BeginInvoke(new Action(()=>{
                pending--;if(query!=lastQuery)return;
                ranked=t.IsFaulted?Catalog.Filter(skills,query,"All").Select(s=>new KeyValuePair<Skill,double>(s,0)).ToList():t.Result;Render();
            })));
        }
        static string Percent(double score){return Math.Round(Math.Max(0,Math.Min(1,score))*100)+"%";}
        void Render(){
            if(list==null)return;
            var current=collections.FirstOrDefault(c=>c.Key==collectionKey);if(current==null&&collectionKey!="pinned")collectionKey=null;
            bool reading=selected!=null;
            detail.Visibility=reading?Visibility.Visible:Visibility.Collapsed;listArea.Visibility=reading?Visibility.Collapsed:Visibility.Visible;((FrameworkElement)search.Parent).Visibility=reading?Visibility.Collapsed:Visibility.Visible;
            back.Visibility=reading||collectionKey!=null?Visibility.Visible:Visibility.Collapsed;
            groups.Visibility=!reading&&collectionKey==null&&lastQuery.Length==0?Visibility.Visible:Visibility.Collapsed;groups.Content=showCategories?"All skills":"Categories";
            orbit.Selected=selected;orbit.FocusWorld=reading?null:collectionKey;orbit.Scores=null;
            if(reading){
                kicker.Text=selected.Kind=="Skill"?"":selected.Kind.ToUpperInvariant();title.Text=selected.Name;title.FontSize=30;summary.Text=selected.Summary;command.Text=selected.Command;copyLabel.Text="click to copy";
                status.Text="Esc to go back";orbit.InvalidateVisual();return;
            }
            title.FontSize=33;
            if(ranked!=null&&lastQuery.Length>0){
                var top=ranked.Take(12).ToList();if(meaningReady&&top.Count>3)top=top.Where((p,i)=>i<3||p.Value>=.18).ToList();
                double best=top.Count>0?top[0].Value:1,floor=ranked.Count>0?ranked[ranked.Count-1].Value:0;
                rows=top.Select(p=>new Row{Skill=p.Key,Title=p.Key.Name,Note=p.Key.Summary,Dot=Tint(p.Key),Right=meaningReady?Percent(p.Value):"",Bar=meaningReady?Math.Max(.02,Math.Min(1,(p.Value-.1)/.55)):0}).ToList();
                if(meaningReady)orbit.Scores=ranked.ToDictionary(p=>p.Key,p=>Math.Max(0,Math.Min(1,(p.Value-floor)/Math.Max(.0001,best-floor))));
                kicker.Text=meaningReady?"CLOSEST IN MEANING":"WORD MATCHES";title.Text=rows.Count==0?"Nothing close yet":"Best match: "+rows[0].Title;title.FontSize=rows.Count==0?33:25;
                status.Text=rows.Count==0?"Try saying it another way. "+meaningNote:"Enter opens the top match  ·  "+meaningNote;
            }
            else if(collectionKey!=null){
                var members=collectionKey=="pinned"?skills.Where(s=>s.Pinned).ToList():current.Skills;
                rows=Numbered(members);
                kicker.Text=members.Count+" SKILLS";title.Text=collectionKey=="pinned"?"Pinned":current.Title;status.Text="Choose a skill to see what it does";
            }
            else if(!showCategories){
                rows=Numbered(skills);
                kicker.Text=skills.Count+" SKILLS";title.Text="What do you need?";
                status.Text=skills.Count==0?"No skills found. Right-click ARGO, then Change skills folder…":meaningNote+"  ·  Shift + F9 hides ARGO";
            }
            else {
                rows=new List<Row>();int pinned=skills.Count(s=>s.Pinned);
                if(pinned>0)rows.Add(new Row{World=new SkillCollection{Key="pinned",Title="Pinned",Skills=skills.Where(s=>s.Pinned).ToList()},Title="Pinned",Note="Your favourites",Right=pinned.ToString(),Dot=B("#FFE3BC")});
                rows.AddRange(collections.Select(c=>new Row{World=c,Title=c.Title,Note=String.Join(", ",c.Skills.Take(4).Select(s=>s.Name))+(c.Skills.Count>4?"…":""),Right=c.Skills.Count.ToString(),Dot=colors[c.Key]}));
                kicker.Text=skills.Count+" SKILLS  ·  "+collections.Count+" CATEGORIES";title.Text="Categories";
                status.Text="To move a skill, edit data\\categories.txt";
            }
            list.ItemsSource=rows;orbit.InvalidateVisual();
        }
        List<Row> Numbered(IEnumerable<Skill> source){return source.OrderBy(s=>s.Name,StringComparer.OrdinalIgnoreCase).Select((s,i)=>new Row{Skill=s,Title=(i+1)+".  "+s.Name,Note=s.Summary,Dot=Tint(s)}).ToList();}
        Brush Tint(Skill s){var world=collections.FirstOrDefault(c=>c.Skills.Contains(s));Brush b;return world!=null&&colors.TryGetValue(world.Key,out b)?b:Brushes.White;}
        void Open(Row row){if(row==null)return;if(row.Skill!=null)OpenSkill(row.Skill);else if(row.World!=null)OpenCollection(row.World.Key);}
        void CopyCommand(){if(selected==null)return;try{Clipboard.SetText("/"+selected.Name);copyLabel.Text="copied";}catch(Exception){copyLabel.Text="copy failed";}}
        public void ShowCollections(){selected=null;collectionKey=null;showCategories=false;search.Text="";lastQuery="";ranked=null;Render();}
        public void OpenCollection(string key){selected=null;collectionKey=key;search.Text="";Render();}
        public void OpenSkill(Skill skill){if(skill==null)return;selected=skill;Render();}
        public void GoBack(){if(selected!=null)selected=null;else if(collectionKey!=null)collectionKey=null;else if(search.Text.Length>0)search.Text="";else{Hide();return;}Render();if(selected==null&&IsVisible)search.Focus();}
        public string SummaryText {get{return summary.Text;}}
        public string CommandText {get{return command.Text;}}
        public string CurrentCollection {get{return collectionKey;}}
        public int VisibleSkillCount {get{return collectionKey!=null&&selected==null?rows.Count:0;}}
        public List<SkillCollection> Collections {get{return collections;}}
        public List<Row> Rows {get{return rows;}}
        public bool MeaningReady {get{return meaningReady;}}
        public bool Pending {get{return pending>0;}}
        public string LastQuery {get{return lastQuery;}}
        public void FocusSearch(){search.Focus();}
        public void CloseResident(){shuttingDown=true;orbit.Run(false);Close();}
        public void TestSearch(string query){search.Text=query;Ask(query.Trim(),true);}
        public void Screenshot(string file){UpdateLayout();var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap((int)ActualWidth,(int)ActualHeight,96,96,PixelFormats.Pbgra32);bmp.Render(this);var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));using(var stream=File.Create(file))png.Save(stream);}
    }
}
