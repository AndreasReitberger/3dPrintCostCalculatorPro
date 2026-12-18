using SQLite;
using System;

namespace AndreasReitberger
{
    public partial class RepetierServerProDatabase
    {
        #region Id
        [PrimaryKey]
        public Guid Id { get; set; }
        #endregion

        #region Properties
        public string Name { get; set; } = string.Empty;
        public bool IsSecure { get; set; } = false;
        public string ServerAddress { get; set; } = string.Empty;
        public string ApiToken { get; set; } = string.Empty;
        public int Port { get; set; } = 80;
        #endregion
    }
}
