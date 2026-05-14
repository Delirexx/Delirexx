using System.Security.Cryptography;

namespace Portimpex.StorageCare.Utilities;

public static class HashUtility
{
    public static string ComputeSha256(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        return Convert.ToHexString(SHA256.HashData(stream));
    }
}
