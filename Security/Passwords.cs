using System.Security.Cryptography;

namespace FoodHavenERP.Security
{
    public static class Passwords
    {
        public static string Hash(string value)
        {
            var salt = RandomNumberGenerator.GetBytes(16);

            var hash = Rfc2898DeriveBytes.Pbkdf2(
                value,
                salt,
                210000,
                HashAlgorithmName.SHA256,
                32
            );

            return Convert.ToBase64String(salt)
                + ":"
                + Convert.ToBase64String(hash);
        }

        public static bool Verify(string value, string stored)
        {
            try
            {
                var p = stored.Split(':');

                var salt = Convert.FromBase64String(p[0]);

                var expected = Convert.FromBase64String(p[1]);

                return CryptographicOperations.FixedTimeEquals(
                    expected,
                    Rfc2898DeriveBytes.Pbkdf2(
                        value,
                        salt,
                        210000,
                        HashAlgorithmName.SHA256,
                        32
                    )
                );
            }
            catch
            {
                return false;
            }
        }
    }
}