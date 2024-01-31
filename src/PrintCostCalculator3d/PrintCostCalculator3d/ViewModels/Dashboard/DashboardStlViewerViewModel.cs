using CommunityToolkit.Mvvm.Messaging;
#if NETFRAMEWORK
using HelixToolkit.Wpf.SharpDX;
using HelixToolkit.Wpf.SharpDX.Animations;
using HelixToolkit.Wpf.SharpDX.Assimp;
using HelixToolkit.Wpf.SharpDX.Controls;
using HelixToolkit.Wpf.SharpDX.Model;
using HelixToolkit.Wpf.SharpDX.Model.Scene;
#else
using HelixToolkit.SharpDX.Core;
using HelixToolkit.SharpDX.Core.Animations;
using HelixToolkit.SharpDX.Core.Assimp;
using HelixToolkit.SharpDX.Core.Model;
using HelixToolkit.SharpDX.Core.Model.Scene;
using HelixToolkit.Wpf.SharpDX;
using HelixToolkit.Wpf.SharpDX.Controls;
#endif
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Events;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.ViewModels.Helix;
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
    public class DashboardStlViewerViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        readonly SharedCalculatorInstance SharedCalculatorInstance = SharedCalculatorInstance.Instance;
        #endregion

        #region Properties

        #region ModulState
        public DashboardTabContentType TabContentType { get; set; }
        #endregion

        #region Expander
        bool _expandProfileView;
        public bool ExpandProfileView
        {
            get => _expandProfileView;
            set
            {
                if (value == _expandProfileView)
                    return;

                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeInfo_ExpandView, value);
                }
                _expandProfileView = value;
                if (_canProfileWidthChange)
                    ResizeProfile(false);
                OnPropertyChanged();
            }
        }

        bool _canProfileWidthChange = true;
        double _tempProfileWidth;

        GridLength _profileWidth;
        public GridLength ProfileWidth
        {
            get => _profileWidth;
            set
            {
                if (value == _profileWidth)
                    return;

                if (!IsLoading && Math.Abs(value.Value - GlobalStaticConfiguration.GcodeInfo_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix) // Do not save the size when collapsed
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.GcodeInfo_ProfileWidth, value.Value);
                }
                _profileWidth = value;
                if (_canProfileWidthChange)
                    ResizeProfile(true);
                OnPropertyChanged();
            }
        }

        #endregion

        #region 3dModel
        HelixToolkitScene scene;
        public SceneNodeGroupModel3D GroupModel { get; } = new SceneNodeGroupModel3D();
        public ObservableCollection<Animation> Animations { get; } = new ObservableCollection<Animation>();

        //NodeAnimationUpdater animationUpdater;
        readonly CompositionTargetEx compositeHelper = new();

        public TextureModel EnvironmentMap { get; }

        bool _renderEnviromentMap = false;
        public bool RenderEnvironmentMap
        {
            get => _renderEnviromentMap;
            set
            {
                if (_renderEnviromentMap == value) return;
                _renderEnviromentMap = value;
                OnPropertyChanged();
            }
        }

        EffectsManager _effectManager = GlobalStaticConfiguration.DefaulftEffectManager;
        public EffectsManager EffectsManager
        {
            get => _effectManager;
            set
            {
                if (_effectManager == value)
                    return;
                _effectManager = value;
                OnPropertyChanged();
            }
        }

        HelixToolkit.Wpf.SharpDX.PerspectiveCamera _stl3dCamera = new()
        {
            LookDirection = new Vector3D(0, -10, -10),
            Position = new Point3D(0, 125, 125),
            UpDirection = new Vector3D(0, 1, 0),
            FarPlaneDistance = 5000,
            NearPlaneDistance = 0.1f,

        };
        public HelixToolkit.Wpf.SharpDX.PerspectiveCamera Stl3dCamera
        {
            get => _stl3dCamera;
            set
            {
                if (_stl3dCamera == value)
                    return;
                _stl3dCamera = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #region Stl

        bool _isLoadingStl = false;
        public bool IsLoadingStl
        {
            get => _isLoadingStl;
            set
            {
                if (_isLoadingStl == value)
                    return;
                _isLoadingStl = value;
                OnPropertyChanged();
            }
        }

        Stl _stlFile;
        public Stl StlFile
        {
            get => _stlFile;
            set
            {
                if (_stlFile == value) return;
                _stlFile = value;
                if (_stlFile != SharedCalculatorInstance.StlFile)
                    SharedCalculatorInstance.StlFile = value;
                if (_stlFile != null)
                {
                    if (!IsLoadingStl)
                    {
                        string path = _stlFile.StlFilePath;
                        Read3dFile(path);
                    }
                }
                else
                {
                    Clear3dViewer();
                }
                OnPropertyChanged();
            }
        }

        ObservableCollection<Stl> _stlFiles = new();
        public ObservableCollection<Stl> StlFiles
        {
            get => _stlFiles;
            set
            {
                if (_stlFiles == value) return;
                _stlFiles = value;
                SharedCalculatorInstance.StlFiles = _stlFiles;
                OnPropertyChanged();

            }
        }

        IList _selectedStlFiles = new ArrayList();
        public IList SelectedStlFiles
        {
            get => _selectedStlFiles;
            set
            {
                if (Equals(value, _selectedStlFiles))
                    return;
                _selectedStlFiles = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #endregion

        #region Settings 
        bool _showCameraInfo = false;
        public bool ShowCameraInfo
        {
            get => _showCameraInfo;
            set
            {
                if (_showCameraInfo == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Helix_ShowCameraInfo, value);
                }
                _showCameraInfo = value;
                OnPropertyChanged();
            }
        }

        bool _viewerRotateAroundMouseDownPoint = true;
        public bool ViewerRotateAroundMouseDownPoint
        {
            get => _viewerRotateAroundMouseDownPoint;
            set
            {
                if (_viewerRotateAroundMouseDownPoint == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Helix_RotateAroundMouseDownPoint, value);
                }
                _viewerRotateAroundMouseDownPoint = value;
                OnPropertyChanged();
            }
        }

        bool _showGcodeInfos = false;
        public bool ShowGcodeInfos
        {
            get => _showGcodeInfos;
            set
            {
                if (_showGcodeInfos == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ShowGcodeInfos, value);
                }
                _showGcodeInfos = value;
                OnPropertyChanged();
            }
        }

        bool _showGcodeGrid = false;
        public bool ShowGcodeGrid
        {
            get => _showGcodeGrid;
            set
            {
                if (_showGcodeGrid == value)
                    return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ShowGcodeGrid, value);
                }
                _showGcodeGrid = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #region Constructor
        public DashboardStlViewerViewModel(IDialogCoordinator dialog, DashboardTabContentType TabName)
        {
            TabContentType = TabName;

            _dialogCoordinator = dialog;
            RegisterMessages();

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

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

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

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
            if (msg != null)
            {

            }
        }

        void StlReceivedAsync(Stl msg)
        {
            if (msg != null)
            {
                StlFile = msg;
                Read3dFile(StlFile.StlFilePath);
            }
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        void StlFiles_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(StlFiles));
            try
            {
                if (e != null)
                {
                    switch (e.Action)
                    {
                        case NotifyCollectionChangedAction.Add:
                            foreach (var item in e.NewItems)
                            {
                                Stl newItem = (Stl)item;
                                if (newItem == null)
                                    continue;
                                SharedCalculatorInstance.AddStl(newItem);
                                //WeakReferenceMessenger.Default.Send(new GcodesChangedMessage() { Gcode = newItem, Action = MessagingAction.Add });
                            }

                            break;
                        case NotifyCollectionChangedAction.Remove:
                            foreach (var item in e.NewItems)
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
        void SharedCalculatorInstance_OnSelectedStlChanged(object sender, StlChangedEventArgs e)
        {
            if (e != null)
            {
                StlFile = e.NewStl;
            }
        }
        void SharedCalculatorInstance_OnStlsChanged(object sender, StlsChangedEventArgs e)
        {
            if (e != null)
            {
                switch (e.Action)
                {
                    case NotifyCollectionChangedAction.Add:
                        if (e.NewItems != null)
                        {
                            foreach (Stl file in e.NewItems)
                            {
                                // Check if item has not been added already
                                var item = StlFiles.FirstOrDefault(c => c.Id == file.Id);
                                if (item != null) continue;
                                StlFiles.Add(file);
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Remove:
                        if (e.OldItems != null)
                        {
                            foreach (Stl file in e.OldItems)
                            {
                                var item = StlFiles.FirstOrDefault(f => f.Id == file.Id);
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
        #endregion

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

        #region Helix

        public void StartAnimation()
        {
            compositeHelper.Rendering += CompositeHelper_Rendering;
        }

        public void StopAnimation()
        {
            compositeHelper.Rendering -= CompositeHelper_Rendering;
        }

        void CompositeHelper_Rendering(object sender, RenderingEventArgs e)
        {
            /*
            if (animationUpdater != null)
            {
                animationUpdater.Update(Stopwatch.GetTimestamp(), Stopwatch.Frequency);
            }
            */
        }

        /**/
        void Read3dFile(string path)
        {
            if (path == null || IsLoadingStl)
            {
                return;
            }
            StopAnimation();

            IsLoadingStl = true;
            LogHelper.LogInfoThreadSave(logger, $"Start loading stl file for 3d viewer: {path}");
            _ = Task.Run(() =>
              {
                  Importer loader = new();
                  loader.AssimpExceptionOccurred += Loader_AssimpExceptionOccurred;
                  HelixToolkitScene res = loader.Load(path);
                  LogHelper.LogInfoThreadSave(logger, $"Result from stl file: {res?.Root?.Name}");
                  return res;
              }).ContinueWith((result) =>
              {
                  IsLoadingStl = false;
                  LogHelper.LogInfoThreadSave(logger, $"Loading stl file done, processing result now");
                  if (result.IsCompleted)
                  {
                      if (result.IsCompleted)
                      {
                          LogHelper.LogInfoThreadSave(logger, $"Stl result completed, creating 3d scene: completed? => {result.IsCompleted}");
                          scene = result.Result;
                          Animations.Clear();
                          GroupModel.Clear();
                          if (scene != null)
                          {
                              if (scene.Root != null)
                              {
                                  foreach (SceneNode node in scene.Root.Traverse())
                                  {
                                      if (node is MaterialGeometryNode m)
                                      {
                                          if (m.Material is PBRMaterialCore pbr)
                                          {
                                              pbr.RenderEnvironmentMap = RenderEnvironmentMap;
                                          }
                                          else if (m.Material is PhongMaterialCore phong)
                                          {
                                              phong.RenderEnvironmentMap = RenderEnvironmentMap;
                                          }
                                      }
                                  }

                                  _ = GroupModel.AddNode(scene.Root);
                                  if (scene.HasAnimation)
                                  {
                                      foreach (Animation ani in scene.Animations)
                                      {
                                          Animations.Add(ani);
                                      }
                                  }
                                  foreach (SceneNode n in scene.Root.Traverse())
                                  {
                                      n.Tag = new AttachedNodeViewModel(n);
                                  }
                                  LogHelper.LogInfoThreadSave(logger, "Stl loading completed successfully!");
                              }
                              else
                              {
                                  LogHelper.LogInfoThreadSave(logger, "The root for the scene was null");
                              }
                          }
                          else
                          {
                              LogHelper.LogErrorThreadSave(logger, $"Loading stl result was null");
                              EventManager.Instance.LogError(new Exception("Loading stl result was null"));
                          }
                      }
                  }
                  else if (result.IsFaulted && result.Exception != null)
                  {
                      LogHelper.LogErrorThreadSave(logger, $"Loading stl was faulty: {JsonConvertHelper.ToSettingsString(result.Exception)}");
                      EventManager.Instance.LogError(result.Exception);
                      //MessageBox.Show(result.Exception?.Message);
                  }

              }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        void Loader_AssimpExceptionOccurred(object sender, Exception e)
        {
            LogHelper.LogErrorThreadSave(logger, e.Message, e);
            EventManager.Instance.LogError(e);
        }

        void Clear3dViewer()
        {
            try
            {
                if (scene != null)
                {
                    Animations.Clear();
                    GroupModel.Clear();
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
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
