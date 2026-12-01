using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Enums;
using PrintCostCalculator3d.Models.Database;
using PrintCostCalculator3d.Models.Files;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    public partial class SettingsDatabaseViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        [ObservableProperty]
        public partial string DatabasePathData { get; set; } = "";

        partial void OnDatabasePathDataChanged(string value)
        {
            if (!IsLoading)
            {
                SettingsManager.Current.Database_PathData = value;
            }
        }

        [ObservableProperty]
        public partial bool StoreDataInDatabase { get; set; }

        partial void OnStoreDataInDatabaseChanged(bool value)
        {
            if (!IsLoading)
            {
                SettingsManager.Current.Database_StoreDataInDatabase = value;
            }
        }

        [ObservableProperty]
        public partial Action CloseAction { get; set; }

        [ObservableProperty]
        public partial bool MovingFiles { get; set; }

        [ObservableProperty]
        public partial bool IsPortable { get; set; }

        partial void OnIsPortableChanged(bool value)
        {
            if (!IsLoading)
            {
                Task.Run(async () =>
                {
                    await MakePortable(DatabaseKind.Data, value);
                    await MakePortable(DatabaseKind.Presets, value);
                });
            }
        }

        [ObservableProperty]
        public partial bool MakingPortable { get; set; }

        [ObservableProperty]
        public partial bool ResetEverything { get; set; }

        [ObservableProperty]
        public partial bool SettingsExists { get; set; }

        [ObservableProperty]
        [Obsolete("Settings are also stored in the Data database.")]
        public partial bool ResetSettings { get; set; }

        [ObservableProperty]
        public partial bool PresetsExists { get; set; }

        [ObservableProperty]
        public partial bool ResetPresets { get; set; }

        [ObservableProperty]
        public partial bool DataExists { get; set; }

        [ObservableProperty]
        public partial bool ResetData { get; set; }

        #endregion

        #region Constructor, LoadSettings
        public SettingsDatabaseViewModel(IDialogCoordinator instance)
        {
            _dialogCoordinator = instance;
#if OpenSource
            IsLicenseValid = true;
#else
            IsLicenseValid = LicenseManager.LicensesIsValid;
            //LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;
#endif

            IsLoading = true;
            LoadSettings();
            IsLoading = false;
        }

        void LoadSettings()
        {
            IsPortable = DatabaseHandler.GetIsPortable(DatabaseKind.Data);
            StoreDataInDatabase = SettingsManager.Current.Database_StoreDataInDatabase;
            DatabasePathData = SettingsManager.Current.Database_PathData;
            //StoreSettingsInDatabase = SettingsManager.Current.Database_StoreSettingsInDatabase;
            //DatabasePathSettings = SettingsManager.Current.Database_PathSettings;
        }
        #endregion

        #region ICommands & Actions
        //public ICommand BrowseFolderCommand => new RelayCommand(p => BrowseFolderAction(p));
        [RelayCommand]
        void BrowseFolder(object parameter)
        {
            try
            {
                string selectedPath = FileManager.BrowseFolder(DatabasePathData);
                if (!string.IsNullOrEmpty(selectedPath))
                {
                    DatabasePathData = selectedPath;
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand OpenLocationCommand => new RelayCommand(p => OpenLocationAction(p));
        [RelayCommand]
        static void OpenLocation(object parameter)
        {
            try
            {
                DatabaseKind kind = DatabaseKind.Data;
                if (parameter is string target)
                {
                    kind = target == "data" ? DatabaseKind.Data : DatabaseKind.Presets;
                }
                FileManager.OpenFileOrParentFolder(DatabaseHandler.GetDatabaseLocation(kind), openFolder: true);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand ChangeDatabaseCommand => new RelayCommand(async (p) => await ChangeDatabaseAction(p));
        [RelayCommand]
        async Task ChangeDatabase(object parameter)
        {
            try
            {
                DatabaseKind kind = DatabaseKind.Data;
                if (parameter is string d)
                {
                    kind = d == "data" ? DatabaseKind.Data : DatabaseKind.Presets;
                }
                MovingFiles = true;
                bool overwrite = false;
                bool forceRestart = false;

                //var target = kind == DatabaseKind.Data ? DatabasePathData : DatabasePathSettings;
                string target = DatabasePathData;
                string[] filesTargedLocation = Directory.GetFiles(target);

                // Check if there are any settings files in the folder...
                if (FilesContainsDatabaseFiles(filesTargedLocation))
                {
                    MetroDialogSettings settings = AppearanceManager.MetroDialog;

                    settings.AffirmativeButtonText = Strings.Overwrite;
                    settings.NegativeButtonText = Strings.Cancel;
                    settings.FirstAuxiliaryButtonText = Strings.MoveAndRestart;
                    settings.DefaultButtonFocus = MessageDialogResult.FirstAuxiliary;

                    MessageDialogResult result = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogOverwriteExistingSettingsHeadline,
                        string.Format(Strings.DialogOverwriteExistingSettingsFormatedContent, filesTargedLocation),
                        MessageDialogStyle.AffirmativeAndNegativeAndSingleAuxiliary, AppearanceManager.MetroDialog);

                    switch (result)
                    {
                        case MessageDialogResult.Negative:
                            MovingFiles = false;
                            return;
                        case MessageDialogResult.Affirmative:
                            overwrite = true;
                            break;
                        case MessageDialogResult.FirstAuxiliary:
                            forceRestart = true;
                            break;
                    }
                }

                // Try moving files (permissions, file is in use...)
                try
                {
                    // Close connection, otherwise the files cannot be moved
                    await DatabaseHandler.Instance.CloseDatabaseAsync();
                    await DatabasePresetsHandler.Instance.CloseDatabaseAsync();

                    switch (kind)
                    {
                        case DatabaseKind.Data:
                        case DatabaseKind.Presets:
                        case DatabaseKind.Settings:
                            await DatabaseHandler.MoveDatabaseAsync(DatabaseHandler.GetDatabaseLocation(kind), DatabasePathData, overwrite, filesTargedLocation);
                            Properties.Settings.Default.Database_CustomDatabaseLocation = DatabasePathData;
                            break;
                        /*
                    case DatabaseKind.Settings:
                        await DatabaseHandler.MoveDatabaseAsync(DatabaseHandler.GetDatabaseLocation(kind), DatabasePathSettings, overwrite, filesTargedLocation);
                        Properties.Settings.Default.Database_CustomDatabaseLocation = DatabasePathSettings;
                        break;
                        */
                        default:
                            break;
                    }
                    // Show the user some awesome animation to indicate we are working on it :)
                    await Task.Delay(2000);
                }
                catch (Exception ex)
                {
                    MetroDialogSettings settings = AppearanceManager.MetroDialog;

                    settings.AffirmativeButtonText = Strings.OK;
                    LogHelper.LogErrorFormatThreadSave(logger, Strings.EventExceptionOccurredFormated, ex.TargetSite, ex.Message);
                    await _dialogCoordinator.ShowMessageAsync(this, Strings.Error, ex.Message, MessageDialogStyle.Affirmative, settings);
                }

                switch (kind)
                {
                    case DatabaseKind.Data:
                    case DatabaseKind.Presets:
                    case DatabaseKind.Settings:
                        DatabasePathData = string.Empty;
                        DatabasePathData = Properties.Settings.Default.Settings_CustomSettingsLocation;
                        break;
                    /*
                    case DatabaseKind.Settings:
                        DatabasePathSettings = string.Empty;
                        DatabasePathSettings = Properties.Settings.Default.Settings_CustomSettingsLocation;
                        break;
                        */
                    default:
                        break;
                }

                if (forceRestart)
                {
                    SettingsManager.ForceRestart = true;
                    CloseAction?.Invoke();
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            MovingFiles = false;
        }

        //public ICommand RestoreDefaultDatabaseLocationCommand => new RelayCommand(p => RestoreDefaultDatabaseLocationAction(p));
        [RelayCommand]
        void RestoreDefaultDatabaseLocation(object parameter)
        {
            try
            {
                if (parameter is string target)
                {
                    switch (target)
                    {
                        case "data":
                        case "presets":
                        case "settings":
                            DatabasePathData = DatabaseHandler.GetDefaultDatabaseLocation();
                            break;
                        /*
                    case "settings":
                        DatabasePathSettings = DatabaseHandler.GetDefaultDatabaseLocation();
                        break;
                        */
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

        //public ICommand ResetDatabaseCommand => new RelayCommand(async (p) => await ResetDatabaseAction(p));
        [RelayCommand]
        public async Task ResetDatabase(object parameter)
        {
            try
            {
                DatabaseKind kind = DatabaseKind.Data;
                if (parameter is string target)
                {
                    kind = target == "data" ? DatabaseKind.Data : DatabaseKind.Presets;
                }

                MetroDialogSettings settings = AppearanceManager.MetroDialog;

                settings.AffirmativeButtonText = Strings.Continue;
                settings.NegativeButtonText = Strings.Cancel;

                settings.DefaultButtonFocus = MessageDialogResult.Affirmative;

                string message = Strings.SelectedSettingsAreReset;

                if (ResetEverything || ResetSettings)
                {
                    message += Environment.NewLine + Environment.NewLine + $"* {Strings.TheSettingsLocationIsNotAffected}";
                    message += Environment.NewLine + $"* {Strings.ApplicationIsRestartedAfterwards}";
                }

                if (await _dialogCoordinator.ShowMessageAsync(this, Strings.AreYouSure, message, MessageDialogStyle.AffirmativeAndNegative, settings) != MessageDialogResult.Affirmative)
                    return;

                bool forceRestart = false;

                if (SettingsExists && (ResetEverything || ResetSettings))
                {
                    SettingsManager.Reset();
                    forceRestart = true;
                }

                if (DataExists && (ResetEverything || ResetData))
                {
                    await DatabaseHandler.Instance.TryClearAllTableAsync();
                    //ProfileManager.Reset();
                }

                if (PresetsExists && (ResetEverything || ResetPresets))
                {
                    await DatabasePresetsHandler.Instance.TryClearAllTableAsync();
                    //ProfileManager.Reset();
                }

                // Restart after reset or show a completed message
                if (forceRestart)
                {
                    CloseAction();
                }
                else
                {
                    settings.AffirmativeButtonText = Strings.OK;
                    await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogSettingsResetSucceededHeadline,
                        Strings.DialogSettingsResetSucceededContent,
                        MessageDialogStyle.Affirmative, settings
                        );
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand BackupRestoreDatabaseCommand => new RelayCommand(async (p) => await BackupRestoreDatabaseAction(p));
        [RelayCommand]
        public async Task BackupRestoreDatabase(object parameter)
        {
            try
            {
                bool backup = true;
                if (parameter is string target)
                {
                    backup = target == "backup";
                }
                if (backup)
                {
                    string backupPath = FileManager.SaveFile(GlobalStaticConfiguration.DatabaseFileExtensionFilter);
                    if (!string.IsNullOrEmpty(backupPath))
                    {
                        FileInfo info = new(backupPath);
                        using DatabaseHandler tempHandler = new DatabaseHandler.DatabaseHandlerBuilder()
                            .WithDatabasePath(backupPath)
                            .Build();
                        tempHandler.Close();

                        //DatabaseHandler.Instance.BackupDatabase(info.DirectoryName, info.Name);
                        await DatabaseHandler.Instance.BackupDatabaseAsync(info.DirectoryName, info.Name);
                    }
                }
                else
                {
                    string restorePath = FileManager.BrowseFile(GlobalStaticConfiguration.DatabaseFileExtensionFilter);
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

        static bool FilesContainsDatabaseFiles(IEnumerable<string> files)
        {
            try
            {
                foreach (string file in files)
                {
                    string fileName = Path.GetFileName(file);
                    if (DatabaseHandler.GetDatabaseFileName(DatabaseKind.Data) == fileName ||
                        DatabaseHandler.GetDatabaseFileName(DatabaseKind.Presets) == fileName ||
                        DatabaseHandler.GetDatabaseFileName(DatabaseKind.Settings) == fileName)
                    {
                        return true;
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            return false;
        }
        async Task MakePortable(DatabaseKind kind, bool isPortable)
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => MakingPortable = true);

                // Try moving files (permissions, file is in use...)
                try
                {
                    await DatabaseHandler.Instance.CloseDatabaseAsync();
                    await DatabasePresetsHandler.Instance.CloseDatabaseAsync();
                    await Task.Delay(500);

                    await DatabaseHandler.MakePortableAsync(kind, isPortable, true);

                    Properties.Settings.Default.Database_CustomDatabaseLocation = string.Empty;
                    switch (kind)
                    {
                        case DatabaseKind.Data:
                        case DatabaseKind.Presets:
                        case DatabaseKind.Settings:
                            DatabasePathData = DatabaseHandler.GetDatabaseLocationNotPortable();
                            // Reopen database after changing the location
                            DatabaseHandler.Instance.OpenDatabase(DatabaseHandler.GetDatabaseFilePath(DatabaseKind.Data));
                            DatabasePresetsHandler.Instance.OpenDatabase(DatabasePresetsHandler.GetDatabaseFilePath(DatabaseKind.Data));
                            break;
                        /*
                    case DatabaseKind.Settings:
                        DatabasePathSettings = DatabaseHandler.GetDatabaseLocationNotPortable();
                        break;
                        */
                        default:
                            break;
                    }

                    // Show the user some awesome animation to indicate we are working on it :)
                    await Task.Delay(2000);
                }
                catch (Exception ex)
                {
                    LogHelper.LogErrorFormatThreadSave(logger, Strings.EventExceptionOccurredFormated, ex.TargetSite, ex.Message);
                    await _dialogCoordinator.ShowMessageAsync(this, Strings.Error, ex.Message, MessageDialogStyle.Affirmative, AppearanceManager.MetroDialog);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
            await DispatchManager.UpdateUIThreadSaveAsync(() => MakingPortable = false);
        }

        #endregion

        #region LifeCycle
        public async Task OnViewVisibleAsync()
        {
            await Task.Delay(1);
        }

        public void OnViewHide()
        {

        }
        #endregion
    }
}