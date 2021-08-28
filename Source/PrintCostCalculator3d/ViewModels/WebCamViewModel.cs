using Dragablz;
using MahApps.Metro.Controls.Dialogs;
using PrintCostCalculator3d.Controls;
using PrintCostCalculator3d.Models.Settings;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;

namespace PrintCostCalculator3d.ViewModels
{
    class WebCamViewModel : ViewModelBase
    {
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
                if (_id != value)
                {
                    _id = value;
                    OnPropertyChanged();
                }
            }
        }

        ObservableCollection<string> _uris = new();
        public ObservableCollection<string> Uris
        {
            get => _uris;
            set
            {
                if (_uris == value)
                    return;
                _uris = value;
                OnPropertyChanged();
            }
        }

        string _uri;
        public string Uri
        {
            get => _uri;
            set
            {
                if (_uri != value)
                {
                    _uri = value;
                    OnPropertyChanged();
                }
            }
        }

        #region Tabs
        public IInterTabClient InterTabClient { get; }
        public ObservableCollection<DragablzTabItem> TabItems { get; }

        //int _tabId;

        int _selectedTabIndex;
        public int SelectedTabIndex
        {
            get => _selectedTabIndex;
            set
            {
                if (value == _selectedTabIndex)
                    return;

                _selectedTabIndex = value;
                if (SelectedTabIndex > 0 && SelectedTabIndex < Uris.Count)
                {
                    Uri = Uris[SelectedTabIndex];
                    OnPropertyChanged();
                }
            }
        }
        #endregion

        #region Expander
        bool _expandProfileView;
        public bool ExpandProfileView
        {
            get => _expandProfileView;
            set
            {
                if (value == _expandProfileView)
                    return;
                if (!IsLoading)
                    SettingsManager.Current.GcodeViewer_ExpandProfileView = value;
                _expandProfileView = value;
                OnPropertyChanged();
            }
        }

        GridLength _profileWidth;
        public GridLength ProfileWidth
        {
            get => _profileWidth;
            set
            {
                if (value == _profileWidth)
                    return;

                if (!IsLoading && Math.Abs(value.Value - GlobalStaticConfiguration.GcodeInfo_WidthCollapsed) > GlobalStaticConfiguration.FloatPointFix) // Do not save the size when collapsed
                    SettingsManager.Current.GcodeViewer_ProfileWidth = value.Value;

                _profileWidth = value;
                /*
                if (_canProfileWidthChange)
                    ResizeProfile(true);
                    */
                OnPropertyChanged();
            }
        }

        #endregion

        #endregion

        #region Settings

        #endregion

        #region Constructor

        public WebCamViewModel(IDialogCoordinator dialogCoordinator, IList<string> uris = null)
        {
            try
            {
                IsLicenseValid = LicenseManager.LicensesIsValid;
                LicenseManager.OnLicenseStateChanged += LicenseManager_OnLicenseStateChanged;

                uris = new ObservableCollection<string>(uris);
                _ = dialogCoordinator;
                InterTabClient = new DragablzInterTabClient(ApplicationName.RepetierServerProDashboard);
                if (uris != null)
                {
                    TabItems = new ObservableCollection<DragablzTabItem>();
                    foreach (string uri in uris)
                    {
                        //TabItems.Add(new DragablzTabItem(_tabId.ToString(), new WebCamStreamViewTemplate(_tabId, uri), _tabId));
                        //_tabId++;
                    }
                }
                else
                {
                    TabItems = new ObservableCollection<DragablzTabItem>
                    {
                        //new DragablzTabItem(Strings.NewTab, new WebCamStreamViewTemplate(_tabId), _tabId)
                    };
                }
                Uri = Uris[SelectedTabIndex];
            }
            catch (Exception exc)
            {
                logger.ErrorFormat(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message);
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

        #region Methods
        public void OnViewVisible()
        {

        }

        public void OnViewHide()
        {

        }
        public void AddTab(string host = null)
        {
            //_tabId++;
            _ = host;
            SelectedTabIndex = TabItems.Count - 1;
        }
        #endregion  

        #region iCommands & Actions
        public ICommand AddTabCommand
        {
            get { return new RelayCommand(p => AddTabAction()); }
        }

        void AddTabAction()
        {
            //_tabId++;

            //TabItems.Add(new DragablzTabItem(Strings.NewTab, new WebCamStreamViewTemplate(_tabId), _tabId));

            SelectedTabIndex = TabItems.Count - 1;
        }

        public ItemActionCallback CloseItemCommand => CloseItemAction;

        static void CloseItemAction(ItemActionCallbackArgs<TabablzControl> args)
        {
            //((args.DragablzItem.Content as DragablzTabItem)?.View as WebCamStreamViewTemplate)?.CloseTab();
        }
        public ICommand SaveCommand { get; }

        public ICommand CancelCommand { get; }
        #endregion
    }
}
