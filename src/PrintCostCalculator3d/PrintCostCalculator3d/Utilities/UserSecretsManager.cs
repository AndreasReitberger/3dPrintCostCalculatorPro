#if NET6_0_OR_GREATER
using Newtonsoft.Json.Linq;
using System.IO;
using System.Reflection;

namespace PrintCostCalculator3d.Utilities
{
    // Source: https://github.com/ncarandini/XFUserSecrets/blob/master/TPCWare.XFUserSecrets/Utils/UserSecretsManager.cs
    // Changed: Yes
    public class UserSecretsManager
    {
        private static UserSecretsManager _instance;
        private JObject _secrets;

        // Default namespace of the project
        private const string Namespace = "PrintCostCalculator3d";

        // Filename of the embedded resource file
        private const string UserSecretsFileName = "secrets.json";

        private UserSecretsManager()
        {
            try
            {
                Assembly assembly = IntrospectionExtensions.GetTypeInfo(typeof(UserSecretsManager)).Assembly;
                Stream stream = assembly.GetManifestResourceStream($"{Namespace}.{UserSecretsFileName}");
                using StreamReader reader = new(stream);
                string json = reader.ReadToEnd();
                _secrets = JObject.Parse(json);
            }
            catch (Exception ex)
            {

            }
        }

        public static UserSecretsManager Settings
        {
            get
            {
                _instance ??= new UserSecretsManager();
                return _instance;
            }
        }

        public string this[string name]
        {
            get
            {
                try
                {
                    var path = name.Split(':');

                    JToken node = _secrets[path[0]];
                    for (int index = 1; index < path.Length; index++)
                    {
                        node = node[path[index]];
                    }
                    return node.ToString();
                }
                catch (Exception ex)
                {
                    return string.Empty;
                }
            }
        }
    }
}
#endif