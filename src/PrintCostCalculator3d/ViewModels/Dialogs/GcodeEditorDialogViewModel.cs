using AndreasReitberger.Parser.Gcode;
using CommunityToolkit.Mvvm.Input;
using Dragablz;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Highlighting;
using ICSharpCode.AvalonEdit.Utils;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Controls;
using PrintCostCalculator3d.Models.SyntaxHighlighting;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Templates;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Reflection;
using System.Text;
using System.Xml;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    [SupportedOSPlatform("windows")]
    public partial class GcodeEditorDialogViewModel : PaneViewModel
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        [ObservableProperty]
        public partial bool IsEdit { get; set; }

        [ObservableProperty]
        public partial Guid Id { get; set; } = Guid.NewGuid();

        [ObservableProperty]
        public partial ObservableCollection<Gcode> Gcodes { get; set; } = [];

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
            set
            {
                base.Title = value;
            }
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
        public partial bool WordWrap { get; set; } = false;

        [ObservableProperty]
        public partial bool ShowLineNumbers { get; set; } = false;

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

        partial void OnSelectedTabIndexChanged(int value)
        {
            Gcode = Gcodes[value];
        }

        #endregion

        #endregion

        #region Constructor
        public GcodeEditorDialogViewModel(
            IDialogCoordinator dialogCoordinator,
            IList<Gcode>? files = null
            )
        {
            try
            {
                _dialogCoordinator = dialogCoordinator;
#if OpenSource
                IsLicenseValid = true;
#else
                IsLicenseValid = LicenseManager.LicensesIsValid;
                LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
                Gcodes = [.. files ?? []];
                GetHighlightingDefinitions();

                InterTabClient = new DragablzInterTabClient(ApplicationName.Dashboard);
                if (files is not null)
                {
                    TabItems = [];
                    foreach (Gcode file in files)
                    {
                        TabItems.Add(new DragablzTabItem(file.FileName, new CodeEditorViewTemplate(_tabId, file), _tabId));
                        _tabId++;
                    }
                }
                else
                {
                    TabItems =
                    [
                        new(Strings.NewTab, new CodeEditorViewTemplate(_tabId), _tabId)
                    ];
                }
                Gcode = Gcodes[SelectedTabIndex];
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public GcodeEditorDialogViewModel(Action<GcodeEditorDialogViewModel> saveCommand, Action<GcodeEditorDialogViewModel> cancelHandler, Gcode? gcode = null)
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));
            GetHighlightingDefinitions();
            if (gcode is not null)
            {
                try
                {
                    FilePath = gcode.FilePath;
                }
                catch (Exception exc)
                {
                    LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                    EventManager.Instance.LogError(exc);
                }
            }
        }

        public GcodeEditorDialogViewModel(
            Action<GcodeEditorDialogViewModel> saveCommand,
            Action<GcodeEditorDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            Gcode? gcode = null
            )
        {
            _dialogCoordinator = dialogCoordinator;

            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            GetHighlightingDefinitions();

            if (gcode is not null)
            {
                try
                {
                    FilePath = gcode.FilePath;
                }
                catch (Exception exc)
                {
                    LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                    EventManager.Instance.LogError(exc);
                }
            }
        }

        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region Methods
        void GetHighlightingDefinitions()
        {
            // Load our custom highlighting definition
            IHighlightingDefinition customHighlighting;
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("PrintCostCalculator3d.Resources.SyntaxHighlighter.GcodeHighlighting.xshd"))
            {
                string[] names = Assembly.GetExecutingAssembly().GetManifestResourceNames();
                if (s == null)
                    throw new InvalidOperationException("Could not find embedded resource");
                using XmlReader reader = new XmlTextReader(s);
                customHighlighting = ICSharpCode.AvalonEdit.Highlighting.Xshd.
                    HighlightingLoader.Load(reader, HighlightingManager.Instance);
            }
            // and register it in the HighlightingManager
            HighlightingManager.Instance.RegisterHighlighting("Gcode Highlighting", [".gcode", ".gc"], customHighlighting);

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

        public void OnViewVisible()
        {

        }

        public void OnViewHide()
        {

        }
        public void AddTab(string? host = null)
        {
            _tabId++;

            TabItems.Add(new DragablzTabItem(Strings.NewTab, new CodeEditorViewTemplate(_tabId, null), _tabId));

            SelectedTabIndex = TabItems.Count - 1;
        }
        #endregion  

        #region Commands & Actions
        //public ICommand AddTabCommand => new RelayCommand(p => AddTab());
        [RelayCommand]
        void AddTab()
        {
            _tabId++;
            TabItems.Add(new DragablzTabItem(Strings.NewTab, new CodeEditorViewTemplate(_tabId), _tabId));
            SelectedTabIndex = TabItems.Count - 1;
        }

        public ItemActionCallback CloseItemCommand => CloseItemAction;
        static void CloseItemAction(ItemActionCallbackArgs<TabablzControl> args)
        {
            ((args.DragablzItem.Content as DragablzTabItem)?.View as CodeEditorViewTemplate)?.CloseTab();
        }

        public RelayCommand SaveCommand { get; }

        public RelayCommand CancelCommand { get; }
        #endregion
    }
}
