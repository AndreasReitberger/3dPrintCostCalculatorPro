using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Utilities
{
    // Source: https://github.com/CodeMazeBlog/CodeMazeGuides/blob/main/authorization-dotnet/EncryptingAndDecryptingStringInCSharp/EncryptingAndDecryptingStringInCSharp/StringEncryptionService.cs
    // Changed: Yes
    public class StringEncryptionService
    {

        Encoding encoding = Encoding.UTF8;

        byte[] IV =
        {
            0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08,
            0x09, 0x10, 0x11, 0x12, 0x13, 0x14, 0x15, 0x16
        };

        static byte[] GenerateBitsOfRandomEntropy(int size)
        {
            byte[] randomBytes = new byte[size]; // 16 * 8 = 128 Bits.

            using (RNGCryptoServiceProvider rngCryptoServiceProvider = new())
            {
                rngCryptoServiceProvider.GetBytes(randomBytes);
            }

            return randomBytes;
        }

        byte[] DeriveKeyFromPassword(string password)
        {
            byte[] salt = GenerateBitsOfRandomEntropy(8); // Array.Empty<byte>();
            int iterations = 1000;
            int desiredKeyLength = 16; // 16 bytes equal 128 bits.
            HashAlgorithmName hashMethod = HashAlgorithmName.SHA384;
            return Rfc2898DeriveBytes.Pbkdf2(encoding.GetBytes(password),
                                             salt,
                                             iterations,
                                             hashMethod,
                                             desiredKeyLength);
        }

        public async Task<byte[]> EncryptAsync(string clearText, string passphrase)
        {
            using Aes aes = Aes.Create();
            byte[] t = DeriveKeyFromPassword(passphrase);
            aes.Key = DeriveKeyFromPassword(passphrase);
            aes.IV = IV;
            aes.Padding = PaddingMode.PKCS7;

            using MemoryStream output = new();
            using CryptoStream cryptoStream = new(output, aes.CreateEncryptor(), CryptoStreamMode.Write);

            await cryptoStream.WriteAsync(encoding.GetBytes(clearText));
            await cryptoStream.FlushFinalBlockAsync();
            return output.ToArray();
        }

        public byte[] Encrypt(string clearText, string passphrase)
        {
            using Aes aes = Aes.Create();
            // var t = DeriveKeyFromPassword(passphrase);
            aes.Key = DeriveKeyFromPassword(passphrase);
            aes.IV = IV;
            aes.Padding = PaddingMode.PKCS7;

            using MemoryStream output = new();
            using CryptoStream cryptoStream = new(output, aes.CreateEncryptor(), CryptoStreamMode.Write);

            cryptoStream.Write(encoding.GetBytes(clearText));
            cryptoStream.FlushFinalBlock();
            return output.ToArray();
        }

        public string EncryptString(string clearText, string passphrase)
        {
            byte[] buffer = Encrypt(clearText, passphrase);
            return encoding.GetString(buffer);
        }

        public async Task<string> DecryptAsync(byte[] encrypted, string passphrase)
        {
            using Aes aes = Aes.Create();
            aes.Key = DeriveKeyFromPassword(passphrase);
            aes.IV = IV;
            aes.Padding = PaddingMode.PKCS7;

            using MemoryStream input = new(encrypted);
            using CryptoStream cryptoStream = new(input, aes.CreateDecryptor(), CryptoStreamMode.Read);

            using MemoryStream output = new();
            await cryptoStream.CopyToAsync(output);

            return encoding.GetString(output.ToArray());
        }

        public string Decrypt(byte[] encrypted, string passphrase)
        {
            using Aes aes = Aes.Create();
            aes.Key = DeriveKeyFromPassword(passphrase);
            aes.IV = IV;
            aes.Padding = PaddingMode.PKCS7;

            using MemoryStream input = new(encrypted);
            using CryptoStream cryptoStream = new(input, aes.CreateDecryptor(), CryptoStreamMode.Read);

            using MemoryStream output = new();
            cryptoStream.CopyTo(output);

            return encoding.GetString(output.ToArray());
        }
        public string Decrypt(string encrypted, string passphrase)
        {
            byte[] buffer = encoding.GetBytes(encrypted);
            return Decrypt(buffer, passphrase);
        }
    }
}
