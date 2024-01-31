using AndreasReitberger.Models;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public class BulkFileInfoInputDialogViewModel : ViewModelBase
    {
        #region Variables
        //readonly IDialogCoordinator _dialogCoordinator;
        readonly SharedCalculatorInstance SharedCalculatorInstance = SharedCalculatorInstance.Instance;
        #endregion

        #region Properties

        #region Files

        File3d file;
        public File3d File
        {
            get => file;
            set
            {
                if (file == value) return;
                file = value;
                OnPropertyChanged();
            }
        }

        ObservableCollection<File3d> files = new();
        public ObservableCollection<File3d> Files
        {
            get => files;
            set
            {
                if (files == value)
                {
                    return;
                }
                files = value;
                OnPropertyChanged();
            }
        }

        IList _selectedFiles = new ArrayList();
        public IList SelectedFiles
        {
            get => _selectedFiles;
            set
            {
                if (Equals(value, _selectedFiles))
                {
                    return;
                }
                _selectedFiles = value;
                OnPropertyChanged();
            }
        }
        #endregion

        #endregion

        #region Constructor, LoadSettings
        public BulkFileInfoInputDialogViewModel(
            Action<BulkFileInfoInputDialogViewModel> saveCommand,
            Action<BulkFileInfoInputDialogViewModel> cancelHandler
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsLoading = true;
            LoadSettings();
            IsLoading = false;
        }


        public BulkFileInfoInputDialogViewModel(
            Action<BulkFileInfoInputDialogViewModel> saveCommand,
            Action<BulkFileInfoInputDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator
            )
        {
            SaveCommand = new RelayCommand(p => saveCommand(this));
            CancelCommand = new RelayCommand(p => cancelHandler(this));

            _ = dialogCoordinator;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            IsLoading = true;
            LoadSettings();
            IsLoading = false;
        }

        void LoadSettings()
        {

        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }

        #endregion

        #region Commands & Actions
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }

        public ICommand OpenCsvFileCommand => new RelayCommand(p => OpenCsvFileAction());

        void OpenCsvFileAction()
        {
            try
            {
                string filePath = FileManager.BrowseFile(StaticStrings.FilterCsvFile);
                List<File3d> files = FileHelper.CsvToFiles(filePath);
                files?.ForEach(file => Files?.Add(file));
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }
        #endregion
    }
}
