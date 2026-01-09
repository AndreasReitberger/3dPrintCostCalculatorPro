using AndreasReitberger.API.OctoPrint;
using AndreasReitberger.API.OctoPrint.Enum;
using AndreasReitberger.API.OctoPrint.Models;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Applications;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Views;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels
{
    [SupportedOSPlatform("windows")]
    public partial class OctoPrintControlPanelViewModel : ViewModelBase
    {
        #region Variables
        IDialogCoordinator _dialogCoordinator;
        readonly DispatcherTimer _dispatcherTimer = new();
        #endregion

        #region Properties

        #region ModulState
        [ObservableProperty]
        public partial bool IsDownloading { get; set; } = false;

        [ObservableProperty]
        public partial bool EnableEnhancedControl { get; set; } = false;

        [ObservableProperty]
        public partial bool IsFirstStart { get; set; } = true;

        partial void OnIsFirstStartChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_FirstStart, value);
            }
        }

        [ObservableProperty]
        public partial bool ShowNote { get; set; } = true;

        partial void OnShowNoteChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_ShowNote, value);
            }
        }

        #endregion

        #region Expander
        [ObservableProperty]
        public partial bool ExpandProfileView { get; set; }

        partial void OnExpandProfileViewChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_Panel_ExpandView, value);
            }
            if (_canProfileWidthChange)
                ResizeProfile(false);
        }

        bool _canProfileWidthChange = true;
        double _tempProfileWidth;

        [ObservableProperty]
        public partial GridLength ProfileWidth { get; set; }

        partial void OnProfileWidthChanged(GridLength value)
        {
            if (!IsLoading && Math.Abs(value.Value - GlobalStaticConfiguration.OctoPrint_Panel_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix) // Do not save the size when collapsed
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_Panel_ProfileWidth, value.Value);
            }
            if (_canProfileWidthChange)
                ResizeProfile(true);
        }

        #endregion

        #region Printer

        [ObservableProperty]
        public partial OctoPrintPrinter? PrinterProfile { get; set; }

        [ObservableProperty]
        public partial string Printer { get; set; } = string.Empty;

        [ObservableProperty]
        public partial bool HasHeatedBed { get; set; }

        [ObservableProperty]
        public partial bool HasHeatedChamber { get; set; }

        #endregion

        #region Ui

        [ObservableProperty]
        public partial bool ShowCurrentPrintInfos { get; set; } = true;

        partial void OnShowCurrentPrintInfosChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_ShowCurrentPrintInfos, value);
            }
        }

        [ObservableProperty]
        public partial bool ShowCurrentConnectionInfos { get; set; } = true;

        partial void OnShowCurrentConnectionInfosChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_ShowCurrentConnectionInfos, value);
            }
        }

        [ObservableProperty]
        public partial bool ShowWebCam { get; set; } = true;

        partial void OnShowWebCamChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.OctoPrint_ShowWebCam, value);
            }
        }

        [ObservableProperty]
        public partial bool IsLoadingFiles { get; set; } = false;

        #endregion

        #region Server
        [ObservableProperty]
        public partial OctoPrintClient? Instance { get; set; }

        [ObservableProperty]
        public partial bool IsOnline { get; set; } = true;

        [ObservableProperty]
        public partial OctoPrintFileLocation? Location { get; set; }

        [ObservableProperty]
        public partial ObservableCollection<OctoPrintFileLocation> Locations { get; set; } = [];

        [ObservableProperty]
        public partial int UpdateInterval { get; set; } = GlobalStaticConfiguration.OctoPrint_DefaultUpdateInterval;

        #endregion

        #region Control
        [ObservableProperty]
        public partial double DistanceMovement { get; set; } = 10;

        [ObservableProperty]
        public partial bool HasDoubleExtruder { get; set; } = false;

        [ObservableProperty]
        public partial int SetExtruderTemp { get; set; } = 0;

        [ObservableProperty]
        public partial int SetExtruderTemp2 { get; set; } = 0;

        [ObservableProperty]
        public partial OctoPrintPrinterStateTemperatureInfo? Extruder1 { get; set; } = new() { Actual = 0 };

        [ObservableProperty]
        public partial OctoPrintPrinterStateTemperatureInfo? Extruder2 { get; set; } = new() { Actual = 0 };

        [ObservableProperty]
        public partial OctoPrintPrinterStateTemperatureInfo? Heatbed { get; set; } = new() { Actual = 0 };

        [ObservableProperty]
        public partial OctoPrintPrinterStateTemperatureInfo? HeatedChamber { get; set; } = new() { Actual = 0 };

        [ObservableProperty]
        public partial int SetHeatbedTemp { get; set; } = 0;

        [ObservableProperty]
        public partial int SetHeatedChamberTemp { get; set; } = 0;

        [ObservableProperty]
        public partial int SetFanSpeed { get; set; } = 0;

        [ObservableProperty]
        public partial long SpeedMultiplier { get; set; } = 100;

        [ObservableProperty]
        public partial int SetSpeedMultiplier { get; set; } = 0;

        [ObservableProperty]
        public partial long FlowMultiplier { get; set; } = 100;

        [ObservableProperty]
        public partial int SetFlowMultiplier { get; set; } = 0;

        #endregion

        #region PrinterProfile

        [ObservableProperty]
        public partial OctoPrintPrinterProfiles? SelectedPrinterProfile { get; set; }

        #endregion

        #region Folders
        [ObservableProperty]
        public partial bool CurrentPathIsEmpty { get; set; } = false;

        [ObservableProperty]
        public partial string CurrentPath { get; set; } = string.Empty;

        [ObservableProperty]
        public partial Stack<string> SubFolders { get; set; } = new();

        #endregion

        #region Models 
        [ObservableProperty]
        public partial ObservableCollection<OctoPrintModel> Models { get; set; } = [];

        [ObservableProperty]
        public partial OctoPrintModelViewInfo? ModelView { get; set; }

        [ObservableProperty]
        public partial ICollectionView? ModelViews { get; set; }

        [ObservableProperty]
        public partial OctoPrintModelViewInfo? SelectedModelView { get; set; }

        [ObservableProperty]
        public partial IList SelectedModelsView { get; set; } = new ArrayList();

        #endregion

        #region CurrentStateObjects
        [ObservableProperty]
        public partial bool IsPrinting { get; set; } = false;

        [ObservableProperty]
        public partial bool IsPaused { get; set; } = false;

        [ObservableProperty]
        public partial OctoPrintJobInfo? CurrentJobInfo { get; set; } = new() { };

        [ObservableProperty]
        public partial OctoPrintPrinterState? CurrentPrinterState { get; set; }

        [ObservableProperty]
        public partial OctoPrintToolState? CurrentToolState { get; set; }

        #endregion

        #region Search

        [ObservableProperty]
        public partial string SearchModel { get; set; } = string.Empty;

        partial void OnSearchModelChanged(string value)
        {
            ModelViews?.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(ModelViews);
            IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                if (o is not PrinterViewInfo p) return false;
                return p.Name.Contains(value);
            };
        }

        #endregion

        #endregion

        #region Constructor, LoadSettings

        public OctoPrintControlPanelViewModel(IDialogCoordinator dialog, string printer, OctoPrintClient Server)
        {
            _dialogCoordinator = dialog;
            Printer = printer;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            Instance = Server;

            _dispatcherTimer.Tick += DispatcherTimer_Tick;
            _dispatcherTimer.Interval = new TimeSpan(0, 0, 0, UpdateInterval);

            Models.CollectionChanged += Models_CollectionChanged;
            CreateModelViewInfos();

            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
        }

        void Models_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            CreateModelViewInfos();
        }
        #endregion

        #region Methods

        #region Expander
        void ResizeProfile(bool dueToChangedSize)
        {
            _canProfileWidthChange = false;

            if (dueToChangedSize)
            {
                ExpandProfileView = Math.Abs(ProfileWidth.Value - GlobalStaticConfiguration.OctoPrint_Panel_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix;
            }
            else
            {
                if (ExpandProfileView)
                {
                    ProfileWidth = Math.Abs(_tempProfileWidth - GlobalStaticConfiguration.OctoPrint_Panel_WidthCollapsed) < GlobalStaticConfiguration.FloatPointFix ?
                        new GridLength(GlobalStaticConfiguration.OctoPrint_Panel_DefaultWidthExpanded) :
                        new GridLength(_tempProfileWidth);
                }
                else
                {
                    _tempProfileWidth = ProfileWidth.Value;
                    ProfileWidth = new GridLength(GlobalStaticConfiguration.OctoPrint_Panel_WidthCollapsed);
                }
            }

            _canProfileWidthChange = true;
        }
        #endregion

        void CreateModelViewInfos()
        {
            Canvas file = new();
            _ = file.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.File });
            Canvas folder = new();
            _ = folder.Children.Add(new PackIconMaterial { Kind = PackIconMaterialKind.Folder });
            ModelViews = new CollectionViewSource
            {
                Source = Models.Select(m => new OctoPrintModelViewInfo()
                {
                    Name = m.Name,
                    Model = m,
                    Type = m.Type,
                    Icon = m.Type == "folder" ? folder : file,
                    GroupName = m.Location,
                }).ToList()
            }.View;
            ModelViews.SortDescriptions.Add(new SortDescription(nameof(OctoPrintModelViewInfo.Type), ListSortDirection.Ascending));
            ModelViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(OctoPrintModelViewInfo.GroupName)));
            FilterModelView();
        }

        void FilterModelView()
        {
            ModelViews?.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(ModelViews);
            IEqualityComparer<string> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                OctoPrintModelViewInfo? modelInfo = o as OctoPrintModelViewInfo;
                List<string> elements = modelInfo?.Model.Path.Split(new string[] { "/" }, StringSplitOptions.RemoveEmptyEntries).ToList(); //modelInfo.Model.Path.Split('/').ToList();

                if (elements?.Count == 0)
                {
                    return modelInfo?.Model.Location == Location?.Location;
                }
                else
                {
                    string[] fileTypes = GlobalStaticConfiguration.Gcode_ValidFileTypes;
                    if (fileTypes.Any(filetype => elements[elements.Count - 1].EndsWith(filetype)))
                    {
                        //Remove filename
                        elements.RemoveAt(elements.Count - 1);
                    }
                    //Remove folder name
                    if (elements.Count > 0 && modelInfo.Model.Type == "folder")
                    {
                        elements.RemoveAt(elements.Count - 1);
                    }

                    StringBuilder sb = new();
                    for (int i = 0; i < elements.Count; i++)
                    {
                        _ = sb.Append(elements[i]);
                        if (i < elements.Count - 1)
                        {
                            _ = sb.Append("/");
                        }
                    }
                    return modelInfo.Model.Location == "sdcard" ?
                        modelInfo.Model.Location == Location?.Location :
                        modelInfo.Model.Location == Location?.Location && CurrentPath == sb.ToString();
                }
            };
            CurrentPathIsEmpty = ModelViews.Cast<OctoPrintModelViewInfo>().Count() == 0;
        }
        #endregion

        #region Command & Actions

        #region Database

        public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        async Task LoadDatabaseSettingsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
                    [
                        ApplicationSettingsKey.OctoPrint_ShowNote,
                        ApplicationSettingsKey.OctoPrint_FirstStart,

                        ApplicationSettingsKey.OctoPrint_Panel_ExpandView,
                        ApplicationSettingsKey.OctoPrint_Panel_ProfileWidth,

                        ApplicationSettingsKey.OctoPrint_ShowCurrentConnectionInfos,
                        ApplicationSettingsKey.OctoPrint_ShowCurrentPrintInfos,
                        ApplicationSettingsKey.OctoPrint_ShowWebCam,

                        ApplicationSettingsKey.OctoPrint_UpdateInterval,

                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            // General
                            ShowNote = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_ShowNote);
                            IsFirstStart = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_FirstStart);

                            // View
                            ExpandProfileView = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_Panel_ExpandView);
                            _tempProfileWidth = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.OctoPrint_Panel_ProfileWidth);
                            ProfileWidth = ExpandProfileView ?
                                new GridLength(_tempProfileWidth) :
                                new GridLength(GlobalStaticConfiguration.GcodeMultiParser_WidthCollapsed);

                            // OctoPrint
                            ShowCurrentConnectionInfos = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_ShowCurrentConnectionInfos, true);
                            ShowCurrentPrintInfos = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_ShowCurrentPrintInfos, true);
                            ShowWebCam = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.OctoPrint_ShowWebCam, false);

                            UpdateInterval = DatabaseHandler.GetSettingsObject<int>(settings, ApplicationSettingsKey.OctoPrint_UpdateInterval, GlobalStaticConfiguration.OctoPrint_DefaultUpdateInterval);

                            Locations = new ObservableCollection<OctoPrintFileLocation>(OctoPrintFileLocation.GetList());
                            Location = Locations.FirstOrDefault();

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(OctoPrintControlPanelViewModel));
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

        #region Drag and Drop
        public ICommand OnDropFilesCommand => new RelayCommand(async (p) => await OnDropFilesAction(p));
        async Task OnDropFilesAction(object p)
        {
            try
            {
                DragEventArgs args = p as DragEventArgs;
                if (p is not null)
                {
                    if (args.Data.GetDataPresent(DataFormats.FileDrop))
                    {
                        string[] files = (string[])args.Data.GetData(DataFormats.FileDrop);
                        List<string> collection = files.Where(file => GlobalStaticConfiguration.Gcode_ValidFileTypes.Contains(Path.GetExtension(file).ToLower())).ToList();
                        if (files.Count() > 0)
                        {
                            foreach (string file in files)
                            {
                                try
                                {
                                    await OpenAndSendGcodeFileAction(collection);
                                }
                                catch (Exception exc)
                                {
                                    LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                                    EventManager.Instance.LogError(exc);
                                }
                            }
                        }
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

        #region Printer Control Commands
        public ICommand EmergencyStopPrintCommand => new RelayCommand(async (p) => await EmergencyStopPrintAction());
        async Task EmergencyStopPrintAction()
        {
            if (Instance.IsReady)
            {
                //var res = await RepetierServerPro.sendEmergencyStop();
            }
            else
            {
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRepetierServerProNotConfiguredHeadline,
                    Strings.DialogRepetierServerProNotConfiguredContent
                    );
            }

        }

        public ICommand SetSpeedCommand => new RelayCommand(async (p) => await SetSpeedAction());
        async Task SetSpeedAction()
        {
            if (Instance.IsReady)
            {
                bool res = await Instance.SetFeedRateAsync(SetSpeedMultiplier);
                if (res)
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => SpeedMultiplier = SetSpeedMultiplier);
                }
            }
            else
            {
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRepetierServerProNotConfiguredHeadline,
                    Strings.DialogRepetierServerProNotConfiguredContent
                    );
            }

        }

        public ICommand SetFlowCommand => new RelayCommand(async (p) => await SetFlowAction());
        async Task SetFlowAction()
        {
            if (Instance.IsReady)
            {
                bool res = await Instance.SetFlowRateAsync(SetFlowMultiplier);
                if (res)
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => FlowMultiplier = SetFlowMultiplier);
                }
            }
            else
            {
                await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRepetierServerProNotConfiguredHeadline,
                    Strings.DialogRepetierServerProNotConfiguredContent
                    );
            }

        }

        public ICommand SetExtruderTempCommand => new RelayCommand(async (p) => await SetExtruderTempAction());
        async Task SetExtruderTempAction()
        {
            if (Instance.IsReady)
            {
                _ = HasDoubleExtruder
                    ? await Instance.SetToolTemperatureAsync(SetExtruderTemp, SetExtruderTemp2)
                    : await Instance.SetToolTemperatureAsync(SetExtruderTemp);
            }
            else
            {
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRepetierServerProNotConfiguredHeadline,
                    Strings.DialogRepetierServerProNotConfiguredContent
                    );
            }

        }

        public ICommand SetHeatbedTempCommand => new RelayCommand(async (p) => await SetHeatbedTempAction());
        async Task SetHeatbedTempAction()
        {
            if (Instance.IsReady)
            {
                _ = await Instance.SetBedTemperatureAsync(SetHeatbedTemp);
            }
            else
            {
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRepetierServerProNotConfiguredHeadline,
                    Strings.DialogRepetierServerProNotConfiguredContent
                    );
            }

        }
        public ICommand SetHeatedChamberTempCommand => new RelayCommand(async (p) => await SetHeatedChamberTempAction());
        async Task SetHeatedChamberTempAction()
        {
            if (Instance.IsReady)
            {
                _ = await Instance.SetChamberTemperatureAsync(SetHeatedChamberTemp);
            }
            else
            {
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRepetierServerProNotConfiguredHeadline,
                    Strings.DialogRepetierServerProNotConfiguredContent
                    );
            }

        }

        public ICommand SetFanCommand => new RelayCommand(async (p) => await SetFanAction());
        async Task SetFanAction()
        {
            if (Instance.IsReady)
            {
                //var res = await RepetierServerPro.setFanSpeedAsync(CurrentFan, SetFanSpeed);
            }
            else
            {
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRepetierServerProNotConfiguredHeadline,
                    Strings.DialogRepetierServerProNotConfiguredContent
                    );
            }

        }
        #endregion

        #region Template Commands
        public ICommand DeleteModelFromTemplateCommand => new RelayCommand(async (p) => await DeleteModelFromTemplateAction(p));
        async Task DeleteModelFromTemplateAction(object obj)
        {
            try
            {
                OctoPrintModelViewInfo modelInfo = obj as OctoPrintModelViewInfo;
                if (modelInfo.Model == null)
                {
                    return;
                }
                MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogRepetierDeleteModelsHeadline,
                            Strings.DialogRepetierDeleteModelsContent,
                            MessageDialogStyle.AffirmativeAndNegative
                            );
                if (result == MessageDialogResult.Affirmative)
                {
                    _ = await Instance.DeleteFileAsync(modelInfo.Model.File);
                    ObservableCollection<OctoPrintModel> models = await Instance.GetAllFilesAsync(Location.Location);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Models = models;
                        CreateModelViewInfos();
                    });
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand PrintModelFromTemplateCommand => new RelayCommand(async (p) => await PrintModelFromTemplateAction(p));
        async Task PrintModelFromTemplateAction(object obj)
        {
            try
            {
                OctoPrintModelViewInfo modelInfo = obj as OctoPrintModelViewInfo;
                if (modelInfo.Model == null)
                {
                    return;
                }
                MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogRepetierPrintModelHeadline,
                            string.Format(Strings.DialogRepetierPrintModelFormatedContent, modelInfo.Model.Name),
                            MessageDialogStyle.AffirmativeAndNegative
                            );
                if (result == MessageDialogResult.Affirmative)
                {
                    _ = await Instance.SelectFileAsync(modelInfo.Model.File, true);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand EnterOctoPrintFolderFromTemplateCommand => new RelayCommand((p) => EnterOctoPrintFolderFromTemplateAction(p));
        void EnterOctoPrintFolderFromTemplateAction(object obj)
        {
            EnterOctoPrintFolderAction(obj);
        }

        public ICommand PrintModelCommand => new RelayCommand(async (p) => await PrintModelAction());
        async Task PrintModelAction()
        {
            try
            {
                OctoPrintModel model = SelectedModelView.Model;
                if (model == null)
                {
                    return;
                }
                MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogRepetierPrintModelHeadline,
                            string.Format(Strings.DialogRepetierPrintModelFormatedContent, model.Name),
                            MessageDialogStyle.AffirmativeAndNegative
                            );
                if (result == MessageDialogResult.Affirmative)
                {
                    _ = await Instance.SelectFileAsync(model.File, true);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand PrintSelectedModelAtOctoPrintCommand => new RelayCommand(async (p) => await PrintSelectedModelAtOctoPrintAction());
        async Task PrintSelectedModelAtOctoPrintAction()
        {
            try
            {
                OctoPrintJobInfoFile file = CurrentJobInfo.Job.File;
                if (file is not null)
                {
                    OctoPrintFile model = await Instance.GetFileAsync(file.Origin, file.Path);
                    if (model == null)
                    {
                        return;
                    }
                    MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                                Strings.DialogRepetierPrintModelHeadline,
                                string.Format(Strings.DialogRepetierPrintModelFormatedContent, model.Name),
                                MessageDialogStyle.AffirmativeAndNegative
                                );
                    if (result == MessageDialogResult.Affirmative)
                    {
                        _ = await Instance.SelectFileAsync(model, true);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand DownloadGcodeFileFromTemplateCommand => new RelayCommand(async (p) => await DownloadGcodeFileFromTemplateAction(p));
        async Task DownloadGcodeFileFromTemplateAction(object parameter)
        {
            try
            {
                if (parameter is OctoPrintModelViewInfo info)
                {
                    OctoPrintFile file = info.Model.File;
                    if (file is not null)
                    {
                        OctoPrintFileChildRefs refs = file.Refs;
                        if (refs == null)
                        {
                            return;
                        }

                        if (refs.Download is not null)
                        {
                            string filename = Path.GetFileName(refs.Download.LocalPath);

                            System.Windows.Forms.SaveFileDialog dialog = new();
                            dialog.FileName = filename;
                            dialog.Filter = StaticStrings.FilterGCodeFile;
                            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                            {
                                string targetUri = refs.Download.OriginalString;
                                await DispatchManager.UpdateUIThreadSaveAsync(() => IsDownloading = true);
                                byte[] fileArray = await Instance.DownloadFileFromUriAsync(targetUri, 100000);
                                if (fileArray is not null)
                                {
                                    try
                                    {
                                        File.WriteAllBytes(dialog.FileName, fileArray);
                                        MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                                           Strings.DialogDownloadSucceededHeadline,
                                           string.Format(Strings.DialogDownloadSucceededFormatContent, targetUri),
                                           MessageDialogStyle.AffirmativeAndNegative,
                                           new MetroDialogSettings()
                                           {
                                               AffirmativeButtonText = Strings.OpenFolder,
                                               NegativeButtonText = Strings.Close,
                                           });
                                        if (result == MessageDialogResult.Affirmative)
                                        {
                                            FileInfo fileInfo = new(dialog.FileName);
                                            FileManager.OpenFileOrParentFolder(fileInfo?.Directory.FullName, openFolder: true);
                                        }
                                    }
                                    catch (Exception exc)
                                    {
                                        LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                                        EventManager.Instance.LogError(exc);
                                    }
                                }
                                else
                                {
                                    await _dialogCoordinator.ShowMessageAsync(this,
                                        Strings.DialogDownloadFailedHeadline,
                                        string.Format(Strings.DialogDownloadFailedFormatContent, targetUri),
                                        MessageDialogStyle.Affirmative,
                                        new MetroDialogSettings()
                                        {
                                            AffirmativeButtonText = Strings.OK,
                                        });
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsDownloading = false);
        }

        #endregion

        // Delete if not needed
        public ICommand ConnectCommand => new RelayCommand(async (p) => await ConnectAction());
        async Task ConnectAction()
        {
            if (Instance.IsReady)
            {

                await Instance.CheckOnlineAsync();
                if (Instance.IsOnline)
                {
                    await OnViewVisibleAsync();
                }
                else
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogRepetierServerProOfflineHeadline,
                        Strings.DialogRepetierServerProOfflineContent
                        );
                }
            }
            else
            {
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRepetierServerProNotConfiguredHeadline,
                    Strings.DialogRepetierServerProNotConfiguredContent
                    );
            }

        }

        public ICommand OpenServerAddressInBrowserCommand => new RelayCommand(async (p) => await OpenServerAddressInBrowserAction());
        async Task OpenServerAddressInBrowserAction()
        {
            if (Instance.IsReady)
            {
                try
                {
                    ConfirmExternalUriHelper.OpenExternalUri(Instance.FullWebAddress);
                }
                catch (Exception)
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogRepetierServerProOfflineHeadline,
                        Strings.DialogRepetierServerProOfflineContent
                        );
                }
            }
            else
            {
                _ = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogRepetierServerProNotConfiguredHeadline,
                    Strings.DialogRepetierServerProNotConfiguredContent
                    );
            }

        }

        #region File Commands
        public ICommand RefreshModelListCommand => new RelayCommand(async (p) => await RefreshModelListAction());
        async Task RefreshModelListAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingFiles = true);
                if (Instance.IsReady)
                {
                    if (Instance.IsOnline)
                    {
                        Models = await Instance.GetAllFilesAsync(Location.Location);
                        CreateModelViewInfos();
                    }
                    else
                    {
                        _ = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogOctoPrintServerOfflineHeadline,
                            Strings.DialogOctoPrintServerOfflineContent
                            );
                    }
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingFiles = false);
                }
                else
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOctoPrintServerNotConfiguredHeadline,
                        Strings.DialogOctoPrintServerNotConfiguredContent
                        );
                }
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingFiles = false);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingFiles = false);
            }
        }

        public ICommand SelectedLocationChangedCommand => new RelayCommand(async (p) => await SelectedLocationChangedAction());
        async Task SelectedLocationChangedAction()
        {
            try
            {
                if (Instance.IsReady)
                {
                    if (Instance.IsOnline)
                    {
                        // fetch files and folders from the server
                        ObservableCollection<OctoPrintModel> models = await Instance.GetAllFilesAsync(Location.Location);
                        await DispatchManager.UpdateUIThreadSaveAsync(() =>
                        {
                            Models = models;
                            CreateModelViewInfos();
                        });
                    }
                    else
                    {
                        _ = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogOctoPrintServerOfflineHeadline,
                            Strings.DialogOctoPrintServerOfflineContent
                            );
                    }
                }
                else
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOctoPrintServerNotConfiguredHeadline,
                        Strings.DialogOctoPrintServerNotConfiguredContent
                        );
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand EnterOctoPrintFolderCommand => new RelayCommand((p) => EnterOctoPrintFolderAction(p));
        void EnterOctoPrintFolderAction(object item)
        {
            try
            {
                if (item is OctoPrintModelViewInfo info)
                {
                    switch (info.Type)
                    {
                        case "folder":
                            SubFolders.Push(info.Name);
                            CurrentPath = OctoPrintClient.ConvertStackToPath(SubFolders, "/");
                            //Models = await OctoPrint.retrieveAllFilesAsModelAsCollection(Location.Location, CurrentPath = convertStackToPath(SubFolders, "/"));
                            CreateModelViewInfos();
                            break;

                        case "gcode":
                            break;
                        default:
                            return;
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }

        }

        public ICommand GoBackFolderCommand => new RelayCommand((p) => GoBackFolderAction());
        void GoBackFolderAction()
        {
            if (string.IsNullOrEmpty(CurrentPath)) return;
            try
            {
                string p = SubFolders.Pop();
                CurrentPath = OctoPrintClient.ConvertStackToPath(SubFolders, "/");
                CreateModelViewInfos();
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand CreateNewFolderCommand => new RelayCommand(async (p) => await CreateNewFolderAction());
        async Task CreateNewFolderAction()
        {
            try
            {
                string res = await _dialogCoordinator.ShowInputAsync(this, Strings.DialogEnterNewFolderNameHeadline, Strings.DialogEnterNewFolderNameContent);
                if (!string.IsNullOrEmpty(res))
                {
                    _ = await Instance.CreateNewFolderAsync(Location.Location, CurrentPath, res);
                    await RefreshModelListAction();
                }
                else
                {
                    _ = await _dialogCoordinator.ShowMessageAsync(this, Strings.DialogFolderNameCannotBeEmptyHeadline, Strings.DialogFolderNameCannotBeEmptyContent);
                }

            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand DeleteSelectedModelsCommand => new RelayCommand(async (p) => await DeleteSelectedModelsAction());
        async Task DeleteSelectedModelsAction()
        {
            try
            {
                MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogRepetierDeleteModelsHeadline,
                            Strings.DialogRepetierDeleteModelsContent,
                            MessageDialogStyle.AffirmativeAndNegative
                            );
                if (result == MessageDialogResult.Affirmative)
                {
                    foreach (OctoPrintModelViewInfo ModelViewInfos in SelectedModelsView)
                    {

                        OctoPrintModel model = ModelViewInfos.Model;
                        _ = await Instance.DeleteFileAsync(model.File);
                    }
                    ObservableCollection<OctoPrintModel> models = await Instance.GetAllFilesAsync(Location.Location);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Models = models;
                        CreateModelViewInfos();
                    });
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        #endregion

        #region Enhanced Control Commands
        public ICommand HomeAxisCommand => new RelayCommand(async (p) => await HomeAxisAction(p));
        async Task HomeAxisAction(object parameter)
        {
            try
            {
                string axis = parameter as string;
                if (!string.IsNullOrEmpty(axis))
                {
                    switch (axis)
                    {
                        case "X":
                        case "x":
                            bool homeX = await Instance.HomePrinterAsync(true, false, false);
                            break;
                        case "Y":
                        case "y":
                            bool homeY = await Instance.HomePrinterAsync(false, true, false);
                            break;
                        case "Z":
                        case "z":
                            bool homeZ = await Instance.HomePrinterAsync(false, false, true);
                            break;
                        case "All":
                            bool homeAll = await Instance.HomePrinterAsync(true, true, true);
                            break;
                        default:
                            throw new ArgumentOutOfRangeException(axis);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        public ICommand MovePrinterCommand => new RelayCommand(async (p) => await MovePrinterAction(p));
        async Task MovePrinterAction(object parameter)
        {
            try
            {
                string direction = parameter as string;
                double speed = 1000;
                if (!string.IsNullOrEmpty(direction))
                {
                    switch (direction)
                    {
                        case "Left":
                            _ = await OctoPrintClient.Instance.JogPrinterAsync(speed, -DistanceMovement, double.PositiveInfinity, double.PositiveInfinity, false);
                            break;
                        case "Right":
                            _ = await OctoPrintClient.Instance.JogPrinterAsync(speed, DistanceMovement, double.PositiveInfinity, double.PositiveInfinity, false);
                            break;
                        case "Forward":
                            _ = await OctoPrintClient.Instance.JogPrinterAsync(speed, double.PositiveInfinity, DistanceMovement, double.PositiveInfinity, false);
                            break;
                        case "Backward":
                            _ = await OctoPrintClient.Instance.JogPrinterAsync(speed, double.PositiveInfinity, -DistanceMovement, double.PositiveInfinity, false);
                            break;
                        case "Up":
                            _ = await OctoPrintClient.Instance.JogPrinterAsync(speed, double.PositiveInfinity, double.PositiveInfinity, DistanceMovement, false);
                            break;
                        case "Down":
                            _ = await OctoPrintClient.Instance.JogPrinterAsync(speed, double.PositiveInfinity, double.PositiveInfinity, -DistanceMovement, false);
                            break;
                        case "Extrude":
                            _ = await OctoPrintClient.Instance.ExtrudeSelectedToolAsync(speed, DistanceMovement);
                            break;
                        case "Retract":
                            _ = await OctoPrintClient.Instance.RetractSelectedToolAsync(speed, DistanceMovement);
                            break;
                        default:
                            throw new ArgumentOutOfRangeException(direction);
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

        #region CurrentPrint Commands
        public ICommand OpenWebCamCommand => new RelayCommand(async (p) => await OpenWebCamAction());
        async Task OpenWebCamAction()
        {
            try
            {
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogDownloadWebCamVersionHeadline,
                    Strings.DialogDownloadWebCamVersionContent,
                    MessageDialogStyle.AffirmativeAndNegative,
                    new MetroDialogSettings()
                    {
                        AffirmativeButtonText = Strings.Download,
                        NegativeButtonText = Strings.Cancel
                    }
                    );
                if (res == MessageDialogResult.Affirmative)
                {
                    ConfirmExternalUriHelper.OpenExternalUri(GlobalStaticConfiguration.downloadWebCamVersionUri);
                }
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

        public ICommand PauseResumePrintCommand => new RelayCommand(async (p) => await PauseResumePrintAction());
        async Task PauseResumePrintAction()
        {
            try
            {
                if (IsPrinting)
                {
                    if (IsPaused)
                    {
                        MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                                    Strings.DialogResumePrintHeadline,
                                    Strings.DialogResumePrintContent,
                                    MessageDialogStyle.AffirmativeAndNegative
                                    );
                        if (result == MessageDialogResult.Affirmative)
                        {
                            _ = await Instance.ResumeJobAsync();

                        }
                    }
                    else
                    {
                        MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                                    Strings.DialogPausePrintHeadline,
                                    Strings.DialogPausePrintContent,
                                    MessageDialogStyle.AffirmativeAndNegative
                                    );
                        if (result == MessageDialogResult.Affirmative)
                        {
                            _ = await Instance.PauseJobAsync();

                        }
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand CancelPrintCommand => new RelayCommand(async (p) => await CancelPrintAction());
        async Task CancelPrintAction()
        {
            try
            {
                if (IsPrinting)
                {
                    MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                                Strings.DialogCancelPrintHeadline,
                                Strings.DialogCancelPrintConent,
                                MessageDialogStyle.AffirmativeAndNegative
                                );
                    if (result == MessageDialogResult.Affirmative)
                    {
                        _ = await Instance.CancelJobAsync();
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand OpenAndSendGcodeFileCommand => new RelayCommand(async (p) => await OpenAndSendGcodeFileAction(p));
        async Task OpenAndSendGcodeFileAction(object parameter)
        {
            try
            {
                ObservableCollection<_File> gcodes = [];
                if (parameter is List<string> files && files.Count() > 0)
                {
                    gcodes = new ObservableCollection<_File>(files.Select(f => new _File()
                    {
                        FileName = Path.GetFileName(f),
                        FilePath = f,
                    }).ToList());
                }

                CustomDialog _dialog = new() { Title = Strings.UploadFiles };
                OctoPrintUploadModelDialogViewModel newDialogViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await RefreshModelListAction();

                }, async instance =>
                {

                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    await RefreshModelListAction();
                },
                _dialogCoordinator,
                Location,
                CurrentPath,
                gcodes.Count > 0 ? gcodes : null
                );

                _dialog.Content = new OctoPrintUploadModelDialogView()
                {
                    DataContext = newDialogViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);

            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand SelectedFileChangedCommand => new RelayCommand(async (p) => await SelectedFileChangedAction(p));
        async Task SelectedFileChangedAction(object args)
        {
            try
            {
                if (SelectedModelView == null)
                {
                    return;
                }
                OctoPrintModel model = SelectedModelView.Model;
                if (!model.IsFolder)
                {
                    if (model.File is not null)
                    {
                        _ = await Instance.SelectFileAsync(model.File, false);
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

        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }

        async void DispatcherTimer_Tick(object? sender, EventArgs e)
        {
            try
            {
                CurrentJobInfo = await Instance.GetJobInfoAsync();
                if (CurrentJobInfo is not null)
                {
                    if (!string.IsNullOrEmpty(CurrentJobInfo.State))
                    {
                        IsPrinting = (OctoPrintConnectionStates)Enum.Parse(typeof(OctoPrintConnectionStates), CurrentJobInfo.State) == OctoPrintConnectionStates.Printing;
                    }
                    if (IsPrinting)
                    {
                        IsPaused = !((OctoPrintConnectionStates)Enum.Parse(typeof(OctoPrintConnectionStates), CurrentJobInfo.State) == OctoPrintConnectionStates.Printing);
                    }
                }
                CurrentPrinterState = await Instance.GetCurrentPrinterStateAsync(true, 2);
                if (CurrentPrinterState is not null)
                {
                    if (CurrentPrinterState.Temperature == null)
                    {
                        return;
                    }

                    Heatbed = CurrentPrinterState.Temperature.Bed;
                    SetHeatbedTemp = Convert.ToInt32(Heatbed.Target);

                    Extruder1 = CurrentPrinterState.Temperature.Tool0;
                    SetExtruderTemp = Convert.ToInt32(Extruder1.Target);

                    HeatedChamber = CurrentPrinterState.Temperature.Chamber ?? new OctoPrintPrinterStateTemperatureInfo() { Actual = 0, Target = 0 };
                    SetHeatedChamberTemp = Convert.ToInt32(HeatedChamber.Target);

                    HasDoubleExtruder = CurrentPrinterState.Temperature.Tool1 is not null;
                    if (HasDoubleExtruder)
                    {
                        Extruder2 = CurrentPrinterState.Temperature.Tool1;
                        SetExtruderTemp2 = Convert.ToInt32(Extruder2.Target);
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

        #region Methods

        async Task InitServer()
        {
            try
            {
                if (!Instance.IsReady)
                    return;
                await Instance.CheckOnlineAsync();
                if (Instance.IsOnline)
                {
                    _dispatcherTimer.Interval = new TimeSpan(0, 0, 0, UpdateInterval);
                    if (_dispatcherTimer.IsEnabled)
                    {

                        return;
                    }
                    _dispatcherTimer.Start();

                    PrinterProfile = await Instance.GetPrinterProfileAsync(Printer);
                    if (PrinterProfile is not null)
                    {
                        HasHeatedBed = PrinterProfile.HasHeatedBed;
                        HasHeatedChamber = PrinterProfile.HasHeatedChamber;
                    }
                    await RefreshModelListAction();
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public void OnClose()
        {
            _dispatcherTimer?.Stop();
        }
        #endregion

        #region LifeCycle

        public async Task OnViewVisibleAsync()
        {
            await Task.Run(async () =>
            {
                await LoadDatabaseSettingsAction();
                await InitServer();
                await DispatchManager.UpdateUIThreadSaveAsync(async () =>
                {
                    OnPropertyChanged(nameof(IsLicenseValid));
                    if (ShowNote)
                    {
                        MessageDialogResult note = await _dialogCoordinator.ShowMessageAsync(this,
                            Strings.DialogRemoteControlPrintersHeadline,
                            string.Format(Strings.DialogRemoteControlPrintersFormatContent, Strings.OctoPrint),
                            MessageDialogStyle.AffirmativeAndNegative, new MetroDialogSettings()
                            {
                                AffirmativeButtonText = Strings.Understood,
                                NegativeButtonText = Strings.UnderstoodAndDontShowAgain
                            }
                            );
                        if (note == MessageDialogResult.Negative)
                        {
                            ShowNote = false;
                        }
                    }
                });
            });
        }

        public void OnViewHide()
        {
            _dispatcherTimer?.Stop();
        }
        #endregion
    }
}
