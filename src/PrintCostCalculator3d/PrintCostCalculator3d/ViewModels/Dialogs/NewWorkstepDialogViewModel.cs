using AndreasReitberger.Print3d.Enums;
using AndreasReitberger.Print3d.SQLite;
using AndreasReitberger.Print3d.SQLite.WorkstepAdditions;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Dispatch;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using PrintCostCalculator3d.Views.Dialogs;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;


namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public class NewWorkstepDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties
        bool _isEdit;
        public bool IsEdit
        {
            get => _isEdit;
            set
            {
                if (value == _isEdit)
                    return;

                _isEdit = value;
                OnPropertyChanged();
            }
        }

        Guid _id = Guid.NewGuid();
        public Guid Id
        {
            get => _id;
            set
            {
                if (_id == value) return;
                _id = value;
                OnPropertyChanged();
            }
        }

        string _name = string.Empty;
        public string Name
        {
            get => _name;
            set
            {
                if (_name == value) return;
                _name = value;
                OnPropertyChanged();
            }
        }

        CalculationType _calcType = CalculationType.PerPiece;
        public CalculationType CalculationType
        {
            get => _calcType;
            set
            {
                if (_calcType == value) return;
                _calcType = value;
                OnPropertyChanged();
            }
        }

        WorkstepType _type = WorkstepType.Post;
        public WorkstepType Type
        {
            get => _type;
            set
            {
                if (_type == value) return;
                _type = value;
                OnPropertyChanged();
            }
        }

        WorkstepCategory _category;
        public WorkstepCategory Category
        {
            get => _category;
            set
            {
                if (_category == value) return;
                _category = value;
                OnPropertyChanged();
            }
        }

        double _amount = 0;
        public double Amount
        {
            get => _amount;
            set
            {
                if (_amount == value) return;
                _amount = value;
                OnPropertyChanged();
            }
        }

        TimeSpan _duration = TimeSpan.Zero;
        public TimeSpan Duration
        {
            get => _duration;
            set
            {
                if (_duration == value) return;
                _duration = value;
                OnPropertyChanged();

            }
        }
        #endregion

        #region EnumCollections

        #region WorkstepTypes
        ObservableCollection<WorkstepType> _workstepTypes = new(
            Enum.GetValues(typeof(WorkstepType)).Cast<WorkstepType>().ToList()
            );
        public ObservableCollection<WorkstepType> WorkstepTypes
        {
            get => _workstepTypes;
            set
            {
                if (_workstepTypes == value) return;
                _workstepTypes = value;
                OnPropertyChanged();
            }
        }

        #endregion

        #region CalculationTypes
        ObservableCollection<CalculationType> _calculationTypes = new(
            Enum.GetValues(typeof(CalculationType)).Cast<CalculationType>().ToList()
            );
        public ObservableCollection<CalculationType> CalculationTypes
        {
            get => _calculationTypes;
            set
            {
                if (_calculationTypes == value) return;

                _calculationTypes = value;
                OnPropertyChanged();

            }
        }

        #endregion

        #endregion

        #region Settings
        ObservableCollection<WorkstepCategory> _categories = new();
        public ObservableCollection<WorkstepCategory> Categories
        {
            get => _categories;
            set
            {
                if (_categories == value) return;
                _categories = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #region Constructor, LoadSettings
        public NewWorkstepDialogViewModel(
            Action<NewWorkstepDialogViewModel> saveCommand,
            Action<NewWorkstepDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator,
            Workstep workstep = null
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));
            _dialogCoordinator = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsEdit = workstep != null;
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
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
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
            if (workstep != null && workstep.Id != Guid.Empty)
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
