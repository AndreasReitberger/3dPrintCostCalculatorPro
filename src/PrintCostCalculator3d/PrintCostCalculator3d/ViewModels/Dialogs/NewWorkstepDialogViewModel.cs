using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Views.Dialogs;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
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
        bool isEdit;

        [ObservableProperty]
        Guid id = Guid.NewGuid();

        [ObservableProperty]
        string name = string.Empty;

        [ObservableProperty]
        CalculationType calculationType = CalculationType.PerPiece;

        [ObservableProperty]
        WorkstepType type = WorkstepType.Post;

        [ObservableProperty]
        WorkstepCategory? category;

        [ObservableProperty]
        double amount = 0;

        [ObservableProperty]
        TimeSpan duration = TimeSpan.Zero;
        #endregion

        #region EnumCollections

        #region WorkstepTypes
        [ObservableProperty]
        ObservableCollection<WorkstepType> workstepTypes = new(
            Enum.GetValues(typeof(WorkstepType)).Cast<WorkstepType>().ToList()
            );

        #endregion

        #region CalculationTypes
        [ObservableProperty]
        ObservableCollection<CalculationType> calculationTypes = new(
            Enum.GetValues(typeof(CalculationType)).Cast<CalculationType>().ToList()
            );

        #endregion

        #endregion

        #region Settings
        [ObservableProperty]
        ObservableCollection<WorkstepCategory> categories = [];
        #endregion

        #region Constructor, LoadSettings
        public NewWorkstepDialogViewModel(
            Action<NewWorkstepDialogViewModel> saveCommand,
            Action<NewWorkstepDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            Workstep? workstep = null
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsEdit = workstep is not null;
            try
            {
                LoadItem(workstep ?? new Workstep());
                Task.Run(async () => await OnDialogVisibleAsync());
                LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventViewInitFormated, this.GetType().Name));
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
        public ICommand LoadDatabaseSettingsCommand => new RelayCommand(async (p) => await LoadDatabaseSettingsAction());
        async Task LoadDatabaseSettingsAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                List<Task> tasks = new()
                {
                    LoadWorkstepCategoriesAction(),
                };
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

        public ICommand LoadWorkstepCategoriessCommand => new RelayCommand(async (p) => await LoadWorkstepCategoriesAction());
        async Task LoadWorkstepCategoriesAction()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                await Task.Run(async () =>
                {
                    List<WorkstepCategory> categories = await DatabaseHandler.Instance.GetWorkstepCategoriesWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Categories = new ObservableCollection<WorkstepCategory>(categories) ?? new();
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

        public ICommand NewCategoryCommand => new RelayCommand(async (p) => await NewCategoryAction());
        async Task NewCategoryAction()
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
                    await Task.Run(async () => await LoadWorkstepCategoriesAction());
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
                await LoadDatabaseSettingsAction();
                await DispatchManager.UpdateUIThreadSaveAsync(() =>
                {
                    OnPropertyChanged(nameof(IsLicenseValid));
                });
            });
        }
        #endregion
    }
}
