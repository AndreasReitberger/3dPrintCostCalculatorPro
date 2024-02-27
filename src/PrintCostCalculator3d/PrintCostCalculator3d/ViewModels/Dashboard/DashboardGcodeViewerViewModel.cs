
#define USE_HELIX
using AndreasReitberger.Parser.Gcode;
using CommunityToolkit.Mvvm.Messaging;
#if NETFRAMEWORK
using HelixToolkit.Wpf.SharpDX;
using HelixToolkit.Wpf.SharpDX.Animations;
#else
using HelixToolkit.SharpDX.Core;
using HelixToolkit.SharpDX.Core.Animations;
using HelixToolkit.Wpf.SharpDX;
#endif
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Documentation;
using PrintCostCalculator3d.Models.Events;
using PrintCostCalculator3d.Models.GCode;
using PrintCostCalculator3d.Models.Messaging;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels.Dashboard
{

    public partial class DashboardGcodeViewerViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        readonly SharedCalculatorInstance SharedCalculatorInstance = SharedCalculatorInstance.Instance;
        #endregion

        #region Fields
        public Viewport3DX viewGcode2d;
        public Viewport3DX viewGcode3d;
        #endregion

        #region Properties

        #region ModulState

        [ObservableProperty]
        DashboardTabContentType tabContentType;
        #endregion

        #region Expander

        [ObservableProperty]
        bool expandProfileView;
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
        GridLength profileWidth;
        partial void OnProfileWidthChanged(GridLength value)
        {
            if (!IsLoading && Math.Abs(value.Value - GlobalStaticConfiguration.GcodeInfo_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix)
            {
                // Do not save the size when collapsed
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeInfo_ProfileWidth, value.Value);
            }
            if (_canProfileWidthChange)
                ResizeProfile(true);
        }

        #endregion

        #region Gcode

        [ObservableProperty]
        Gcode? gcode;
        partial void OnGcodeChanged(Gcode? value)
        {
            if (value != SharedCalculatorInstance.Gcode)
                SharedCalculatorInstance.Gcode = value;
            Task.Run(async () => await CreateGcodeModelAction(value));
        }

        [ObservableProperty]
        ObservableCollection<Gcode> gcodes = [];
        partial void OnGcodesChanged(ObservableCollection<Gcode> value)
        {
            SharedCalculatorInstance.GcodeFiles = value;
        }

        [ObservableProperty]
        IList selectedGcodeFiles = new ArrayList();

        [ObservableProperty]
        int progressLayerModel = 0;

        [ObservableProperty]
        bool isWorking = false;

        #endregion

        #region 3dModel
        public SceneNodeGroupModel3D GroupModel { get; } = new SceneNodeGroupModel3D();
        public ObservableCollection<Animation> Animations { get; } = [];

        public TextureModel EnvironmentMap { get; }

        [ObservableProperty]
        bool renderEnviromentMap = false;

        #region GcodeViewer

        [ObservableProperty]
        EffectsManager effectManager = GlobalStaticConfiguration.DefaulftEffectManager; //new DefaultEffectsManager();

        [ObservableProperty]
        HelixToolkit.Wpf.SharpDX.PerspectiveCamera gcodeCamera = new()
        {
            LookDirection = new Vector3D(0, 0, -200),
            Position = new Point3D(100, 100, 200),
            UpDirection = new Vector3D(0, 1, 0),
            FarPlaneDistance = 5000,
            NearPlaneDistance = 0.1f
        };

        [ObservableProperty]
        HelixToolkit.Wpf.SharpDX.PerspectiveCamera gcode3dCamera = new()
        {
            LookDirection = new Vector3D(0, 500, -100),
            Position = new Point3D(100, -300, 100),
            UpDirection = new Vector3D(0, -0.5, 1),
            FarPlaneDistance = 5000,
            NearPlaneDistance = 0.1f,
        };

        [ObservableProperty]
        LineGeometryModel3D gcodeLayerGeometry;

        [ObservableProperty]
        ObservableElement3DCollection gcode3dLayerGeometry;

        [ObservableProperty]
        MeshGeometryModel3D model;

        [ObservableProperty]
        ObservableCollection<MeshGeometryModel3D> models = [];

        [ObservableProperty]
        Color gcodeColor = Colors.Orange;

        [ObservableProperty]
        int gcodeThickness = 4;

        [ObservableProperty]
        int gcodeLayer = 0;

        [ObservableProperty]
        int gcodeMaxLayer = 0;

        #endregion

        #endregion

        #endregion

        #region Settings 

        [ObservableProperty]
        bool showCameraInfo = false;
        partial void OnShowCameraInfoChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Helix_ShowCameraInfo, value);
            }
        }

        [ObservableProperty]
        bool viewerRotateAroundMouseDownPoint = true;
        partial void OnViewerRotateAroundMouseDownPointChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Helix_RotateAroundMouseDownPoint, value);
            }
        }

        [ObservableProperty]
        bool showGcodeInfos = false;
        partial void OnShowGcodeInfosChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ShowGcodeInfos, value);
            }
        }

        [ObservableProperty]
        bool showGcodeGrid = false;
        partial void OnShowGcodeGridChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ShowGcodeGrid, value);
            }
        }

        #endregion

        #region Constructor
        public DashboardGcodeViewerViewModel(IDialogCoordinator dialog, DashboardTabContentType TabName)
        {
            TabContentType = TabName;

            _dialogCoordinator = dialog;
            RegisterMessages();

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            SharedCalculatorInstance.OnGcodesChanged += SharedCalculatorInstance_OnGcodesChanged;
            SharedCalculatorInstance.OnSelectedGcodeChanged += SharedCalculatorInstance_OnSelectedGcodeChanged;

            Gcode = SharedCalculatorInstance.Gcode;
            Gcodes = new ObservableCollection<Gcode>(SharedCalculatorInstance.GcodeFiles);
            Gcodes.CollectionChanged += Gcodes_CollectionChanged;

            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, this.GetType().Name));
        }

        void RegisterMessages()
        {
            WeakReferenceMessenger.Default.Register<DashboardGcodeViewerViewModel, SettingsChangedEventArgs>(this, static (r, m) => r.SettingsChangedAction(m));
            WeakReferenceMessenger.Default.Register<DashboardGcodeViewerViewModel, GcodesChangedMessage>(this, static async (r, m) => await r.GcodesChangedActionAsync(m));
        }
        #endregion

        #region Messages
        void SettingsChangedAction(SettingsChangedEventArgs msg)
        {
            if (msg is not null)
            {

            }
        }
        async Task GcodesChangedActionAsync(GcodesChangedMessage msg)
        {
            if (msg is not null)
            {
                if (msg.Gcode == null) return;
                switch (msg.Action)
                {
                    case MessagingAction.SetSelected:
                    case MessagingAction.Add:
                        Gcode = msg.Gcode;
                        await CreateGcodeModelAction(Gcode);
                        break;
                    case MessagingAction.ClearHelixView:
                    case MessagingAction.Remove:
                        Gcode = null;
                        GcodeLayerGeometry = new LineGeometryModel3D();
                        Gcode3dLayerGeometry = new ObservableElement3DCollection();
                        break;
                    case MessagingAction.Invalidate:
                        break;
                    default:
                        break;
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

        void OnProgressLayerModelUpdateAction(int progress)
        {
            ProgressLayerModel = progress;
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
                            foreach (object? gc in e.NewItems)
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
                        if (e?.NewItems is not null)
                        {
                            foreach (Gcode gc in e.NewItems)
                            {
                                // Check if item has not been added already
                                Gcode? item = Gcodes.FirstOrDefault(c => c.Id == gc.Id);
                                if (item is not null) continue;
                                Gcodes.Add(gc);
                            }

                        }
                        break;
                    case NotifyCollectionChangedAction.Remove:
                        if (e?.OldItems is not null)
                        {
                            foreach (Gcode gc in e.OldItems)
                            {
                                Gcode? item = Gcodes.FirstOrDefault(c => c.Id == gc.Id);
                                if (item == null) continue;
                                Gcodes.Remove(item);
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

        #region ICommand & Actions

        #region Database

        public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        async Task LoadDatabaseSettingsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.Helix_ShowCameraInfo,
                        ApplicationSettingsKey.Helix_RotateAroundMouseDownPoint,

                        ApplicationSettingsKey.GcodeViewer_ExpandProfileView,
                        ApplicationSettingsKey.GcodeViewer_ProfileWidth,
                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            ShowCameraInfo = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Helix_ShowCameraInfo, true);
                            ViewerRotateAroundMouseDownPoint = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Helix_RotateAroundMouseDownPoint, true);

                            ExpandProfileView = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.GcodeInfo_ExpandView);
                            _tempProfileWidth = DatabaseHandler.Instance.GetSettingsObject<double>(settings, ApplicationSettingsKey.GcodeInfo_ProfileWidth);
                            ProfileWidth = ExpandProfileView ?
                                new GridLength(_tempProfileWidth) :
                                new GridLength(GlobalStaticConfiguration.GcodeMultiParser_WidthCollapsed);

                            IsLoading = false;
                            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventPageRefreshedFormated, nameof(DashboardGcodeViewerViewModel)));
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

        #region General
        public ICommand OpenDocumentationCommand => new RelayCommand((p) => OpenDocumentationAction(p));

        void OpenDocumentationAction(object parameter)
        {
            string modul = parameter as string;
            if (string.IsNullOrEmpty(modul))
            {
                return;
            }

            switch (modul)
            {
                case "GcodeParser":
                    DocumentationManager.OpenDocumentation(DocumentationIdentifier.GcodeParser);
                    break;

                default:
                    DocumentationManager.OpenDocumentation(DocumentationIdentifier.Default);
                    break;
            }
        }
        #endregion

        #region Helix3dView
        public ICommand ZoomToFitCommand => new RelayCommand((p) => ZoomToFitAction(p));
        void ZoomToFitAction(object p)
        {
            try
            {
                if (p is Viewport3DX v)
                {
                    v.ZoomExtents();
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand ChangeCameraGridCommand => new RelayCommand((p) => ChangeCameraGridAction(p));
        void ChangeCameraGridAction(object p)
        {
            try
            {
                /* Media3D
                string arg = p as string;
                if (string.IsNullOrEmpty(arg))
                    return;
                switch(arg)
                {
                    case "left":
                        GcodeCamera.UpDirection = new Vector3D(-0.5, 0, 1);
                        GcodeCamera.LookDirection = new Vector3D(0, 0, 100);
                        GcodeCamera.Position = new Point3D(100, 0, 0);
                        GcodeCamera.LookAt(new Point3D(0, 0, 0), 1);
                        break;
                    case "right":
                        GcodeCamera.UpDirection = new Vector3D(0, 1, 0.5);
                        GcodeCamera.LookDirection = new Vector3D(100, 0, 0);
                        GcodeCamera.Position = new Point3D(0, 0, 100);
                        GcodeCamera.LookAt(new Point3D(0, 0, 0), 1);
                        break;
                    case "plate":
                    default:
                        GcodeCamera.UpDirection = new Vector3D(0, 1, 0.5);
                        GcodeCamera.LookDirection = new Vector3D(0, 0, 0);
                        GcodeCamera.Position = new Point3D(0, 0, 100);
                        GcodeCamera.LookAt(new Point3D(0, 0, 0), 1);
                        break;
                }
                WeakReferenceMessenger.Default.Send(new NotificationMessage(SelectedGcodeFiles, "ResetCameraGcode"));
                */
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion


        #region Gcode
        public ICommand Create2dGcodeLayerModelCommand => new RelayCommand(async (p) => await Create2dGcodeLayerModelAction());
        async Task Create2dGcodeLayerModelAction()
        {
            try
            {
                if (Gcode == null || Gcode.LayerModelGenerated)
                {
                    return;
                }

                Progress<int> prog = new(percent => OnProgressLayerModelUpdateAction(percent));
                List<HelixToolkit.Wpf.LinesVisual3D> modelLayer = await GcodeModelBuilder.Instance.Create2dGcodeLayerModelListAsync(Gcode, prog);

                //Application.Current.Dispatcher.Invoke(() =>
                viewGcode2d.Dispatcher.Invoke(() =>
                {
                    Gcode.ModelLayers = modelLayer;
                    GcodeMaxLayer = Gcode.ModelLayers.Count - 1;
                    GcodeLayer = 0;
                    GcodeLayer = 1;
                });
                //WeakReferenceMessenger.Default.Send(new NotificationMessage(SelectedGcodeFiles, "ZoomToFitGcode"));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand Create3dGcodeLayerModelCommand => new RelayCommand(async (p) => await Create3dGcodeLayerModelAction());
        async Task Create3dGcodeLayerModelAction()
        {
            try
            {
                if (Gcode == null) return;
                if (!Gcode.LayerModelGenerated)
                {
                    Progress<int> prog = new(percent => OnProgressLayerModelUpdateAction(percent));
                    List<LineBuilder> model3d = await GcodeModelBuilder.Instance.BuildGcodeLayerModelListAsync(Gcode, prog);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Gcode.Model3d = model3d;
                        Gcode.LayerModelGenerated = true;
                    });
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand CreateGcodeModelCommand => new RelayCommand(async (p) => await CreateGcodeModelAction(p));
        async Task CreateGcodeModelAction(object parameter)
        {
            try
            {
                if (parameter is Gcode gcode)
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsWorking = true);
                    // Created layer model if needed
                    if (gcode.Model3d.Count == 0 && !gcode.LayerModelGenerated)
                    {
                        await Create3dGcodeLayerModelAction();
                    }
                    GcodeMaxLayer = Gcode.Model3d.Count - 1;
                    GcodeLayer = 0;
                    GcodeLayer = 1;
                    GcodeColor = (Color)Application.Current.Resources["MahApps.Colors.Accent"];
                    // 2D
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        LineBuilder lineBuilder = gcode.GetGcodeLayerLineBuilder(GcodeLayer);
                        LineGeometryModel3D layerGeometry = new()
                        {
                            Color = GcodeColor,
                            Geometry = lineBuilder.ToLineGeometry3D(),
                            Transform = new TranslateTransform3D(new Vector3D(0, 0, 0))
                        };
                        GcodeLayerGeometry = layerGeometry;
                    });
                    // 3D
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        ObservableElement3DCollection collection = new();
                        foreach (LineBuilder builder in gcode.Model3d)
                        {
                            LineGeometryModel3D layer = new()
                            {
                                Color = GcodeColor,
                                Geometry = builder.ToLineGeometry3D()
                            };
                            layer.Transform = new TranslateTransform3D(new Vector3D(0, 0, layer.Bounds.Depth));
                            collection.Add(layer);
                        }
                        Gcode3dLayerGeometry = collection;
                    });
                    WeakReferenceMessenger.Default.Send(new NotificationMessage(SelectedGcodeFiles, "ZoomToFitGcode"));
                }
                else
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        ProgressLayerModel = 0;
                        GcodeLayerGeometry = new LineGeometryModel3D();
                        Gcode3dLayerGeometry = new ObservableElement3DCollection();
                        GcodeLayer = 0;
                        GcodeMaxLayer = 0;
                    });
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            if (viewGcode2d is not null)
            {
                viewGcode2d.ZoomExtents();
            }
            if (viewGcode3d is not null)
            {
                viewGcode3d.ZoomExtents();
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => IsWorking = false);
        }

        public ICommand SelectedGcodeChangedCommand => new RelayCommand((p) => SelectedGcodeChangedAction(p));
        void SelectedGcodeChangedAction(object p)
        {
            try
            {
                // Replaced with CreateGcodeModelAction()
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand SelectedLayerChangedCommand => new RelayCommand((p) => SelectedLayerChangedAction());
        void SelectedLayerChangedAction()
        {
            try
            {
                if (Gcode == null)
                {
                    return;
                }

                // 2D
                LineBuilder lineBuilder = Gcode.GetGcodeLayerLineBuilder(GcodeLayer);
                GcodeColor = (Color)Application.Current.Resources["MahApps.Colors.Accent"];
                LineGeometryModel3D layerGeometry = new();
                layerGeometry.Color = GcodeColor;
                layerGeometry.Geometry = lineBuilder.ToLineGeometry3D();
                layerGeometry.Transform = new TranslateTransform3D(new Vector3D(0, 0, 0));

                GcodeLayerGeometry = layerGeometry;
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand DeleteSelectedGcodeFileCommand => new RelayCommand((p) => DeleteSelectedGcodeFileAction(p));
        void DeleteSelectedGcodeFileAction(object p)
        {
            try
            {
                if (p is Gcode gcode)
                {
                    _ = Gcodes.Remove(gcode);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, gcode.FileName));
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

        #region Gcode

        #endregion

        public async Task OnViewVisibleAsync()
        {
            await Task.Run(async () =>
            {
                await LoadDatabaseSettingsAction();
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
