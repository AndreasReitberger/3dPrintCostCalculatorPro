using AndreasReitberger.Print3d.Enums;
using AndreasReitberger.Print3d.SQLite;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using MahApps.Metro.SimpleChildWindow;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.ViewModels.Dialogs;
using PrintCostCalculator3d.Views.Dialogs;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Window;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels.Printing3d
{
    public class MaterialViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        #region MaterialViews
        public ICollectionView MaterialViews
        {
            get => _MaterialViews;
            set
            {
                if (_MaterialViews != value)
                {
                    _MaterialViews = value;
                    OnPropertyChanged(nameof(MaterialViews));
                }
            }
        }
        ICollectionView _MaterialViews;

        MaterialViewInfo _selectedMaterialView;
        public MaterialViewInfo SelectedMaterialView
        {
            get => _selectedMaterialView;
            set
            {
                if (_selectedMaterialView != value)
                {
                    _selectedMaterialView = value;
                    OnPropertyChanged(nameof(SelectedMaterialView));
                }
            }
        }

        IList _selectedMaterialsView = new ArrayList();
        public IList SelectedMaterialsView
        {
            get => _selectedMaterialsView;
            set
            {
                if (_selectedMaterialsView != value)
                {
                    _selectedMaterialsView = value;
                    OnPropertyChanged(nameof(SelectedMaterialsView));
                }
            }
        }

        #endregion

        ObservableCollection<Material3d> _material = new();
        public ObservableCollection<Material3d> Materials
        {
            get => _material;
            set
            {
                if (_material == value)
                {
                    return;
                }
                _material = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Settings
        bool _listViewItemTemplate = true;
        public bool ListViewItemTemplate
        {
            get => _listViewItemTemplate;
            set
            {
                if (_listViewItemTemplate == value) return;
                if (!IsLoading)
                {
                    DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ListViewItemTemplate, value);
                }
                _listViewItemTemplate = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Search
        string _searchMaterial = string.Empty;
        public string SearchMaterial
        {
            get => _searchMaterial;
            set
            {
                if (_searchMaterial != value)
                {
                    _searchMaterial = value;

                    MaterialViews.Refresh();

                    ICollectionView view = CollectionViewSource.GetDefaultView(MaterialViews);
                    IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
                    view.Filter = o =>
                    {
                        MaterialViewInfo m = o as MaterialViewInfo;
                        string[] patterns = _searchMaterial.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                        if (patterns.Length == 1 || patterns.Length == 0)
                            return m.Name.ToLower().Contains(_searchMaterial.ToLower()) || m.Material.SKU.ToLower().Contains(_searchMaterial.ToLower());
                        else
                        {
                            return patterns.Any(m.Name.ToLower().Contains) || patterns.Any(m.Material.SKU.ToLower().Contains);
                        }
                    };

                    OnPropertyChanged(nameof(SearchMaterial));
                }
            }
        }
        #endregion

        #region Constructor, LoadSettings
        public MaterialViewModel(IDialogCoordinator dialog)
        {
            _dialogCoordinator = dialog;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, this.GetType().Name));
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region ICommand & Actions

        #region Database

        public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        async Task LoadDatabaseSettingsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                List<Task> tasks = new()
                {
                    LoadMaterialsAction(),
                };
                await Task.WhenAll(tasks);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(new()
                    {
                        ApplicationSettingsKey.Calculation_ListViewItemTemplate,
                    });
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            ListViewItemTemplate = DatabaseHandler.Instance.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ListViewItemTemplate, true);

                            IsLoading = false;
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(MaterialViewModel));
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

        public ICommand LoadMaterialsCommand => new RelayCommand(async (p) => await LoadMaterialsAction());
        async Task LoadMaterialsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingMaterials)
                    return;
                await Task.Run(async () =>
                {
                    IsLoadingMaterials = true;
                    List<Material3d> materials = await DatabaseHandler.Instance.GetMaterialsWithChildrenAsync();
                    //var addresses = await DatabaseHandler.Instance.GetAddressesAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Materials = new ObservableCollection<Material3d>(materials) ?? new();
                        CreateViewInfos();
                    });
                    IsLoadingMaterials = false;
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

        #region Dialogs
        public ICommand AddNewMaterialCommand => new RelayCommand(async (p) => await AddNewMaterialAction());
        async Task AddNewMaterialAction()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewMaterial };
                NewMaterialDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Material3d material = InstanceConverter.GetMaterialFromInstance(instance);

                    await DatabaseHandler.Instance.SetMaterialWithChildrenAsync(material);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, material?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadMaterialsAction());
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    _dialogCoordinator
                );
                _dialog.Content = new NewMaterialDialog()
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

        public ICommand AddNewMaterialChildWindowCommand => new RelayCommand(async (p) => await AddNewMaterialChildWindowAction());
        async Task AddNewMaterialChildWindowAction()
        {
            try
            {
                ChildWindow _childWindow = new()
                {
                    Title = Strings.NewMaterial,
                    AllowMove = true,
                    ShowCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                NewMaterialDialogViewModel newMaterialViewModel = new(async instance =>
                {
                    _ = _childWindow.Close();
                    Material3d material = InstanceConverter.GetMaterialFromInstance(instance);

                    await DatabaseHandler.Instance.SetMaterialWithChildrenAsync(material);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, material?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadMaterialsAction());
                }, instance =>
                {
                    _ = _childWindow.Close();
                },
                    _dialogCoordinator
                );
                _childWindow.Content = new NewMaterialDialog()
                {
                    DataContext = newMaterialViewModel
                };
                await ChildWindowManager.ShowChildWindowAsync(Application.Current.MainWindow, _childWindow);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand DeleteMaterialCommand => new RelayCommand(async (p) => await DeleteMaterialAction(p));
        async Task DeleteMaterialAction(object parameter)
        {
            try
            {
                if (parameter is Material3d material)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteMaterialHeadline, Strings.DialogDeleteMaterialContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        //_ = Materials.Remove(material);
                        await DatabaseHandler.Instance.DeleteMaterialAsync(material);
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, material.Name));

                        // Refresh list
                        await Task.Run(async () => await LoadMaterialsAction());
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand DuplicateMaterialCommand => new RelayCommand(async (p) => await DuplicateMaterialAction(p));
        async Task DuplicateMaterialAction(object parameter)
        {
            try
            {
                if (parameter is Material3d material)
                {
                    IEnumerable<Material3d> duplicates = Materials.Where(mat => mat.Name.StartsWith(material.Name.Split('_')[0]));

                    Material3d newMaterial = (Material3d)material.Clone();
                    newMaterial.Id = Guid.NewGuid();
                    newMaterial.Name = string.Format("{0}_{1}", newMaterial.Name.Split('_')[0], duplicates.Count());

                    await DatabaseHandler.Instance.SetMaterialWithChildrenAsync(newMaterial);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, newMaterial.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadMaterialsAction());
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand EditMaterialCommand => new RelayCommand(async (p) => await EditMaterialAction(p));
        async Task EditMaterialAction(object parameter)
        {
            try
            {
                if (parameter is not Material3d selectedMaterial)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.EditMaterial };
                NewMaterialDialogViewModel newMaterialViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Material3d material = InstanceConverter.GetMaterialFromInstance(instance);

                    await DatabaseHandler.Instance.SetMaterialWithChildrenAsync(material);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, selectedMaterial?.Name, material?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadMaterialsAction());
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    _dialogCoordinator,
                    selectedMaterial
                );
                _dialog.Content = new NewMaterialDialog()
                {
                    DataContext = newMaterialViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
                //await _dialog.WaitForLoadAsync();
                //newMaterialViewModel.OnInitialized();
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand ReorderMaterialCommand => new RelayCommand(async (p) => await ReorderMaterialAction(p));
        async Task ReorderMaterialAction(object parameter)
        {
            try
            {
                string uri = parameter as string;
                await ConfirmExternalUriHelper.OpenExternalUriAsync(uri, this, _dialogCoordinator);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand DeleteSelectedMaterialsCommand => new RelayCommand(async (p) => await DeleteSelectedMaterialsAction(), p => DeleteSelectedMaterialsCommand_CanExecute());
        bool DeleteSelectedMaterialsCommand_CanExecute() => SelectedMaterialsView != null;
        async Task DeleteSelectedMaterialsAction()
        {
            try
            {
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                       Strings.DialogDeleteSelectedMaterialsHeadline, Strings.DialogDeleteSelectedMaterialsContent,
                       MessageDialogStyle.AffirmativeAndNegative
                       );
                if (res == MessageDialogResult.Affirmative)
                {

                    IList collection = new ArrayList(SelectedMaterialsView);
                    for (int i = 0; i < collection.Count; i++)
                    {
                        if (collection[i] is not MaterialViewInfo obj)
                        {
                            continue;
                        }
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, obj.Name));
                        //_ = Materials.Remove(obj.Material);
                        await DatabaseHandler.Instance.DeleteMaterialAsync(obj.Material);
                    }
                    // Refresh list
                    await Task.Run(async () => await LoadMaterialsAction());
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand EditSelectedMaterialCommand => new RelayCommand(async (p) => await EditSelectedMaterialAction(), p => EditSelectedMaterialCommand_CanExecute());
        bool EditSelectedMaterialCommand_CanExecute() => SelectedMaterialView != null && SelectedMaterialsView?.Count == 1;
        async Task EditSelectedMaterialAction()
        {
            try
            {
                Material3d selectedMaterial = SelectedMaterialView.Material;
                CustomDialog _dialog = new() { Title = Strings.EditMaterial };
                NewMaterialDialogViewModel newMaterialViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Material3d material = InstanceConverter.GetMaterialFromInstance(instance);

                    await DatabaseHandler.Instance.SetMaterialWithChildrenAsync(material);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, selectedMaterial?.Name, material?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadMaterialsAction());
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                    _dialogCoordinator,
                    selectedMaterial
                );
                _dialog.Content = new NewMaterialDialog()
                {
                    DataContext = newMaterialViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
                //await _dialog.WaitForLoadAsync();
                //newMaterialViewModel.OnInitialized();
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

        void CreateViewInfos()
        {
            try
            {
                DispatchManager.UpdateUIThreadSave(() =>
                {
                    Canvas c = new();
                    _ = c.Children.Add(new PackIconModern { Kind = PackIconModernKind.Box });
                    MaterialViews = new CollectionViewSource
                    {
                        Source = Materials.Select(p => new MaterialViewInfo()
                        {
                            Name = p.Name,
                            Material = p,
                            Icon = c,
                            Group = (Material3dTypes)Enum.Parse(typeof(Material3dTypes), p.MaterialFamily.ToString()),
                        }).ToList()
                    }.View;
                    MaterialViews.SortDescriptions.Add(new SortDescription(nameof(MaterialViewInfo.Group), ListSortDirection.Ascending));
                    MaterialViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(MaterialViewInfo.Group)));
                });
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public async Task OnViewVisibleAsync()
        {
            await Task.Run(async () =>
            {
                //await LoadPrintersAction();
                await LoadDatabaseSettingsAction();
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    OnPropertyChanged(nameof(IsLicenseValid));
                });
            });
        }

        public void OnViewVisible()
        {
            CreateViewInfos();
            OnPropertyChanged(nameof(IsLicenseValid));
        }

        public void OnViewHide()
        {

        }
        #endregion
    }
}
