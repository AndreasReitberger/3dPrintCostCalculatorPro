using AndreasReitberger.Parser.Gcode;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Dragablz;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Highlighting;
using ICSharpCode.AvalonEdit.Utils;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Controls;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Messaging;
using PrintCostCalculator3d.Models.SyntaxHighlighting;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Templates;
using PrintCostCalculator3d.ViewModels.Dialogs;
using PrintCostCalculator3d.Views.Dashboard;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Xml;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels.Dashboard
{
    public partial class DashboardGcodeEditorViewModel : PaneViewModel
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        readonly SharedCalculatorInstance SharedCalculatorInstance = SharedCalculatorInstance.Instance;
        #endregion

        #region Properties

        [ObservableProperty]
        public partial DashboardTabContentType TabContentType { get; set; } = DashboardTabContentType.GcodeEditor;

        [ObservableProperty]
        public partial bool IsEdit { get; set; }

        [ObservableProperty]
        public partial Guid Id { get; set; } = Guid.NewGuid();

        [ObservableProperty]
        public partial ObservableCollection<Gcode> Gcodes { get; set; } = [];
        partial void OnGcodesChanged(ObservableCollection<Gcode> value)
        {
            SharedCalculatorInstance.GcodeFiles = value;
        }

        [ObservableProperty]
        public partial Gcode? Gcode { get; set; }

        #region SyntaxHighlighter

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(FileName))]
        [NotifyPropertyChangedFor(nameof(Title))]
        public partial string FilePath { get; set; } = string.Empty;
        partial void OnFilePathChanged(string value)
        {
            ReadFile(value);
        }
        public string FileName => string.IsNullOrEmpty(FilePath) ?
            string.Format("{0}{1}", Strings.New, IsDirty ? "*" : string.Empty) :
            string.Format(Path.GetFileName(FilePath), IsDirty ? "*" : string.Empty);

        [ObservableProperty]
        public partial TextDocument Document { get; set; } = new();
        partial void OnDocumentChanged(TextDocument value)
        {
            IsDirty = true;
        }

        [ObservableProperty]
        public partial IHighlightingDefinition? HighlightDef { get; set; } = null;
        partial void OnHighlightDefChanged(IHighlightingDefinition? value)
        {
            IsDirty = true;
        }

        public new string Title
        {
            get => Path.GetFileName(FilePath) + (IsDirty ? "*" : string.Empty);
            set => base.Title = value;
        }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Title))]
        [NotifyPropertyChangedFor(nameof(FileName))]
        public partial bool IsDirty { get; set; } = false;

        [ObservableProperty]
        public partial bool IsReadOnly { get; set; } = false;

        [ObservableProperty]
        public partial string IsReadOnlyReason { get; set; } = string.Empty;

        [ObservableProperty]
        public partial ICSharpCode.AvalonEdit.TextEditorOptions TextOptions { get; set; } = new()
        {
            ConvertTabsToSpaces = false,
            IndentationSize = 2
        };

        #endregion

        #region Tabs
        public IInterTabClient InterTabClient { get; }
        public ObservableCollection<DragablzTabItem> TabItems { get; }

        int _tabId;

        [ObservableProperty]
        public partial int SelectedTabIndex { get; set; }

        #endregion

        #region Expander

        [ObservableProperty]
        public partial bool ExpandProfileView { get; set; }
        partial void OnExpandProfileViewChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeViewer_ExpandProfileView, value);
            }
            if (_canProfileWidthChange)
            {
                ResizeProfile(false);
            }
        }

        bool _canProfileWidthChange = true;
        double _tempProfileWidth;

        [ObservableProperty]
        public partial GridLength ProfileWidth { get; set; }
        partial void OnProfileWidthChanged(GridLength value)
        {
            if (!IsLoading && Math.Abs(value.Value - GlobalStaticConfiguration.GcodeInfo_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix)
            {
                // Do not save the size when collapsed
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeViewer_ProfileWidth, value.Value);
            }
            if (_canProfileWidthChange)
            {
                ResizeProfile(true);
            }
        }

        #endregion

        #endregion

        #region Settings

        [ObservableProperty]
        public partial bool WordWrap { get; set; } = false;

        [ObservableProperty]
        public partial bool ShowLineNumbers { get; set; } = false;

        #endregion

        #region Constructor
        public DashboardGcodeEditorViewModel(IDialogCoordinator dialogCoordinator, DashboardTabContentType TabName)
        {
            try
            {
                _dialogCoordinator = dialogCoordinator;
                TabContentType = TabName;
                GetHighlightingDefinitions();

#if OpenSource
                IsLicenseValid = true;
#else
                IsLicenseValid = LicenseManager.LicensesIsValid;
                LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif

                //Gcodes = new ObservableCollection<GCode>(files);
                SharedCalculatorInstance.OnGcodesChanged += SharedCalculatorInstance_OnGcodesChanged;
                SharedCalculatorInstance.OnSelectedGcodeChanged += SharedCalculatorInstance_OnSelectedGcodeChanged;

                Gcode = SharedCalculatorInstance.Gcode;
                Gcodes = new ObservableCollection<Gcode>(SharedCalculatorInstance.GcodeFiles);
                Gcodes.CollectionChanged += Gcodes_CollectionChanged;

                InterTabClient = new DragablzInterTabClient(ApplicationName.Dashboard);
                if (Gcodes is not null && Gcodes.Count > 0)
                {
                    TabItems = [];
                    foreach (Gcode file in Gcodes)
                    {
                        TabItems.Add(new DragablzTabItem(file.FileName, new CodeEditorViewTemplate(_tabId, file), _tabId));
                        _tabId++;
                    }
                }
                else
                {
                    TabItems =
                    [
                        //new DragablzTabItem(Strings.NewTab, new CodeEditorViewTemplate(_tabId), _tabId)
                    ];
                }
                RegisterMessages();
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        void RegisterMessages()
        {
            WeakReferenceMessenger.Default.Register<DashboardGcodeEditorViewModel, GcodesEditActionMessage>(this, static (r, m) => r.OnGcodesEditActionReceived(m));
        }
        #endregion

        #region Messages
        void OnGcodesEditActionReceived(GcodesEditActionMessage msg)
        {
            try
            {
                if (msg is not null && msg.GcodeFiles.Count > 0)
                {
                    foreach (Gcode gcode in msg.GcodeFiles)
                    {
                        DragablzTabItem? tabItem = TabItems.FirstOrDefault(tab => tab.Header == gcode.FileName);
                        if (tabItem == null)
                        {
                            TabItems.Add(new DragablzTabItem(gcode.FileName, new CodeEditorViewTemplate(_tabId, gcode), _tabId++));
                            SelectedTabIndex = TabItems.Count - 1;
                        }
                        else
                            SelectedTabIndex = tabItem.Id;
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        void Gcodes_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(Gcodes));
            try
            {
                if (e is not null)
                {
                    switch (e.Action)
                    {
                        case NotifyCollectionChangedAction.Add:
                            foreach (object? gc in e?.NewItems)
                            {
                                Gcode newItem = (Gcode)gc;
                                if (newItem == null)
                                    continue;
                                SharedCalculatorInstance.AddGcode(newItem);
                            }

                            break;
                        case NotifyCollectionChangedAction.Remove:
                            foreach (object? gc in e?.OldItems)
                            {
                                Gcode newItem = (Gcode)gc;
                                if (newItem == null)
                                    continue;
                                SharedCalculatorInstance.RemoveGcode(newItem);
                            }
                            break;
                        case NotifyCollectionChangedAction.Replace:
                            break;
                        case NotifyCollectionChangedAction.Move:
                            break;
                        case NotifyCollectionChangedAction.Reset:
                            SharedCalculatorInstance.GcodeFiles.Clear();
                            break;
                        default:
                            break;
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #region SharedInstance
        void SharedCalculatorInstance_OnSelectedGcodeChanged(object? sender, Models.Events.GcodeChangedEventArgs e)
        {
            if (e is not null)
            {
                Gcode = e.NewGcode;
            }
        }

        void SharedCalculatorInstance_OnGcodesChanged(object? sender, Models.Events.GcodesChangedEventArgs e)
        {
            if (e is not null)
            {
                switch (e.Action)
                {
                    case NotifyCollectionChangedAction.Add:
                        if (e.NewItems is not null)
                        {
                            foreach (Gcode gc in e.NewItems)
                            {
                                // Check if item has not been added already
                                Gcode? item = Gcodes.FirstOrDefault(c => c.Id == gc.Id);
                                if (item is not null) continue;
                                Gcodes.Add(gc);

                                // Add Tab
                                TabItems.Add(new DragablzTabItem(
                                    gc.FileName,
                                    new CodeEditorViewTemplate(_tabId, gc),
                                    _tabId++)
                                    );
                                SelectedTabIndex = TabItems.Count - 1;
                            }

                        }
                        break;
                    case NotifyCollectionChangedAction.Remove:
                        if (e.OldItems is not null)
                        {
                            foreach (Gcode gc in e.OldItems)
                            {
                                Gcode? item = Gcodes.FirstOrDefault(c => c.Id == gc.Id);
                                if (item == null) continue;

                                // Remove Tab
                                DragablzTabItem? tabItem = TabItems.FirstOrDefault(tab => tab.Header == item.FileName);
                                if (tabItem is not null)
                                {
                                    TabItems.Remove(tabItem);
                                    Gcodes.Remove(item);

                                    SelectedTabIndex = TabItems.Count - 1;
                                }
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Replace:
                        break;
                    case NotifyCollectionChangedAction.Move:
                        break;
                    case NotifyCollectionChangedAction.Reset:
                        Gcodes.Clear();
                        break;
                    default:
                        break;
                }
            }
        }
        #endregion

        #endregion

        #region Commands & Actions

        [RelayCommand]
        void OnDragOver(object? parameter)
        {
            if (parameter is DragEventArgs args && args.Data.GetDataPresent(DataFormats.FileDrop))
            {
                args.Effects = DragDropEffects.Copy;
                args.Handled = true;
            }
        }

        [RelayCommand]
        void OnDropFile(object? parameter)
        {
            if (parameter is not DragEventArgs args)
                return;

            args.Handled = true;
            if (!args.Data.GetDataPresent(DataFormats.FileDrop) ||
                args.Data.GetData(DataFormats.FileDrop) is not string[] files)
                return;

            foreach (string file in files)
            {
                try
                {
                    string extension = Path.GetExtension(file);
                    if (!GlobalStaticConfiguration.Gcode_ValidFileTypes.Contains(
                        extension, StringComparer.OrdinalIgnoreCase))
                        continue;

                    Gcode gcode = new(file);
                    DragablzTabItem? tab = TabItems.FirstOrDefault(tabItem => tabItem.Header == gcode.FileName);
                    if (tab is null)
                    {
                        TabItems.Add(new DragablzTabItem(
                            gcode.FileName, new CodeEditorViewTemplate(_tabId, gcode), _tabId++));
                        SelectedTabIndex = TabItems.Count - 1;
                    }
                    else
                    {
                        SelectedTabIndex = tab.Id;
                    }
                }
                catch (Exception exc)
                {
                    LogHelper.LogErrorThreadSave(
                        logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                    EventManager.Instance.LogError(exc);
                }
            }
        }

        #region Database

        //public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettings());
        [RelayCommand]
        async Task LoadDatabaseSettings()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
                    [
                        ApplicationSettingsKey.GcodeViewer_ExpandProfileView,
                        ApplicationSettingsKey.GcodeViewer_ProfileWidth,
                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            // View
                            ExpandProfileView = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.GcodeViewer_ExpandProfileView);
                            _tempProfileWidth = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.GcodeViewer_ProfileWidth);
                            ProfileWidth = ExpandProfileView ?
                                new GridLength(_tempProfileWidth) :
                                new GridLength(GlobalStaticConfiguration.GcodeMultiParser_WidthCollapsed);

                            IsLoading = false;
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventPageRefreshedFormated, nameof(DashboardGcodeEditorViewModel)));
                        }
                        catch (Exception exc)
                        {
                            LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                            EventManager.Instance.LogError(exc);
                        }
                    });
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter--);
        }
        #endregion

        #region TabControl

        //public ICommand AddTabCommand => new RelayCommand(async (p) => await AddTab());
        [RelayCommand]
        async Task AddTab()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.SelectedGcode };
                SelectGcodesDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    foreach (Gcode file in instance.Gcodes)
                    {
                        DragablzTabItem tab = TabItems.FirstOrDefault(tabItem => tabItem.Header == file.FileName);
                        if (tab == null)
                        {
                            TabItems.Add(new DragablzTabItem(file.FileName, new CodeEditorViewTemplate(_tabId, file), _tabId++));
                            SelectedTabIndex = TabItems.Count - 1;
                        }
                        else
                        {
                            SelectedTabIndex = tab.Id;
                        }
                    }
                    foreach (Stl file in instance.StlFiles)
                    {
                        DragablzTabItem tab = TabItems.FirstOrDefault(tabItem => tabItem.Header == file.FileName);
                        if (tab == null)
                        {
                            TabItems.Add(new DragablzTabItem(file.FileName, new DashboardStlViewerView(DashboardTabContentType.StlViewer, file), _tabId++));
                            SelectedTabIndex = TabItems.Count - 1;
                        }
                        else
                        {
                            SelectedTabIndex = tab.Id;
                        }
                    }
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    _dialogCoordinator
                );

                _dialog.Content = new SelectGcodesDialogView()
                {
                    DataContext = newViewModel
                };

                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogExceptionHeadline,
                        string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                        );
            }
        }

        public ItemActionCallback CloseItemCommand => CloseItemAction;
        static void CloseItemAction(ItemActionCallbackArgs<TabablzControl> args)
        {
            ((args.DragablzItem.Content as DragablzTabItem)?.View as CodeEditorViewTemplate)?.CloseTab();
        }
        #endregion

        #endregion

        #region Methods

        #region Expander
        void ResizeProfile(bool dueToChangedSize)
        {
            _canProfileWidthChange = false;

            if (dueToChangedSize)
            {
                ExpandProfileView = Math.Abs(ProfileWidth.Value - GlobalStaticConfiguration.GcodeInfo_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix;
            }
            else
            {
                if (ExpandProfileView)
                {
                    ProfileWidth = Math.Abs(_tempProfileWidth - GlobalStaticConfiguration.GcodeInfo_WidthCollapsed) < GlobalStaticConfiguration.FloatPointFix ?
                        new GridLength(GlobalStaticConfiguration.GcodeInfo_DefaultWidthExpanded) :
                        new GridLength(_tempProfileWidth);
                }
                else
                {
                    _tempProfileWidth = ProfileWidth.Value;
                    ProfileWidth = new GridLength(GlobalStaticConfiguration.GcodeInfo_WidthCollapsed);
                }
            }

            _canProfileWidthChange = true;
        }
        #endregion

        #region GcodeEditor
        void GetHighlightingDefinitions()
        {
            // Load our custom highlighting definition
            IHighlightingDefinition customHighlighting;
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("PrintCostCalculator3d.Resources.SyntaxHighlighter.GcodeHighlighting.xshd"))
            {
                string[] names = Assembly.GetExecutingAssembly().GetManifestResourceNames();
                if (s == null)
                {
                    throw new InvalidOperationException("Could not find embedded resource");
                }

                using XmlReader reader = new XmlTextReader(s);
                customHighlighting = ICSharpCode.AvalonEdit.Highlighting.Xshd.
                    HighlightingLoader.Load(reader, HighlightingManager.Instance);
            }
            // and register it in the HighlightingManager
            HighlightingManager.Instance.RegisterHighlighting("Gcode Highlighting", GlobalStaticConfiguration.Gcode_ValidFileTypes, customHighlighting);

        }

        void ReadFile(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    string ext = Path.GetExtension(filePath);
                    Document = new TextDocument();
                    HighlightDef = HighlightingManager.Instance.GetDefinitionByExtension(ext);
                    IsDirty = false;
                    IsReadOnly = false;
                    ShowLineNumbers = false;
                    WordWrap = false;

                    // Check file attributes and set to read-only if file attributes indicate that
                    if ((File.GetAttributes(filePath) & FileAttributes.ReadOnly) != 0)
                    {
                        IsReadOnly = true;
                        IsReadOnlyReason = "This file cannot be edit because another process is currently writting to it.\n" +
                                                "Change the file access permissions or save the file in a different location if you want to edit it.";
                    }

                    using (FileStream fs = new(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                    {
                        using StreamReader reader = FileReader.OpenStream(fs, Encoding.UTF8);
                        Document = new TextDocument(reader.ReadToEnd());
                    }

                    ContentId = FilePath;
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        public void AddTab(string? host = null)
        {
            _tabId++;
            TabItems.Add(new DragablzTabItem(Strings.NewTab, new CodeEditorViewTemplate(_tabId, null), _tabId));
            SelectedTabIndex = TabItems.Count - 1;
        }

        public async Task OnViewVisibleAsync()
        {
            await Task.Run(async () =>
            {
                await LoadDatabaseSettings();
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    OnPropertyChanged(nameof(IsLicenseValid));
                });
            });
        }

        public void OnViewHide()
        {

        }

        public void OnClose()
        {

        }

        #endregion  

    }
}
