using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;


namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class NewWorkstepDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        [ObservableProperty]
        public partial bool IsEdit { get; set; }

        [ObservableProperty]
        public partial Guid Id { get; set; } = Guid.NewGuid();

        [ObservableProperty]
        public partial string Name { get; set; } = string.Empty;

        [ObservableProperty]
        public partial CalculationType CalculationType { get; set; } = CalculationType.PerPiece;

        [ObservableProperty]
        public partial WorkstepType Type { get; set; } = WorkstepType.Post;

        [ObservableProperty]
        public partial WorkstepCategory? Category { get; set; }

        [ObservableProperty]
        public partial double Amount { get; set; } = 0;

        [ObservableProperty]
        public partial TimeSpan Duration { get; set; } = TimeSpan.Zero;
        #endregion

        #region Settings
        [ObservableProperty]
        public partial ObservableCollection<WorkstepCategory> Categories { get; set; } = [];
        #endregion

        #region Constructor, LoadSettings
        public NewWorkstepDialogViewModel(
            Action<NewWorkstepDialogViewModel> saveCommand,
            Action<NewWorkstepDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            Workstep? workstep = null
            )
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsEdit = workstep is not null;
            try
            {
                LoadItem(workstep ?? new Workstep());
                Task.Run(OnDialogVisibleAsync);
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, GetType().Name));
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
        #endregion

        #region ICommands & Actions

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
                    LoadWorkstepCategories(),
                ];
                await Task.WhenAll(tasks);
                LogHelper.LogInfoFormatThreadSave(logger, Strings.EventPageRefreshedFormated, nameof(NewWorkstepDialogViewModel));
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

        //public ICommand LoadWorkstepCategoriessCommand => new RelayCommand(async (p) => await LoadWorkstepCategories());
        [RelayCommand]
        async Task LoadWorkstepCategories()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    List<WorkstepCategory> categories = await DatabaseHandler.Instance.GetWorkstepCategoriesWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Categories = new ObservableCollection<WorkstepCategory>(categories) ?? [];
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

        //public ICommand NewCategoryCommand => new RelayCommand(async (p) => await NewCategory());
        [RelayCommand]
        async Task NewCategory()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.NewCategory };
                NewWorkstepCategoryDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);

                    WorkstepCategory category = new() { Name = instance.Name };
                    await DatabaseHandler.Instance.SetWorkstepCategoryWithChildrenAsync(category);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, category?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadWorkstepCategories());
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                });
                _dialog.Content = new NewWorkstepCategoryDialog()
                {
                    DataContext = newViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion

        #region Methods
        void LoadItem(Workstep workstep)
        {
            // Load Id if material is not null
            if (workstep is not null && workstep.Id != Guid.Empty)
                Id = workstep.Id;

            Name = workstep.Name;
            Amount = workstep.Price;
            CalculationType = workstep.CalculationType;
            Type = workstep.Type;
            Category = workstep.Category;
        }
        #endregion

        #region LifeCycle
        async Task OnDialogVisibleAsync()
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
        #endregion
    }
}
