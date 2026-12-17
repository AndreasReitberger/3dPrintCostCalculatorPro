using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using MahApps.Metro.Controls;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.ViewModels.Dialogs;
using PrintCostCalculator3d.Views.Dialogs;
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
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels.Printing3d
{
    public partial class MaterialViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        #region MaterialViews

        [ObservableProperty]
        public partial ICollectionView? MaterialViews { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(EditSelectedMaterialCommand))]
        public partial MaterialViewInfo? SelectedMaterialView { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(DeleteSelectedMaterialsCommand))]
        public partial IList SelectedMaterialsView { get; set; } = new ArrayList();

        #endregion

        #endregion

        #region Settings

        [ObservableProperty]
        public partial bool ListViewItemTemplate { get; set; } = true;

        partial void OnListViewItemTemplateChanged(bool value)
        {
            if (!IsLoading)
            {
                DatabaseHandler.Instance.SetSettings(ApplicationSettingsKey.Calculation_ListViewItemTemplate, value);
            }
        }
        #endregion

        #region Search

        [ObservableProperty]
        public partial string SearchMaterial { get; set; } = string.Empty;

        partial void OnSearchMaterialChanged(string value)
        {
            MaterialViews?.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(MaterialViews);
            IEqualityComparer<string> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                if (o is not MaterialViewInfo p) return false;
                string[] patterns = value.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                if (patterns.Length == 1 || patterns.Length == 0)
                    return p.Name.ToLower().Contains(value.ToLower()) || p.Material.SKU.ToLower().Contains(value.ToLower());
                else
                {
                    return patterns.Any(p.Name.ToLower().Contains) || patterns.Any(p.Material.SKU.ToLower().Contains);
                }
            };
        }

        #endregion

        #region Constructor, LoadSettings
        public MaterialViewModel(IDialogCoordinator dialog)
        {
            _dialogCoordinator = dialog;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region ICommand & Actions

        #region Database

        //public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettings());
        [RelayCommand]
        async Task LoadDatabaseSettings()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                List<Task> tasks =
                [
                    LoadMaterialsView(),
                ];
                await Task.WhenAll(tasks);
                await Task.Run(async () =>
                {
                    Dictionary<ApplicationSettingsKey, object> settings = await DatabaseHandler.Instance.GetSettingsDictionaryAsync(
                    [
                        ApplicationSettingsKey.Calculation_ListViewItemTemplate,
                    ]);
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        try
                        {
                            IsLoading = true;

                            ListViewItemTemplate = DatabaseHandler.GetSettingsObject<bool>(settings, ApplicationSettingsKey.Calculation_ListViewItemTemplate, true);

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

        //new public ICommand LoadMaterialsCommand => new RelayCommand(async (p) => await LoadMaterialsView());
        [RelayCommand]
        async Task LoadMaterialsView()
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
                        Materials = new ObservableCollection<Material3d>(materials) ?? [];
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
        //public ICommand AddNewMaterialCommand => new RelayCommand(async (p) => await AddNewMaterial());
        [RelayCommand]
        async Task AddNewMaterial()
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
                    await Task.Run(async () => await LoadMaterialsView());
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

        //public ICommand AddNewMaterialChildWindowCommand => new RelayCommand(async (p) => await AddNewMaterialChildWindow());
        [RelayCommand]
        async Task AddNewMaterialChildWindow()
        {
            try
            {
                ChildWindow _childWindow = new()
                {
                    Title = Strings.NewMaterial,
                    AllowMove = true,
                    ShowTitleBarCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                NewMaterialDialogViewModel newMaterialViewModel = new(async instance =>
                {
                    _childWindow.Close();
                    Material3d material = InstanceConverter.GetMaterialFromInstance(instance);

                    await DatabaseHandler.Instance.SetMaterialWithChildrenAsync(material);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, material?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadMaterialsView());
                }, instance =>
                {
                    _childWindow.Close();
                },
                    _dialogCoordinator
                );
                _childWindow.Content = new NewMaterialDialog()
                {
                    DataContext = newMaterialViewModel
                };
                await ChildWindowManager.ShowChildWindowAsync((MetroWindow)Application.Current.MainWindow, _childWindow);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DeleteMaterialCommand => new RelayCommand(async (p) => await DeleteMaterialAction(p));
        [RelayCommand]
        async Task DeleteMaterial(object parameter)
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
                        await Task.Run(LoadMaterialsView);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DuplicateMaterialCommand => new RelayCommand(async (p) => await DuplicateMaterialAction(p));
        [RelayCommand]
        async Task DuplicateMaterial(object parameter)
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
                    await Task.Run(LoadMaterialsView);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand EditMaterialCommand => new RelayCommand(async (p) => await EditMaterialAction(p));
        [RelayCommand]
        async Task EditMaterial(object parameter)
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
                    await Task.Run(async () => await LoadMaterialsView());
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

        //public ICommand ReorderMaterialCommand => new RelayCommand(async (p) => await ReorderMaterialAction(p));
        [RelayCommand]
        async Task ReorderMaterial(object parameter)
        {
            try
            {
                string? uri = parameter as string;
                await ConfirmExternalUriHelper.OpenExternalUriAsync(uri, this, _dialogCoordinator);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DeleteSelectedMaterialsCommand => new RelayCommand(async (p) => await DeleteSelectedMaterials(), p => DeleteSelectedMaterialsCommand_CanExecute());
        bool DeleteSelectedMaterialsCommand_CanExecute() => SelectedMaterialsView is not null;
        [RelayCommand(CanExecute = nameof(DeleteSelectedMaterialsCommand_CanExecute))]
        async Task DeleteSelectedMaterials()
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
                    await Task.Run(LoadMaterialsView);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand EditSelectedMaterialCommand => new RelayCommand(async (p) => await EditSelectedMaterial(), p => EditSelectedMaterialCommand_CanExecute());
        bool EditSelectedMaterialCommand_CanExecute() => SelectedMaterialView is not null && SelectedMaterialsView?.Count == 1;
        [RelayCommand(CanExecute = nameof(EditSelectedMaterialCommand_CanExecute))]
        async Task EditSelectedMaterial()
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
                    await Task.Run(async () => await LoadMaterialsView());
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
                await LoadDatabaseSettings();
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
