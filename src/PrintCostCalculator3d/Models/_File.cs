
using MahApps.Metro.IconPacks;
using System.Runtime.Versioning;

namespace PrintCostCalculator3d.Models
{
    [SupportedOSPlatform("windows")]
    public class _File
    {
        #region Properties
        public string FileName
        { get; set; } = string.Empty;

        public string FilePath
        { get; set; } = string.Empty;

        public int Matches
        {
            get => _matches;
            set => _matches = value;
        }
        public MaterialDesignExtension Icon
        {
            get
            {
                switch (State)
                {
                    case FileState.Fresh:
                        return _iconNew;
                    case FileState.CheckCompleted:
                        return _iconCheckCompleted;
                    case FileState.ReplacementCompleted:
                        return _iconRunCompleted;
                    default:
                        return _iconNew;
                }
            }
        }

        public FileState State
        {
            get => _state;
            set => _state = value;
        }
        #endregion

        #region Properties
        FileState _state = FileState.Fresh;

        int _matches
        { get; set; }

        MaterialDesignExtension _iconNew = new MaterialDesignExtension(PackIconMaterialDesignKind.NewReleases)
        {
            Height = 32,
            Width = 32,
        };
        MaterialDesignExtension _iconCheckCompleted = new MaterialDesignExtension(PackIconMaterialDesignKind.Check);
        MaterialDesignExtension _iconRunCompleted = new MaterialDesignExtension(PackIconMaterialDesignKind.DoneAll);
        #endregion

        #region Constructor
        public _File() { }

        public _File(string fileName, string path)
        {
            FileName = fileName;
            FilePath = path;
        }
        #endregion
    }

    public enum FileState
    {
        Fresh,
        CheckCompleted,
        ReplacementCompleted,
        Error,
    }
}
