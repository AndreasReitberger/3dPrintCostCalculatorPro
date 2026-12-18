using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using HelixToolkit.SharpDX.Core;
using HelixToolkit.SharpDX.Core.Animations;
using HelixToolkit.SharpDX.Core.Assimp;
using HelixToolkit.SharpDX.Core.Model;
using HelixToolkit.SharpDX.Core.Model.Scene;
using HelixToolkit.Wpf.SharpDX;
using HelixToolkit.Wpf.SharpDX.Controls;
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

        #region 3dModel
        HelixToolkitScene? scene;
        public SceneNodeGroupModel3D GroupModel { get; } = new SceneNodeGroupModel3D();
        public ObservableCollection<Animation> Animations { get; } = [];

        readonly CompositionTargetEx compositeHelper = new();

        public TextureModel EnvironmentMap { get; }

        [ObservableProperty]
        public partial bool RenderEnvironmentMap { get; set; } = false;

        [ObservableProperty]
        public partial EffectsManager EffectManager { get; set; } = GlobalStaticConfiguration.DefaulftEffectManager;

        [ObservableProperty]
        public partial HelixToolkit.Wpf.SharpDX.PerspectiveCamera Stl3dCamera { get; set; } = new()
        {
            LookDirection = new Vector3D(0, -10, -10),
            Position = new Point3D(0, 125, 125),
            UpDirection = new Vector3D(0, 1, 0),
            FarPlaneDistance = 5000,
            NearPlaneDistance = 0.1f,

        };

        #endregion

        #region Stl

        [ObservableProperty]
        public partial bool IsLoadingStl { get; set; } = false;

        [ObservableProperty]
        public partial bool IsSceneLoaded { get; set; } = false;

        [ObservableProperty]
        public partial Stl? StlFile { get; set; }
        partial void OnStlFileChanged(Stl? value)
        {
            if (value != SharedCalculatorInstance.StlFile)
                SharedCalculatorInstance.StlFile = value;
            if (value is not null)
            {
                if (!IsLoadingStl)
                {
                    Read3dFile(value.StlFilePath);
                }
            }
            else
            {
                Clear3dViewer();
            }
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
                StlFile = msg;
                Read3dFile(StlFile.StlFilePath);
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
                StlFile = e.NewStl;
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

        #region Helix3dView
        //public ICommand ZoomToFitCommand => new RelayCommand((p) => ZoomToFitAction(p));
        [RelayCommand]
        void ZoomToFit(object p)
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

        void CompositeHelper_Rendering(object? sender, RenderingEventArgs e)
        {
            /*
            if (animationUpdater is not null)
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

            IsSceneLoaded = false;
            IsLoadingStl = true;
            LogHelper.LogInfoThreadSave(logger, $"Start loading stl file for 3d viewer: {path}");
            _ = Task.Run(() =>
              {
                  Importer loader = new();
                  loader.AssimpExceptionOccurred += Loader_AssimpExceptionOccurred;
                  using System.IO.FileStream fileStream = System.IO.File.OpenRead(path);
                  string formatHint = System.IO.Path.GetExtension(path).TrimStart('.');
                  ErrorCode importResult = loader.Load(fileStream, path, formatHint, out HelixToolkitScene res, null);
                  if (importResult != ErrorCode.Succeed)
                  {
                      throw new System.IO.InvalidDataException($"Assimp could not import the STL file '{path}'. Import result: {importResult}.");
                  }
                  LogHelper.LogInfoThreadSave(logger, $"Result from stl file: {res?.Root?.Name}");
                  return res;
              }).ContinueWith((result) =>
              {
                  IsLoadingStl = false;
                  LogHelper.LogInfoThreadSave(logger, $"Loading stl file done, processing result now");
                  if (result.IsCompletedSuccessfully)
                  {
                      LogHelper.LogInfoThreadSave(logger, $"Stl result completed, creating 3d scene: completed? => {result.IsCompleted}");
                      scene = result.Result;
                      Animations.Clear();
                      GroupModel.Clear();
                      if (scene is not null)
                      {
                          if (scene.Root is not null)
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

                              if (GroupModel.AddNode(scene.Root))
                              {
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
                                  IsSceneLoaded = true;
                                  LogHelper.LogInfoThreadSave(logger, "Stl loading completed successfully!");
                              }
                              else
                              {
                                  const string message = "Failed to add the STL scene root to the Helix viewport.";
                                  LogHelper.LogErrorThreadSave(logger, message);
                                  EventManager.Instance.LogError(new InvalidOperationException(message));
                              }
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
                  else if (result.IsFaulted && result.Exception is not null)
                  {
                      LogHelper.LogErrorThreadSave(logger, $"Loading stl was faulty: {JsonConvertHelper.ToSettingsString(result.Exception)}");
                      EventManager.Instance.LogError(result.Exception);
                      //MessageBox.Show(result.Exception?.Message);
                  }

              }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        void Loader_AssimpExceptionOccurred(object? sender, Exception e)
        {
            LogHelper.LogErrorThreadSave(logger, e.Message, e);
            EventManager.Instance.LogError(e);
        }

        void Clear3dViewer()
        {
            try
            {
                IsSceneLoaded = false;
                if (scene is not null)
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
