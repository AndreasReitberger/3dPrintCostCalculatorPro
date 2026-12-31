using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Events;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels.Dashboard
{
    public partial class DashboardStlViewerViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        readonly SharedCalculatorInstance SharedCalculatorInstance = SharedCalculatorInstance.Instance;
        #endregion

        #region Properties

        #region ModulState

        [ObservableProperty]
        public partial DashboardTabContentType TabContentType { get; set; }
        #endregion

        #region Expander

        [ObservableProperty]
        public partial bool ExpandProfileView { get; set; }
        partial void OnExpandProfileViewChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeInfo_ExpandView, value);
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
            if (!IsLoading && Math.Abs(value.Value - GlobalStaticConfiguration.GcodeInfo_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix) // Do not save the size when collapsed
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeInfo_ProfileWidth, value.Value);
            }
            if (_canProfileWidthChange)
                ResizeProfile(true);
        }

        #endregion


        #region Stl

        [ObservableProperty]
        public partial Stl? StlFile { get; set; }
        partial void OnStlFileChanged(Stl? value)
        {
            if (value != SharedCalculatorInstance.StlFile)
                SharedCalculatorInstance.StlFile = value;
        }

        [ObservableProperty]
        public partial ObservableCollection<Stl> StlFiles { get; set; } = [];
        partial void OnStlFilesChanged(ObservableCollection<Stl> value)
        {
            SharedCalculatorInstance.StlFiles = value;
        }

        [ObservableProperty]
        public partial IList SelectedStlFiles { get; set; } = new ArrayList();

        #endregion

        #endregion

        #region Settings 

        [ObservableProperty]
        public partial bool ShowCameraInfo { get; set; } = false;

        partial void OnShowCameraInfoChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Helix_ShowCameraInfo, value);
            }
        }

        [ObservableProperty]
        public partial bool ViewerRotateAroundMouseDownPoint { get; set; } = true;

        partial void OnViewerRotateAroundMouseDownPointChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Helix_RotateAroundMouseDownPoint, value);
            }
        }

        [ObservableProperty]
        public partial bool ShowGcodeInfos { get; set; } = false;

        partial void OnShowGcodeInfosChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ShowGcodeInfos, value);
            }
        }

        [ObservableProperty]
        public partial bool ShowGcodeGrid { get; set; } = false;

        partial void OnShowGcodeGridChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ShowGcodeGrid, value);
            }
        }

        #endregion

        #region Constructor
        public DashboardStlViewerViewModel(IDialogCoordinator dialog, DashboardTabContentType TabName)
        {
            TabContentType = TabName;

            _dialogCoordinator = dialog;
            RegisterMessages();

#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif

            SharedCalculatorInstance.OnStlsChanged += SharedCalculatorInstance_OnStlsChanged;
            SharedCalculatorInstance.OnSelectedStlChanged += SharedCalculatorInstance_OnSelectedStlChanged;

            StlFile = SharedCalculatorInstance.StlFile;
            StlFiles.CollectionChanged += StlFiles_CollectionChanged;

            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
        }
        public DashboardStlViewerViewModel(IDialogCoordinator dialog, DashboardTabContentType TabName, Stl stlFile)
        {
            TabContentType = TabName;

            _dialogCoordinator = dialog;
            RegisterMessages();

#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif

            SharedCalculatorInstance.OnStlsChanged += SharedCalculatorInstance_OnStlsChanged;
            SharedCalculatorInstance.OnSelectedStlChanged += SharedCalculatorInstance_OnSelectedStlChanged;

            StlFile = SharedCalculatorInstance.StlFile = stlFile;
            StlFiles.CollectionChanged += StlFiles_CollectionChanged;

            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
        }

        void RegisterMessages()
        {
            WeakReferenceMessenger.Default.Register<DashboardStlViewerViewModel, Stl>(this, static (r, m) => r.StlReceivedAsync(m));
            WeakReferenceMessenger.Default.Register<DashboardStlViewerViewModel, SettingsChangedEventArgs>(this, static (r, m) => r.SettingsChangedAction(m));
        }
        #endregion

        #region Messages
        void SettingsChangedAction(SettingsChangedEventArgs msg)
        {
            if (msg is not null)
            {

            }
        }

        void StlReceivedAsync(Stl msg)
        {
            if (msg is not null)
            {
                DispatchManager.UpdateUIThreadSave(() => StlFile = msg);
            }
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        void StlFiles_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(StlFiles));
            try
            {
                if (e is not null)
                {
                    switch (e.Action)
                    {
                        case NotifyCollectionChangedAction.Add:
                            foreach (object? item in e?.NewItems)
                            {
                                Stl newItem = (Stl)item;
                                if (newItem == null)
                                    continue;
                                SharedCalculatorInstance.AddStl(newItem);
                                //WeakReferenceMessenger.Default.Send(new GcodesChangedMessage() { Gcode = newItem, Action = MessagingAction.Add });
                            }

                            break;
                        case NotifyCollectionChangedAction.Remove:
                            foreach (object? item in e?.NewItems)
                            {
                                Stl newItem = (Stl)item;
                                if (newItem == null)
                                    continue;
                                SharedCalculatorInstance.RemoveStl(newItem);
                                //WeakReferenceMessenger.Default.Send(new GcodesChangedMessage() { Gcode = newItem, Action = MessagingAction.Remove });
                            }
                            break;
                        case NotifyCollectionChangedAction.Replace:
                            break;
                        case NotifyCollectionChangedAction.Move:
                            break;
                        case NotifyCollectionChangedAction.Reset:
                            SharedCalculatorInstance.StlFiles.Clear();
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
        void SharedCalculatorInstance_OnSelectedStlChanged(object? sender, StlChangedEventArgs e)
        {
            if (e is not null)
            {
                DispatchManager.UpdateUIThreadSave(() => StlFile = e.NewStl);
            }
        }
        void SharedCalculatorInstance_OnStlsChanged(object? sender, StlsChangedEventArgs e)
        {
            if (e is not null)
            {
                switch (e.Action)
                {
                    case NotifyCollectionChangedAction.Add:
                        if (e.NewItems is not null)
                        {
                            foreach (Stl file in e.NewItems)
                            {
                                // Check if item has not been added already
                                Stl? item = StlFiles.FirstOrDefault(c => c.Id == file.Id);
                                if (item is not null) continue;
                                StlFiles.Add(file);
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Remove:
                        if (e.OldItems is not null)
                        {
                            foreach (Stl file in e.OldItems)
                            {
                                Stl? item = StlFiles.FirstOrDefault(f => f.Id == file.Id);
                                if (item == null) continue;
                                StlFiles.Remove(item);
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Replace:
                        break;
                    case NotifyCollectionChangedAction.Move:
                        break;
                    case NotifyCollectionChangedAction.Reset:
                        StlFiles.Clear();
                        break;
                    default:
                        break;
                }
            }
        }
        #endregion

        #endregion

        #region ICommand & Actions

        #region Database

        //public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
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
                        ApplicationSettingsKey.Helix_ShowCameraInfo,
                        ApplicationSettingsKey.Helix_RotateAroundMouseDownPoint,

                        ApplicationSettingsKey.GcodeViewer_ExpandProfileView,
                        ApplicationSettingsKey.GcodeViewer_ProfileWidth,
                    ]);

                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            ShowCameraInfo = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Helix_ShowCameraInfo, true);
                            ViewerRotateAroundMouseDownPoint = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Helix_RotateAroundMouseDownPoint, true);

                            ExpandProfileView = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.GcodeInfo_ExpandView);
                            _tempProfileWidth = DatabaseHandler.GetSettingsObject<double>(settings, ApplicationSettingsKey.GcodeInfo_ProfileWidth);
                            ProfileWidth = ExpandProfileView ?
                                new GridLength(_tempProfileWidth) :
                                new GridLength(GlobalStaticConfiguration.GcodeMultiParser_WidthCollapsed);

                            IsLoading = false;
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventPageRefreshedFormated, nameof(DashboardStlViewerViewModel)));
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

        [RelayCommand]
        void ZoomToFit(object p)
        {
            if (p is Controls.PrintViewport viewport)
                viewport.ZoomExtents();
        }


        #endregion

        #region Methods

        #region Expander
        void ResizeProfile(bool dueToChangedSize)
        {
            _canProfileWidthChange = false;

            if (dueToChangedSize)
            {
                ExpandProfileView = Math.Abs(ProfileWidth.Value - GlobalStaticConfiguration.RepetierServerPro_Panel_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix;
            }
            else
            {
                if (ExpandProfileView)
                {
                    ProfileWidth = Math.Abs(_tempProfileWidth - GlobalStaticConfiguration.RepetierServerPro_Panel_WidthCollapsed) < GlobalStaticConfiguration.FloatPointFix ?
                        new GridLength(GlobalStaticConfiguration.RepetierServerPro_Panel_DefaultWidthExpanded) :
                        new GridLength(_tempProfileWidth);
                }
                else
                {
                    _tempProfileWidth = ProfileWidth.Value;
                    ProfileWidth = new GridLength(GlobalStaticConfiguration.RepetierServerPro_Panel_WidthCollapsed);
                }
            }

            _canProfileWidthChange = true;
        }
        #endregion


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
            SharedCalculatorInstance.OnStlsChanged -= SharedCalculatorInstance_OnStlsChanged;
            SharedCalculatorInstance.OnSelectedStlChanged -= SharedCalculatorInstance_OnSelectedStlChanged;
            StlFiles.CollectionChanged -= StlFiles_CollectionChanged;
            WeakReferenceMessenger.Default.UnregisterAll(this);
#if !OpenSource
            LicenseManager.OnLicenseStateChanged -= LicenseManager_OnLicenseStateChanged;
#endif
        }
        #endregion
    }
}
