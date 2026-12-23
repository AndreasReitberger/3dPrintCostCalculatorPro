using AndreasReitberger.Parser.Gcode;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Models;
using PrintCostCalculator3d.Resources.Localization;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels.Dialogs
{
    public partial class SelectGcodesDialogViewModel : ViewModelBase
    {
        #region Variables
        //readonly IDialogCoordinator _dialogCoordinator;
        readonly SharedCalculatorInstance SharedCalculatorInstance = SharedCalculatorInstance.Instance;
        #endregion

        #region Properties

        #region Gcode

        [ObservableProperty]
        public partial Gcode? Gcode { get; set; }

        partial void OnGcodeChanged(Gcode? value)
        {
            if (value != SharedCalculatorInstance.Gcode)
                SharedCalculatorInstance.Gcode = value;
        }

        [ObservableProperty]
        public partial ObservableCollection<Gcode> Gcodes { get; set; } = [];

        partial void OnGcodesChanged(ObservableCollection<Gcode> value)
        {
            SharedCalculatorInstance.GcodeFiles = value;
        }

        [ObservableProperty]
        public partial IList SelectedGcodeFiles { get; set; } = new ArrayList();

        #endregion

        #region Stl

        [ObservableProperty]
        public partial Stl? StlFile { get; set; }

        partial void OnStlFileChanged(Stl? value)
        {
            if (value != SharedCalculatorInstance.StlFile)
                SharedCalculatorInstance.StlFile = value;
        }

        [ObservableProperty]
        public partial ObservableCollection<Stl> StlFiles { get; set; } = [];

        partial void OnStlFilesChanged(ObservableCollection<Stl> value)
        {
            SharedCalculatorInstance.StlFiles = value;
        }

        [ObservableProperty]
        public partial IList SelectedStlFiles { get; set; } = new ArrayList();

        #endregion

        #region Files
        [ObservableProperty]
        public partial List<FileViewInfo> SavedFiles { get; set; } = [];


        [ObservableProperty]
        public partial File3d? File { get; set; }

        [ObservableProperty]
        public partial IList SelectedFiles { get; set; } = new ArrayList();

        #endregion

        #endregion

        #region Constructor, LoadSettings
        public SelectGcodesDialogViewModel(
            Action<SelectGcodesDialogViewModel> saveCommand,
            Action<SelectGcodesDialogViewModel> cancelHandler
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
            SharedCalculatorInstance.OnGcodesChanged += SharedCalculatorInstance_OnGcodesChanged;
            SharedCalculatorInstance.OnStlsChanged += SharedCalculatorInstance_OnStlsChanged;

            Task.Run(OnDialogVisibleAsync);
        }


        public SelectGcodesDialogViewModel(
            Action<SelectGcodesDialogViewModel> saveCommand,
            Action<SelectGcodesDialogViewModel> cancelHandler,
            IDialogCoordinator dialogCoordinator
            ) : base(dialogCoordinator)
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
            SharedCalculatorInstance.OnGcodesChanged += SharedCalculatorInstance_OnGcodesChanged;
            SharedCalculatorInstance.OnStlsChanged += SharedCalculatorInstance_OnStlsChanged;

            Task.Run(OnDialogVisibleAsync);
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object? sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        private void StlFiles_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(StlFiles));
            try
            {
                if (e is not null)
                {
                    switch (e.Action)
                    {
                        case NotifyCollectionChangedAction.Add:
                            foreach (object? gc in e?.NewItems)
                            {
                                Stl newItem = (Stl)gc;
                                if (newItem == null)
                                    continue;
                                SharedCalculatorInstance.AddStl(newItem);
                            }

                            break;
                        case NotifyCollectionChangedAction.Remove:
                            foreach (object? gc in e?.OldItems)
                            {
                                Stl newItem = (Stl)gc;
                                if (newItem == null)
                                    continue;
                                SharedCalculatorInstance.RemoveStl(newItem);
                            }
                            break;
                        case NotifyCollectionChangedAction.Replace:
                            break;
                        case NotifyCollectionChangedAction.Move:
                            break;
                        case NotifyCollectionChangedAction.Reset:
                            SharedCalculatorInstance.GcodeFiles.Clear();
                            break;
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
        void Gcodes_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(Gcodes));
            try
            {
                if (e is not null)
                {
                    switch (e.Action)
                    {
                        case NotifyCollectionChangedAction.Add:
                            foreach (object? gc in e?.NewItems)
                            {
                                Gcode newItem = (Gcode)gc;
                                if (newItem == null)
                                    continue;
                                SharedCalculatorInstance.AddGcode(newItem);
                            }

                            break;
                        case NotifyCollectionChangedAction.Remove:
                            foreach (object? gc in e?.OldItems)
                            {
                                Gcode newItem = (Gcode)gc;
                                if (newItem == null)
                                    continue;
                                SharedCalculatorInstance.RemoveGcode(newItem);
                            }
                            break;
                        case NotifyCollectionChangedAction.Replace:
                            break;
                        case NotifyCollectionChangedAction.Move:
                            break;
                        case NotifyCollectionChangedAction.Reset:
                            SharedCalculatorInstance.GcodeFiles.Clear();
                            break;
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

        #region SharedInstance
        void SharedCalculatorInstance_OnSelectedGcodeChanged(object? sender, Models.Events.GcodeChangedEventArgs e)
        {
            if (e is not null)
            {
                Gcode = e.NewGcode;
            }
        }

        private void SharedCalculatorInstance_OnStlsChanged(object? sender, Models.Events.StlsChangedEventArgs e)
        {
            if (e is not null)
            {
                switch (e.Action)
                {
                    case NotifyCollectionChangedAction.Add:
                        if (e.NewItems is not null)
                        {
                            foreach (Stl gc in e.NewItems)
                            {
                                // Check if item has not been added already
                                Stl? item = StlFiles.FirstOrDefault(c => c.Id == gc.Id);
                                if (item is not null) continue;
                                StlFiles.Add(gc);
                            }

                        }
                        break;
                    case NotifyCollectionChangedAction.Remove:
                        if (e.OldItems is not null)
                        {
                            foreach (Stl gc in e.OldItems)
                            {
                                Stl? item = StlFiles.FirstOrDefault(c => c.Id == gc.Id);
                                if (item == null) continue;
                                StlFiles.Remove(item);
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Replace:
                        break;
                    case NotifyCollectionChangedAction.Move:
                        break;
                    case NotifyCollectionChangedAction.Reset:
                        Gcodes.Clear();
                        break;
                    default:
                        break;
                }
            }
        }

        void SharedCalculatorInstance_OnGcodesChanged(object? sender, Models.Events.GcodesChangedEventArgs e)
        {
            if (e is not null)
            {
                switch (e.Action)
                {
                    case NotifyCollectionChangedAction.Add:
                        if (e.NewItems is not null)
                        {
                            foreach (Gcode gc in e.NewItems)
                            {
                                // Check if item has not been added already
                                Gcode? item = Gcodes.FirstOrDefault(c => c.Id == gc.Id);
                                if (item is not null) continue;
                                Gcodes.Add(gc);
                            }

                        }
                        break;
                    case NotifyCollectionChangedAction.Remove:
                        if (e.OldItems is not null)
                        {
                            foreach (Gcode gc in e.OldItems)
                            {
                                Gcode? item = Gcodes.FirstOrDefault(c => c.Id == gc.Id);
                                if (item == null) continue;
                                Gcodes.Remove(item);
                            }
                        }
                        break;
                    case NotifyCollectionChangedAction.Replace:
                        break;
                    case NotifyCollectionChangedAction.Move:
                        break;
                    case NotifyCollectionChangedAction.Reset:
                        Gcodes.Clear();
                        break;
                    default:
                        break;
                }
            }
        }
        #endregion

        #endregion

        #region Commands & Actions
        public RelayCommand SaveCommand { get; }

        public RelayCommand CancelCommand { get; }
        #endregion

        #region LifeCycle
        async Task OnDialogVisibleAsync()
        {
            List<File3d> files = await DatabaseHandler.Instance.GetFilesWithChildrenAsync();
            var links = await DatabaseHandler.Instance.GetFileLinksAsync();
            await DispatchManager.UpdateUIThreadSaveAsync(() =>
            {
                Gcodes = SharedCalculatorInstance.GcodeFiles;
                Gcodes.CollectionChanged += Gcodes_CollectionChanged;

                StlFiles = SharedCalculatorInstance.StlFiles;
                StlFiles.CollectionChanged += StlFiles_CollectionChanged;

                SavedFiles = [.. files.Select(f => new FileViewInfo { File = f, Group = links.GetValueOrDefault(f.Id, string.Empty) })];
            });
        }
        #endregion
    }
}
