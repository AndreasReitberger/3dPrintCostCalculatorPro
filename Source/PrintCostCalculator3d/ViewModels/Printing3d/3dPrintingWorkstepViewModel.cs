using AndreasReitberger.Enums;
using AndreasReitberger.Models;
using MahApps.Metro.Controls.Dialogs;
using MahApps.Metro.IconPacks;
using MahApps.Metro.SimpleChildWindow;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace PrintCostCalculator3d.ViewModels._3dPrinting
{
    public class _3dPrintingWorkstepViewModel : ViewModelBase
    {
        #region Variables
        readonly IDialogCoordinator _dialogCoordinator;
        #endregion

        #region Properties

        ObservableCollection<Workstep> _worksteps = new();
        public ObservableCollection<Workstep> Worksteps
        {
            get => _worksteps;
            set
            {
                if (_worksteps == value)
                {
                    return;
                }
                if (!IsLoading)
                {
                    SettingsManager.Current.Worksteps = value;
                }
                _worksteps = value;
                OnPropertyChanged();
            }

        }

        #region WorkstepViews
        public ICollectionView WorkstepViews
        {
            get => _WorkstepViews;
            set
            {
                if (_WorkstepViews != value)
                {
                    _WorkstepViews = value;
                    OnPropertyChanged(nameof(WorkstepViews));
                }
            }
        }
        ICollectionView _WorkstepViews;

        WorkstepViewInfo _selectedWorkstepView;
        public WorkstepViewInfo SelectedWorkstepView
        {
            get => _selectedWorkstepView;
            set
            {
                if (_selectedWorkstepView != value)
                {
                    _selectedWorkstepView = value;
                    OnPropertyChanged(nameof(SelectedWorkstepView));
                }
            }
        }

        IList _selectedWorkstepsView = new ArrayList();
        public IList SelectedWorkstepsView
        {
            get => _selectedWorkstepsView;
            set
            {
                if (_selectedWorkstepsView != value)
                {
                    _selectedWorkstepsView = value;
                    OnPropertyChanged(nameof(SelectedWorkstepsView));
                }
            }
        }

        #endregion

        #endregion

        #region Search
        string _searchWorksteps = string.Empty;
        public string SearchWorksteps
        {
            get => _searchWorksteps;
            set
            {
                if (_searchWorksteps != value)
                {
                    _searchWorksteps = value;

                    WorkstepViews.Refresh();

                    ICollectionView view = CollectionViewSource.GetDefaultView(WorkstepViews);
                    IEqualityComparer<String> comparer = StringComparer.InvariantCultureIgnoreCase;
                    view.Filter = o =>
                    {
                        WorkstepViewInfo m = o as WorkstepViewInfo;
                        string[] patterns = _searchWorksteps.ToLower().Split(new string[] { " " }, StringSplitOptions.RemoveEmptyEntries);
                        if (patterns.Length == 1 || patterns.Length == 0)
                            return m.Name.ToLower().Contains(_searchWorksteps.ToLower());
                        else
                        {
                            return patterns.Any(m.Name.ToLower().Contains) || patterns.Any(m.Workstep.Category.Name.ToLower().Contains);
                        }
                    };

                    OnPropertyChanged(nameof(SearchWorksteps));
                }
            }
        }
        #endregion 

        #region Constructor, LoadSettings
        public _3dPrintingWorkstepViewModel(IDialogCoordinator dialog)
        {
            this._dialogCoordinator = dialog;

            IsLoading = true;
            LoadSettings();
            IsLoading = false;

            IsLicenseValid = LicenseManager.LicensesIsValid;
            LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

            Worksteps.CollectionChanged += Worksteps_CollectionChanged;

            CreateWorkstepViewInfos();
            logger.Info(string.Format(Strings.EventViewInitFormated, this.GetType().Name));
        }

        void LoadSettings()
        {
            Worksteps = SettingsManager.Current.Worksteps;
        }

        void Worksteps_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            CreateWorkstepViewInfos();
            SettingsManager.Save();
        }
        #endregion

        #region Events
        void LicenseManager_OnLicenseStateChanged(object sender, Models.Events.LicenseStateChangedEventArgs e)
        {
            if (e == null) return;
            IsLicenseValid = e.IsLicenseValid;
        }
        #endregion

        #region ICommand & Actions
        public ICommand GoProCommand
        {
            get => new RelayCommand(async (p) => await GoProAction());
        }
        async Task GoProAction()
        {
            try
            {
                string uri = GlobalStaticConfiguration.goProUri;
                if (!string.IsNullOrEmpty(uri))
                {
                    var res = await this._dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogGoProHeadline,
                        Strings.DialogGoProContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        Process.Start(uri);
                        logger.Info(string.Format(Strings.EventOpenUri, uri));
                    }
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ICommand AddNewWorkstepCommand
        {
            get { return new RelayCommand(async (p) => await AddNewWorkstepAction()); }
        }
        async Task AddNewWorkstepAction()
        {
            try
            {
                var _dialog = new CustomDialog() { Title = Strings.AddWorkstep };
                var newWorkstepViewModel = new NewWorkstepViewModel(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    Worksteps.Add(InstanceConverter.GetWorkstepFromInstance(instance));
                    logger.Info(string.Format(Strings.EventAddedItemFormated, Worksteps[Worksteps.Count - 1].Name));
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator
                );

                _dialog.Content = new Views._3dPrinting.NewWorkstepDialog()
                {
                    DataContext = newWorkstepViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                await _dialogCoordinator.ShowMessageAsync(this,
                    Strings.DialogExceptionHeadline,
                    string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                    );
            }
        }

        public ICommand AddNewWorkstepChildWindowCommand
        {
            get { return new RelayCommand(async (p) => await AddNewWorkstepChildWindowAction()); }
        }
        async Task AddNewWorkstepChildWindowAction()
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
                NewWorkstepViewModel newWorkstepViewModel = new(instance =>
                {
                    _ = _childWindow.Close();
                    Worksteps.Add(InstanceConverter.GetWorkstepFromInstance(instance));
                    logger.Info(string.Format(Strings.EventAddedItemFormated, Worksteps[Worksteps.Count - 1].Name));
                }, instance =>
                {
                    _ = _childWindow.Close();
                },
                    _dialogCoordinator
                );

                _childWindow.Content = new Views._3dPrinting.NewWorkstepDialog()
                {
                    DataContext = newWorkstepViewModel
                };
                await ChildWindowManager.ShowChildWindowAsync(Application.Current.MainWindow, _childWindow);
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogExceptionHeadline,
                        string.Format(Strings.DialogExceptionFormatedContent, exc.Message)
                        );
            }
        }

        public ICommand DeleteWorkstepCommand
        {
            get => new RelayCommand(async (p) => await DeleteWorkstepAction(p));
        }
        async Task DeleteWorkstepAction(object p)
        {
            try
            {
                if (p is Workstep workstep)
                {
                    MessageDialogResult res = await _dialogCoordinator.ShowMessageAsync(this,
                        Strings.DialogDeleteWorkstepHeadline, Strings.DialogDeleteWorkstepContent,
                        MessageDialogStyle.AffirmativeAndNegative
                        );
                    if (res == MessageDialogResult.Affirmative)
                    {
                        logger.Info(string.Format(Strings.EventDeletedItemFormated, workstep.Name));
                        Worksteps.Remove(workstep);
                    }
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ICommand DeleteSelectedWorkstepsCommand
        {
            get => new RelayCommand(async (p) => await DeleteSelectedWorkstepsAction());
        }
        async Task DeleteSelectedWorkstepsAction()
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

                        logger.Info(string.Format(Strings.EventDeletedItemFormated, obj.Name));
                        _ = Worksteps.Remove(obj.Workstep);
                    }
 
                    OnPropertyChanged(nameof(Worksteps));
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ICommand EditSelectedWorkstepCommand
        {
            get => new RelayCommand(async (p) => await EditSelectedWorkstepAction());
        }
        async Task EditSelectedWorkstepAction()
        {
            try
            {
                Workstep selectedWorkstep = SelectedWorkstepView.Workstep;
                CustomDialog _dialog = new() { Title = Strings.EditWorkstep };
                NewWorkstepViewModel newWorkstepViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    UpdateWorkstepFromInstance(instance, selectedWorkstep);

                    logger.Info(string.Format(Strings.EventEditedItemFormated, selectedWorkstep, Worksteps[Worksteps.Count - 1].Name));
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                selectedWorkstep
                );

                _dialog.Content = new Views._3dPrinting.NewWorkstepDialog()
                {
                    DataContext = newWorkstepViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ICommand EditWorkstepCommand
        {
            get => new RelayCommand(async (p) => await EditWorkstepAction(p));
        }
        async Task EditWorkstepAction(object workstep)
        {
            try
            {
                if (workstep is not Workstep selectedWorkstep)
                {
                    return;
                }
                CustomDialog _dialog = new() { Title = Strings.EditWorkstep };
                NewWorkstepViewModel newWorkstepViewModel = new(async instance =>
                {
                    await _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                    UpdateWorkstepFromInstance(instance, selectedWorkstep);
                    logger.Info(string.Format(Strings.EventEditedItemFormated, selectedWorkstep, Worksteps[Worksteps.Count - 1].Name));
                }, instance =>
                {
                    _dialogCoordinator.HideMetroDialogAsync(this, _dialog);
                },
                _dialogCoordinator,
                selectedWorkstep
                );

                _dialog.Content = new Views._3dPrinting.NewWorkstepDialog()
                {
                    DataContext = newWorkstepViewModel
                };
                await _dialogCoordinator.ShowMetroDialogAsync(this, _dialog);
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        public ICommand DuplicateWorkstepCommand
        {
            get => new RelayCommand((p) => DuplicateWorkstepAction(p));
        }
        void DuplicateWorkstepAction(object p)
        {
            try
            {
                if (p is Workstep workstep)
                {
                    IEnumerable<Workstep> duplicates = Worksteps.Where(ws => ws.Name.StartsWith(workstep.Name.Split('_')[0]));

                    Workstep newWorkstep = (Workstep)workstep.Clone();
                    newWorkstep.Id = Guid.NewGuid();
                    newWorkstep.Name = string.Format("{0}_{1}", newWorkstep.Name.Split('_')[0], duplicates.Count());
                    Worksteps.Add(newWorkstep);
                    WorkstepViews.Refresh();

                    logger.Info(string.Format(Strings.EventAddedItemFormated, newWorkstep.Name));
                }
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
        }

        #endregion

        #region Methods
        
        void UpdateWorkstepFromInstance(NewWorkstepViewModel instance, Workstep workstep)
        {
            try
            {
                InstanceConverter.GetWorkstepFromInstance(instance, workstep);

                SettingsManager.Current.Worksteps = Worksteps;
                SettingsManager.Save();

                OnPropertyChanged(nameof(Worksteps));
                CreateWorkstepViewInfos();
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.DialogExceptionFormatedContent, exc.Message, exc.TargetSite);
            }
        }
        void CreateWorkstepViewInfos()
        {
            Application.Current.Dispatcher.Invoke(() =>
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
        
        public void OnViewVisible()
        {
            CreateWorkstepViewInfos();
            OnPropertyChanged(nameof(IsLicenseValid));
        }

        public void OnViewHide()
        {

        }
        #endregion
    }
}
