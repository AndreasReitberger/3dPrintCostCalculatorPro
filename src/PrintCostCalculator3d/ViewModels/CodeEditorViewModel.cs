using AndreasReitberger.Parser.Gcode;
using ICSharpCode.AvalonEdit.Document;
using ICSharpCode.AvalonEdit.Highlighting;
using PrintCostCalculator3d.Models.SyntaxHighlighting;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class CodeEditorViewModel : PaneViewModel
    {
        sealed record EditorFileMetadata(string Extension, bool IsReadOnly);

        #region Properties
        [ObservableProperty]
        public partial bool IsEdit { get; set; }

        [ObservableProperty]
        public partial int TabId { get; set; } = 0;

        [ObservableProperty]
        public partial Guid Id { get; set; } = Guid.NewGuid();

        [ObservableProperty]
        public partial Gcode? Gcode { get; set; }

        [ObservableProperty]
        public partial List<GcodeCommandLine> SelectedLine { get; set; } = [];

        #region SyntaxHighlighter

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Title))]
        [NotifyPropertyChangedFor(nameof(FileName))]
        public partial string FilePath { get; set; } = string.Empty;
        partial void OnFilePathChanged(string value) => _ = ReadFileAsync(value);

        public string FileName => string.IsNullOrEmpty(FilePath)
                    ? string.Format("{0}{1}", Strings.New, IsDirty ? "*" : string.Empty)
                    : string.Format(Path.GetFileName(FilePath), IsDirty ? "*" : string.Empty);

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

        #endregion

        #region Constructor
        public CodeEditorViewModel(int tabId, Gcode? file = null)
        {
            TabId = tabId;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif

            Gcode = file;
            if (Gcode is not null)
            {
                FilePath = Gcode.FilePath;
            }
        }
        #endregion

        #region Methods

        async Task ReadFileAsync(string filePath)
        {
            try
            {
                EditorFileMetadata? metadata = await Task.Run(() =>
                {
                    if (!File.Exists(filePath))
                        return null;

                    return new EditorFileMetadata(
                        Path.GetExtension(filePath),
                        (File.GetAttributes(filePath) & FileAttributes.ReadOnly) != 0);
                }).ConfigureAwait(false);

                if (metadata is null)
                    return;

                string content = await File.ReadAllTextAsync(filePath, Encoding.UTF8).ConfigureAwait(false);
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    if (!string.Equals(FilePath, filePath, StringComparison.OrdinalIgnoreCase))
                        return;

                    Document = new TextDocument(content);
                    HighlightDef = HighlightingManager.Instance.GetDefinitionByExtension(metadata.Extension);
                    IsDirty = false;
                    IsReadOnly = metadata.IsReadOnly;
                    IsReadOnlyReason = metadata.IsReadOnly
                        ? "This file cannot be edit because another process is currently writting to it.\n" +
                          "Change the file access permissions or save the file in a different location if you want to edit it."
                        : string.Empty;
                    ShowLineNumbers = false;
                    WordWrap = false;
                    ContentId = filePath;
                });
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
        public void OnClose()
        {

        }
        #endregion
    }
}
