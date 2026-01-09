using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using MahApps.Metro.SimpleChildWindow;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Settings;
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
using System.Windows.Media;
using EventManager = PrintCostCalculator3d.Models.EventLogger.EventManager;

namespace PrintCostCalculator3d.ViewModels.Printing3d
{
    public partial class WorkstepViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        #region WorkstepViews

        [ObservableProperty]
        public partial ICollectionView? WorkstepViews { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(EditSelectedWorkstepCommand))]
        public partial WorkstepViewInfo? SelectedWorkstepView { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(DeleteSelectedWorkstepsCommand))]
        public partial IList SelectedWorkstepsView { get; set; } = new ArrayList();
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

        #endregion

        #region Search

        [ObservableProperty]
        public partial string SearchWorksteps { get; set; } = string.Empty;

        partial void OnSearchWorkstepsChanged(string value)
        {
            WorkstepViews?.Refresh();

            ICollectionView view = CollectionViewSource.GetDefaultView(WorkstepViews);
            IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
            view.Filter = o =>
            {
                if (o is not WorkstepViewInfo p) return false;
                string[] patterns = value.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                if (patterns.Length == 1 || patterns.Length == 0)
                    return p.Name.ToLower().Contains(value.ToLower());
                else
                {
                    return patterns.Any(p.Name.ToLower().Contains) || patterns.Any(p.Workstep.Category.Name.ToLower().Contains);
                }
            };
        }

        #endregion 

        #region Constructor, LoadSettings
        public WorkstepViewModel(IDialogCoordinator dialog)
        {
            _dialogCoordinator = dialog;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
        }

        void Worksteps_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            CreateViewInfos();
            SettingsManager.Save();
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
                    LoadWorkstepsView(),
                ];
                await Task.WhenAll(tasks);

                /* */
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
                            LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(WorkstepViewModel));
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

        //new public ICommand LoadWorkstepsCommand => new RelayCommand(async (p) => await LoadWorkstepsView());
        [RelayCommand]
        async Task LoadWorkstepsView()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingWorksteps)
                    return;
                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoadingWorksteps = true);
                    List<Workstep> worksteps = await DatabaseHandler.Instance.GetWorkstepsWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Worksteps = new ObservableCollection<Workstep>(worksteps) ?? [];
                        CreateViewInfos();
                        IsLoadingWorksteps = false;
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

        #region Pro Version
        //public ICommand GoProCommand => new RelayCommand(async (p) => await GoPro());
        [RelayCommand]
        Task GoPro() => ConfirmExternalUriHelper.OpenExternalUriAsync(GlobalStaticConfiguration.GoProUri, this, _dialogCoordinator, title: Strings.DialogGoProHeadline, content: Strings.DialogGoProContent);

        #endregion

        #region Dialogs
        //public ICommand AddNewWorkstepCommand => new RelayCommand(async (p) => await AddNewWorkstep());
        [RelayCommand]
        async Task AddNewWorkstep()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.AddWorkstep };
                NewWorkstepDialogViewModel newWorkstepViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Workstep workstep = InstanceConverter.GetWorkstepFromInstance(instance);

                    await DatabaseHandler.Instance.SetWorkstepWithChildrenAsync(workstep);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, workstep?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadWorkstepsView());
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator
                );

                _dialog.Content = new NewWorkstepDialog()
                {
                    DataContext = newWorkstepViewModel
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

        //public ICommand AddNewWorkstepChildWindowCommand => new RelayCommand(async (p) => await AddNewWorkstepChildWindow());
        [RelayCommand]
        async Task AddNewWorkstepChildWindow()
        {
            try
            {
                ChildWindow _childWindow = new()
                {
                    Title = Strings.AddWorkstep,
                    AllowMove = true,
                    ShowCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                NewWorkstepDialogViewModel newWorkstepViewModel = new(async instance =>
                {
                    _ = _childWindow.Close();
                    Workstep workstep = InstanceConverter.GetWorkstepFromInstance(instance);

                    await DatabaseHandler.Instance.SetWorkstepWithChildrenAsync(workstep);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, workstep?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadWorkstepsView());
                }, instance =>
                {
                    _ = _childWindow.Close();
                },
                    _dialogCoordinator
                );

                _childWindow.Content = new NewWorkstepDialog()
                {
                    DataContext = newWorkstepViewModel
                };
                await ChildWindowManager.ShowChildWindowAsync(Application.Current.MainWindow, _childWindow);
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

        //public ICommand DeleteWorkstepCommand => new RelayCommand(async (p) => await DeleteWorkstepAction(p));
        [RelayCommand]
        async Task DeleteWorkstep(object parameter)
        {
            try
            {
                if (parameter is Workstep workstep)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteWorkstepHeadline, Strings.DialogDeleteWorkstepContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, workstep.Name));
                        await DatabaseHandler.Instance.DeleteWorkstepAsync(workstep);

                        // Refresh list
                        await Task.Run(LoadWorkstepsView);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DeleteSelectedWorkstepsCommand => new RelayCommand(async (p) => await DeleteSelectedWorksteps(), p => DeleteSelectedWorkstepsCommand_CanExecute());
        bool DeleteSelectedWorkstepsCommand_CanExecute() => SelectedWorkstepsView is not null;
        [RelayCommand(CanExecute = nameof(DeleteSelectedWorkstepsCommand_CanExecute))]
        async Task DeleteSelectedWorksteps()
        {
            try
            {
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                       Strings.DialogDeleteSelectedWorkstepsHeadline, Strings.DialogDeleteSelectedWorkstepsContent,
                       MessageDialogStyle.AffirmativeAndNegative
                       );
                if (res == MessageDialogResult.Affirmative)
                {
                    IList collection = new ArrayList(SelectedWorkstepsView);
                    for (int i = 0; i < collection.Count; i++)
                    {
                        if (collection[i] is not WorkstepViewInfo obj)
                        {
                            continue;
                        }
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, obj.Name));
                        await DatabaseHandler.Instance.DeleteWorkstepAsync(obj.Workstep);
                    }
                    // Refresh list
                    await Task.Run(LoadWorkstepsView);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand EditSelectedWorkstepCommand => new RelayCommand(async (p) => await EditSelectedWorkstep(), p => EditSelectedWorkstepCommand_CanExecute());
        bool EditSelectedWorkstepCommand_CanExecute() => SelectedWorkstepView is not null && SelectedWorkstepsView?.Count == 1;
        [RelayCommand(CanExecute = nameof(EditSelectedWorkstepCommand_CanExecute))]
        async Task EditSelectedWorkstep()
        {
            try
            {
                Workstep selectedWorkstep = SelectedWorkstepView.Workstep;
                CustomDialog _dialog = new() { Title = Strings.EditWorkstep };
                NewWorkstepDialogViewModel newWorkstepViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Workstep workstep = InstanceConverter.GetWorkstepFromInstance(instance);

                    await DatabaseHandler.Instance.SetWorkstepWithChildrenAsync(workstep);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, selectedWorkstep?.Name, workstep?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadWorkstepsView());
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                selectedWorkstep
                );
                _dialog.Content = new NewWorkstepDialog()
                {
                    DataContext = newWorkstepViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand EditWorkstepCommand => new RelayCommand(async (p) => await EditWorkstepAction(p));
        [RelayCommand]
        async Task EditWorkstep(object parameter)
        {
            try
            {
                if (parameter is not Workstep selectedWorkstep)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.EditWorkstep };
                NewWorkstepDialogViewModel newWorkstepViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Workstep workstep = InstanceConverter.GetWorkstepFromInstance(instance);

                    await DatabaseHandler.Instance.SetWorkstepWithChildrenAsync(workstep);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, selectedWorkstep?.Name, workstep?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadWorkstepsView());
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                selectedWorkstep
                );
                _dialog.Content = new NewWorkstepDialog()
                {
                    DataContext = newWorkstepViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion

        //public ICommand DuplicateWorkstepCommand => new RelayCommand(async (p) => await DuplicateWorkstepAction(p));
        [RelayCommand]
        async Task DuplicateWorkstep(object parameter)
        {
            try
            {
                if (parameter is Workstep workstep)
                {
                    IEnumerable<Workstep> duplicates = Worksteps.Where(ws => ws.Name.StartsWith(workstep.Name.Split('_')[0]));

                    Workstep newWorkstep = (Workstep)workstep.Clone();
                    newWorkstep.Id = Guid.NewGuid();
                    newWorkstep.Name = string.Format("{0}_{1}", newWorkstep.Name.Split('_')[0], duplicates.Count());
                    await DatabaseHandler.Instance.SetWorkstepWithChildrenAsync(newWorkstep);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, newWorkstep.Name));
                    await Task.Run(LoadWorkstepsView);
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

        void CreateViewInfos()
        {
            DispatchManager.UpdateUIThreadSave(() =>
            {
                Canvas c = new();
                _ = c.Children.Add(new PackIconModern { Kind = PackIconModernKind.Clock });
                WorkstepViews = new CollectionViewSource
                {
                    Source = Worksteps.Select(p => new WorkstepViewInfo()
                    {
                        Name = p.Name,
                        Workstep = p,
                        Icon = c,
                        Group = (WorkstepType)Enum.Parse(typeof(WorkstepType), p.Type.ToString()),
                    }).ToList()
                }.View;
                WorkstepViews.SortDescriptions.Add(new SortDescription(nameof(WorkstepViewInfo.Group), ListSortDirection.Ascending));
                WorkstepViews.GroupDescriptions.Add(new PropertyGroupDescription(nameof(WorkstepViewInfo.Group)));
            });
        }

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
        #endregion
    }
}
