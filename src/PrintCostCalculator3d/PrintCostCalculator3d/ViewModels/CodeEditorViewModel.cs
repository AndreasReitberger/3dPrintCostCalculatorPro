using AndreasReitberger.Parser.Gcode;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Highlighting;
using ICSharpCode.AvalonEdit.Utils;
using PrintCostCalculator3d.Models.SyntaxHighlighting;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class CodeEditorViewModel : PaneViewModel
    {

        #region Properties
        [ObservableProperty]
        bool isEdit;

        [ObservableProperty]
        int tabId = 0;

        [ObservableProperty]
        Guid id = Guid.NewGuid();

        [ObservableProperty]
        Gcode? gcode;

        [ObservableProperty]
        List<GcodeCommandLine> selectedLine = [];

        #region SyntaxHighlighter

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Title))]
        [NotifyPropertyChangedFor(nameof(FileName))]
        string filePath = string.Empty;
        partial void OnFilePathChanged(string value) => ReadFile(value);

        public string FileName => string.IsNullOrEmpty(FilePath)
                    ? string.Format("{0}{1}", Strings.New, IsDirty ? "*" : string.Empty)
                    : string.Format(Path.GetFileName(FilePath), IsDirty ? "*" : string.Empty);

        [ObservableProperty]
        TextDocument document = new();
        partial void OnDocumentChanged(TextDocument value)
        {
            IsDirty = true;
        }

        [ObservableProperty]
        IHighlightingDefinition? highlightDef = null;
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
        bool isDirty = false;

        [ObservableProperty]
        bool isReadOnly = false;

        [ObservableProperty]
        string isReadOnlyReason = string.Empty;

        [ObservableProperty]
        bool wordWrap = false;

        [ObservableProperty]
        bool showLineNumbers = false;

        [ObservableProperty]
        ICSharpCode.AvalonEdit.TextEditorOptions textOptions = new()
        {
            ConvertTabsToSpaces = false,
            IndentationSize = 2
        };

        #endregion

        #endregion

        #region Constructor
        public CodeEditorViewModel(int tabId, Gcode? file = null)
        {
            TabId = tabId;
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            Gcode = file;
            if (Gcode is not null)
            {
                ReadFile(Gcode.FilePath);
            }
        }
        #endregion

        #region Methods

        void ReadFile(string filePath)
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
        #endregion  

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        public void OnClose()
        {

        }
        #endregion

        #region iCommands & Actions

        #endregion
    }
}
