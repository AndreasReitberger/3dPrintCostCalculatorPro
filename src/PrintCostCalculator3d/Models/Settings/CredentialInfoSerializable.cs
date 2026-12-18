using System;

namespace PrintCostCalculator3d.Models.Settings
{
    public class CredentialInfoSerializable
    {
        public Guid ID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        public CredentialInfoSerializable()
        {

        }

        public CredentialInfoSerializable(Guid id, string name, string username, string password)
        {
            ID = id;
            Name = name;
            Username = username;
            Password = password;
        }
    }
}
