using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using MahApps.Metro.SimpleChildWindow;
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
    public partial class FilesViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        #region WorkstepViews

        [ObservableProperty]
        public partial ICollectionView? FilesView { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(EditSelectedFileCommand))]
        public partial FileViewInfo? SelectedFileView { get; set; }

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(DeleteSelectedFilesCommand))]
        public partial IList SelectedFilesView { get; set; } = new ArrayList();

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
        public partial string SearchFiles { get; set; } = string.Empty;

        partial void OnSearchFilesChanged(string value)
        {
            if (value is not null)
            {
                FilesView?.Refresh();

                ICollectionView view = CollectionViewSource.GetDefaultView(FilesView);
                IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
                view.Filter = o =>
                {
                    if (o is not FileViewInfo p) return false;
                    string[] patterns = value.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                    if (patterns.Length == 1 || patterns.Length == 0)
                        return p.Name.ToLower().Contains(value.ToLower());
                    else
                    {
                        return patterns.Any(p.Name.ToLower().Contains) || patterns.Any(p.File.FilePath.ToLower().Contains);
                    }
                };
            }
        }
        #endregion 

        #region Constructor, LoadSettings
        public FilesViewModel(IDialogCoordinator dialog)
        {
            _dialogCoordinator = dialog;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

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
                    LoadFilesView(),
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

        //public ICommand LoadFilesCommand => new RelayCommand(async (p) => await LoadFilesView());
        [RelayCommand]
        async Task LoadFilesView()
        {
            try
            {
                await DispatchManager.UpdateUIThreadSaveAsync(() => IsBusyCounter++);
                if (IsLoadingWorksteps)
                    return;
                await Task.Run(async () =>
                {
                    await DispatchManager.UpdateUIThreadSaveAsync(() => IsLoading = true);
                    List<File3d> files = await DatabaseHandler.Instance.GetFilesWithChildrenAsync();
                    await DispatchManager.UpdateUIThreadSaveAsync(() =>
                    {
                        Files = new ObservableCollection<File3d>(files) ?? [];
                        CreateViewInfos();
                        IsLoading = false;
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
        //public ICommand AddNewFileCommand => new RelayCommand(async (p) => await AddNewFilep());
        [RelayCommand]
        async Task AddNewFile()
        {
            try
            {
                CustomDialog _dialog = new() { Title = Strings.ManualPrintJobInformation };
                NewManualPrintJobInfoDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    File3d file = InstanceConverter.GetFileFromInstance(instance);

                    await DatabaseHandler.Instance.SetFileWithChildrenAsync(file);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, file?.Name));

                    // Refresh list
                    await Task.Run(LoadFilesView);
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , _dialogCoordinator
                );

                _dialog.Content = new NewManualPrintJobInfoDialog()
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

        //public ICommand AddNewFileChildWindowCommand => new RelayCommand(async (p) => await AddNewFileChildWindow());
        [RelayCommand]
        async Task AddNewFileChildWindow()
        {
            try
            {
                ChildWindow _childWindow = new()
                {
                    Title = Strings.AddManuelPrintFileInformation,
                    AllowMove = true,
                    ShowCloseButton = false,
                    CloseByEscape = false,
                    IsModal = true,
                    OverlayBrush = new SolidColorBrush() { Opacity = 0.7, Color = (Color)Application.Current.Resources["MahApps.Colors.Gray2"] },
                    Padding = new Thickness(50),
                };
                NewManualPrintJobInfoDialogViewModel newViewModel = new(async instance =>
                {
                    _ = _childWindow.Close();
                    File3d file = InstanceConverter.GetFileFromInstance(instance);

                    await DatabaseHandler.Instance.SetFileWithChildrenAsync(file);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventAddedItemFormated, file?.Name));

                    // Refresh list
                    await Task.Run(LoadFilesView);
                }, instance =>
                {
                    _ = _childWindow.Close();
                },
                    _dialogCoordinator
                );

                _childWindow.Content = new NewManualPrintJobInfoDialog()
                {
                    DataContext = newViewModel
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

        //public ICommand DeleteFileCommand => new RelayCommand(async (p) => await DeleteFileAction(p));
        [RelayCommand]
        async Task DeleteFile(object parameter)
        {
            try
            {
                if (parameter is File3d file)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteSelectedFilesHeadline, Strings.DialogDeleteSelectedFilesContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, file.Name));
                        await DatabaseHandler.Instance.DeleteFileAsync(file);

                        // Refresh list
                        await Task.Run(LoadFilesView);
                    }
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand DeleteSelectedFilesCommand => new RelayCommand(async (p) => await DeleteSelectedFiles(), p => DeleteSelectedFilesCommand_CanExecute());
        bool DeleteSelectedFilesCommand_CanExecute() => SelectedFilesView is not null;
        [RelayCommand(CanExecute = nameof(DeleteSelectedFilesCommand_CanExecute))]
        async Task DeleteSelectedFiles()
        {
            try
            {
                MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                       Strings.DialogDeleteSelectedWorkstepsHeadline, Strings.DialogDeleteSelectedWorkstepsContent,
                       MessageDialogStyle.AffirmativeAndNegative
                       );
                if (res == MessageDialogResult.Affirmative)
                {
                    IList collection = new ArrayList(SelectedFilesView);
                    for (int i = 0; i < collection.Count; i++)
                    {
                        if (collection[i] is not FileViewInfo obj)
                        {
                            continue;
                        }

                        LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventDeletedItemFormated, obj.Name));
                        await DatabaseHandler.Instance.DeleteFileAsync(obj.File);
                    }
                    // Refresh list
                    await Task.Run(LoadFilesView);
                }
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand EditSelectedFileCommand => new RelayCommand(async (p) => await EditSelectedFile(), p => EditSelectedFileCommand_CanExecute());
        bool EditSelectedFileCommand_CanExecute() => SelectedFileView is not null && SelectedFilesView?.Count == 1;
        [RelayCommand(CanExecute = nameof(EditSelectedFileCommand_CanExecute))]
        async Task EditSelectedFile()
        {
            try
            {
                File3d selectedFile = SelectedFileView.File;
                await EditFile(selectedFile);
            }
            catch (Exception exc)
            {
                LogHelper.LogErrorThreadSave(logger, string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                EventManager.Instance.LogError(exc);
            }
        }

        //public ICommand EditFileCommand => new RelayCommand(async (p) => await EditFileAction(p));
        [RelayCommand]
        async Task EditFile(object parameter)
        {
            try
            {
                if (parameter is not File3d selectedFile)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.ManualPrintJobInformation };
                NewManualPrintJobInfoDialogViewModel newViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    File3d file = InstanceConverter.GetFileFromInstance(instance);

                    await DatabaseHandler.Instance.SetFileWithChildrenAsync(file);
                    LogHelper.LogInfoThreadSave(logger, string.Format(Strings.EventEditedItemFormated, selectedFile?.Name, file?.Name));

                    // Refresh list
                    await Task.Run(async () => await LoadFilesView());
                }, instance =>
                {
                    _ = _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                }
                , _dialogCoordinator
                , selectedFile
                );
                _dialog.Content = new NewManualPrintJobInfoDialog()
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
        #endregion

        #endregion

        #region Methods

        void CreateViewInfos()
        {
            DispatchManager.UpdateUIThreadSave(() =>
            {
                Canvas c = new();
                _ = c.Children.Add(new PackIconModern { Kind = PackIconModernKind.Clock });
                FilesView = new CollectionViewSource
                {
                    Source = Files.Select(p => new FileViewInfo()
                    {
                        Name = p.Name,
                        File = p,
                        Icon = c,
                        Group = p.CalculationId.ToString(),
                    }).ToList()
                }.View;
                FilesView.SortDescriptions.Add(new SortDescription(nameof(FileViewInfo.Name), ListSortDirection.Ascending));
                FilesView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(FileViewInfo.Group)));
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
