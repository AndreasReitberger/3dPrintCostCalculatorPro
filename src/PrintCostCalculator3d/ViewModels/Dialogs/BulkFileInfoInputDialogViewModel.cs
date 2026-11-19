using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections;
using System.Collections.Generic;
using System.Windows.Input;
//using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class BulkFileInfoInputDialogViewModel : ViewModelBase
    {
        #region Variables
        readonly SharedCalculatorInstance SharedCalculatorInstance = SharedCalculatorInstance.Instance;
        #endregion

        #region Properties

        #region Files

        [ObservableProperty]
        public partial File3d? File { get; set; }

        [ObservableProperty]
        public partial IList SelectedFiles { get; set; } = new ArrayList();

        #endregion

        #endregion

        #region Constructor, LoadSettings
        public BulkFileInfoInputDialogViewModel(
            Action<BulkFileInfoInputDialogViewModel> saveCommand,
            Action<BulkFileInfoInputDialogViewModel> cancelHandler
            )
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
        }


        public BulkFileInfoInputDialogViewModel(
            Action<BulkFileInfoInputDialogViewModel> saveCommand,
            Action<BulkFileInfoInputDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator
            )
        {
            SaveCommand = new RelayCommand(() => saveCommand(this));
            CancelCommand = new RelayCommand(() => cancelHandler(this));

            _ = dialogCoordinator;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif
        }

        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }

        #endregion

        #region Commands & Actions
        public RelayCommand SaveCommand { get; }

        public RelayCommand CancelCommand { get; }

        //public ICommand OpenCsvFileCommand => new RelayCommand(p => OpenCsvFile());
        [RelayCommand]
        void OpenCsvFile()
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
