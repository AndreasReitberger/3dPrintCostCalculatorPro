using log4net;
using PrintCostCalculator3d.Resources.Localization;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Xml.Serialization;

namespace PrintCostCalculator3d.Models
{
    public class Stl : INotifyPropertyChanged
    {
        #region Events
        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        #endregion

        #region Variables
        static readonly ILog logger = LogManager.GetLogger(typeof(Stl));
        #endregion

        #region Properties
        Guid _id = Guid.Empty;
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

        public string FileName
        {
            get
            {
                return (string.IsNullOrEmpty(StlFilePath) ? string.Empty : Path.GetFileName(StlFilePath));
            }
        }

        string _stlFilePath = string.Empty;
        public string StlFilePath
        {
            get => _stlFilePath;
            set
            {
                if (_stlFilePath != value)
                {
                    _stlFilePath = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(FileName));
                }
            }
        }

        double _volume = 0;
        public double Volume
        {
            //get { return calculateVolume(); }
            get => _volume;
            set
            {
                if (_volume != value)
                {
                    _volume = value;
                    OnPropertyChanged();
                }
            }
        }
        #endregion

        /// <summary>Initializes a new instance of the <see cref="Stl"/> class.</summary>
        public Stl()
        {
            Id = Guid.NewGuid();
        }
        /// <summary>Initializes a new instance of the <see cref="Stl"/> class.</summary>
        /// <param name="path">The path to the stl file</param>
        public Stl(string path)
        {
            Id = Guid.NewGuid();
            StlFilePath = path;
        }

        public static string CopyStlFile(string source, string requester)
        {
            string targetFolder = "Uploads\\" + requester;
            string appFolder = System.AppDomain.CurrentDomain.BaseDirectory;
            DirectoryInfo tempDir = new(appFolder + targetFolder);
            Directory.CreateDirectory(tempDir.FullName);
            targetFolder = tempDir.FullName + "\\" + DateTime.Now.ToString("yyyy-MM-dd-hh-mm-ss") + "_" + source.Substring(source.LastIndexOf("\\") + 1);
            File.Copy(source, targetFolder);

            return targetFolder;
        }


        #region Override
        public override string ToString()
        {
            return FileName;
        }
        #endregion
    }
    public class XmlMemoryStream
    {
        MemoryStream m_value = new();

        public XmlMemoryStream() { }
        public XmlMemoryStream(MemoryStream source) { m_value = source; }

        public static implicit operator MemoryStream?(XmlMemoryStream? o)
        {
            return o == null ? default(MemoryStream) : o.m_value;
        }

        public static implicit operator XmlMemoryStream?(MemoryStream? o)
        {
            return o == default(MemoryStream) ? null : new XmlMemoryStream(o);
        }

        [XmlArray]
        public byte[] Default
        {
            get
            {
                return m_value.ToArray();
            }
            set { m_value = new MemoryStream(value ?? [], true); }
        }
    }
}
