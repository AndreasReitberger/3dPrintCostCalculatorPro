#if SettingsManager
using AndreasReitberger;
using AndreasReitberger.API.OctoPrint;
using AndreasReitberger.Models;
using AndreasReitberger.Print3d.SQLite.MaterialAdditions;
using AndreasReitberger.Print3d.SQLite.SlicerAdditions;
using PrintCostCalculator3d.Models.Applications;
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Models.Slicer;
#endif
using PrintCostCalculator3d.Enums;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Xml.Serialization;

namespace PrintCostCalculator3d.Models.Settings
{
    [SuppressMessage("ReSharper", "InconsistentNaming")]
    public class SettingsInfo : INotifyPropertyChanged
    {
        #region Events
        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        #endregion

        #region Variables
        [XmlIgnore] public bool SettingsChanged { get; set; }

        string _settingsVersion = "0.0.0.0";
        public string SettingsVersion
        {
            get => _settingsVersion;
            set
            {
                if (value == _settingsVersion)
                    return;

                _settingsVersion = value;
                SettingsChanged = true;
            }
        }

        #region Applications

        ObservableCollection<ApplicationViewInfo> _general_ApplicationList = new();
        public ObservableCollection<ApplicationViewInfo> General_ApplicationList
        {
            get => _general_ApplicationList;
            set
            {
                if (value == _general_ApplicationList)
                    return;

                _general_ApplicationList = value;
                OnPropertyChanged();
                SettingsChanged = true;
            }
        }
        #endregion

        #region Database Migration
#if SettingsManager
        bool _database_Migrate = true;
        public bool Database_Migrate
        {
            get => _database_Migrate;
            set
            {
                if (value == _database_Migrate)
                {
                    return;
                }
                _database_Migrate = value;
                OnPropertyChanged();
                SettingsChanged = true;
            }
        }
#endif
        bool _storeDataInDatabase = true;
        public bool Database_StoreDataInDatabase
        {
            get => _storeDataInDatabase;
            set
            {
                if (value == _storeDataInDatabase)
                {
                    return;
                }
                _storeDataInDatabase = value;
                OnPropertyChanged();
                SettingsChanged = true;
            }
        }

        bool _storeSettingsInDatabase = false;
        public bool Database_StoreSettingsInDatabase
        {
            get => _storeSettingsInDatabase;
            set
            {
                if (value == _storeSettingsInDatabase)
                {
                    return;
                }
                _storeSettingsInDatabase = value;
                OnPropertyChanged();
                SettingsChanged = true;
            }
        }

        string _database_PathData = DatabaseHandler.GetDatabaseLocation(DatabaseKind.Data);
        public string Database_PathData
        {
            get => _database_PathData;
            set
            {
                if (value == _database_PathData)
                {
                    return;
                }
                _database_PathData = value;
                OnPropertyChanged();
                SettingsChanged = true;
            }
        }

        string _database_PathSettings = "settings.db";
        public string Database_PathSettings
        {
            get => _database_PathSettings;
            set
            {
                if (value == _database_PathSettings)
                {
                    return;
                }
                _database_PathSettings = value;
                OnPropertyChanged();
                SettingsChanged = true;
            }
        }

        #endregion

        #endregion

        #region Constructor
        public SettingsInfo()
        {
            // General
            General_ApplicationList.CollectionChanged += CollectionChanged;
        }

        void CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            SettingsChanged = true;
        }
        #endregion
    }
}
