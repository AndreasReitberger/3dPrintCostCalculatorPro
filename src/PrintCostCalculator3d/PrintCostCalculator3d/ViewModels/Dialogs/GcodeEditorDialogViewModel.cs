using AndreasReitberger.Parser.Gcode;
using Dragablz;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Highlighting;
using ICSharpCode.AvalonEdit.Utils;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Controls;
using PrintCostCalculator3d.Models.SyntaxHighlighting;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Templates;
using PrintCostCalculator3d.Utilities;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Input;
using System.Xml;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    class GcodeEditorDialogViewModel : PaneViewModel
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        bool _isEdit;
        public bool IsEdit
        {
            get => _isEdit;
            set
            {
                if (value == _isEdit)
                    return;

                _isEdit = value;
                OnPropertyChanged();
            }
        }

        Guid _id = Guid.NewGuid();
        public Guid Id
        {
            get => _id;
            set
            {
                if (_id != value)
                {
                    _id = value;
                    OnPropertyChanged();
                }
            }
        }

        ObservableCollection<Gcode> _gcodes = new();
        public ObservableCollection<Gcode> Gcodes
        {
            get => _gcodes;
            set
            {
                if (_gcodes == value)
                    return;
                _gcodes = value;
                OnPropertyChanged();
            }
        }

        Gcode _gcode;
        public Gcode Gcode
        {
            get => _gcode;
            set
            {
                if (_gcode != value)
                {
                    _gcode = value;
                    OnPropertyChanged();
                }
            }
        }

        #region SyntaxHighlighter
        string _filePath = string.Empty;
        public string FilePath
        {
            get => _filePath;
            set
            {
                if (_filePath == value)
                    return;
                _filePath = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FileName));
                OnPropertyChanged(nameof(Title));
                ReadFile(FilePath);
            }
        }

        string _fileName = string.Empty;
        public string FileName
        {
            get
            {
                if (string.IsNullOrEmpty(FilePath))
                    return string.Format("{0}{1}", Strings.New, IsDirty ? "*" : string.Empty);
                return string.Format(Path.GetFileName(FilePath), IsDirty ? "*" : string.Empty);
            }
        }

        TextDocument _document = new();
        public TextDocument Document
        {
            get => _document;
            set
            {
                if (_document == value)
                    return;
                _document = value;
                OnPropertyChanged();
                IsDirty = true;
            }
        }

        IHighlightingDefinition _highlightdef = null;
        public IHighlightingDefinition HighlightDef
        {
            get => _highlightdef;
            set
            {
                if (_highlightdef == value)
                    return;
                _highlightdef = value;
                OnPropertyChanged();
                IsDirty = true;
            }
        }

        public new string Title
        {
            get => Path.GetFileName(this.FilePath) + (IsDirty ? "*" : string.Empty);
            set
            {
                base.Title = value;
            }
        }

        bool _isDirty = false;
        public bool IsDirty
        {
            get { return _isDirty; }
            set
            {
                if (_isDirty != value)
                {
                    _isDirty = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(Title));
                    OnPropertyChanged(nameof(FileName));
                }
            }
        }

        bool _isReadOnly = false;
        public bool IsReadOnly
        {
            get => _isReadOnly;

            protected set
            {
                if (_isReadOnly == value)
                    return;
                _isReadOnly = value;
                OnPropertyChanged();
            }
        }

        string _IsReadOnlyReason = string.Empty;
        public string IsReadOnlyReason
        {
            get => _IsReadOnlyReason;

            protected set
            {
                if (_IsReadOnlyReason == value)
                    return;
                _IsReadOnlyReason = value;
                OnPropertyChanged();
            }
        }

        bool _WordWrap = false;
        public bool WordWrap
        {
            get => _WordWrap;

            set
            {
                if (_WordWrap == value)
                    return;
                _WordWrap = value;
                OnPropertyChanged();
            }
        }

        bool _ShowLineNumbers = false;
        public bool ShowLineNumbers
        {
            get => _ShowLineNumbers;

            set
            {
                if (_ShowLineNumbers == value)
                    return;
                _ShowLineNumbers = value;
                OnPropertyChanged();
            }
        }

        ICSharpCode.AvalonEdit.TextEditorOptions _TextOptions = new()
        {
            ConvertTabsToSpaces = false,
            IndentationSize = 2
        };

        public ICSharpCode.AvalonEdit.TextEditorOptions TextOptions
        {
            get => _TextOptions;

            set
            {
                if (_TextOptions == value)
                    return;
                _TextOptions = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Tabs
        public IInterTabClient InterTabClient { get; }
        public ObservableCollection<DragablzTabItem> TabItems { get; }

        int _tabId;

        int _selectedTabIndex;
        public int SelectedTabIndex
        {
            get => _selectedTabIndex;
            set
            {
                if (value == _selectedTabIndex)
                    return;

                _selectedTabIndex = value;
                Gcode = Gcodes[SelectedTabIndex];
                OnPropertyChanged();
            }
        }
        #endregion

        #endregion

        #region Constructor
        public GcodeEditorDialogViewModel(
            IDialogCoordinator dialogCoordinator,
            IList<Gcode> files = null
            )
        {
            try
            {
                _dialogCoordinator = dialogCoordinator;

                IsLicenseValid = LicenseManager.LicensesIsValid;
                LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

                Gcodes = new ObservableCollection<Gcode>(files);
                GetHighlightingDefinitions();

                InterTabClient = new DragablzInterTabClient(ApplicationName.Dashboard);
                if (files != null)
                {
                    TabItems = new ObservableCollection<DragablzTabItem>();
                    foreach (Gcode file in files)
                    {
                        TabItems.Add(new DragablzTabItem(file.FileName, new CodeEditorViewTemplate(_tabId, file), _tabId));
                        _tabId++;
                    }
                }
                else
                {
                    TabItems = new ObservableCollection<DragablzTabItem>
                    {
                        new DragablzTabItem(Strings.NewTab, new CodeEditorViewTemplate(_tabId), _tabId)
                    };
                }
                Gcode = Gcodes[SelectedTabIndex];
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public GcodeEditorDialogViewModel(Action<GcodeEditorDialogViewModel> saveCommand, Action<GcodeEditorDialogViewModel> cancelHandler, Gcode gcode = null)
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            GetHighlightingDefinitions();
            if (gcode != null)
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
            Gcode gcode = null
            )
        {
            _dialogCoordinator = dialogCoordinator;

            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            GetHighlightingDefinitions();

            if (gcode != null)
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
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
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
            HighlightingManager.Instance.RegisterHighlighting("Gcode Highlighting", new string[] { ".gcode", ".gc" }, customHighlighting);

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
                        _document = new TextDocument(reader.ReadToEnd());
                    }

                    ContentId = _filePath;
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
        public void AddTab(string host = null)
        {
            _tabId++;

            TabItems.Add(new DragablzTabItem(Strings.NewTab, new CodeEditorViewTemplate(_tabId, null), _tabId));

            SelectedTabIndex = TabItems.Count - 1;
        }
        #endregion  

        #region Commands & Actions
        public ICommand AddTabCommand => new RelayCommand(p => AddTabAction());

        void AddTabAction()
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
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion
    }
}
