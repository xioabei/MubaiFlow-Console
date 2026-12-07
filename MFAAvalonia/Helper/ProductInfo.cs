using System.Reflection;

namespace MFAAvalonia.Helper;

public static class ProductInfo
{
    public const string DisplayName = "MubaiFlow Console";
    public const string BrandName = "MubaiFlow";
    public const string DataDirectoryName = "MubaiFlow";

    public static string Version
    {
        get
        {
            var assembly = typeof(ProductInfo).Assembly;
            var informationalVersion = assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
                .InformationalVersion;

            if (!string.IsNullOrWhiteSpace(informationalVersion))
                return informationalVersion.Split('+', 2)[0];

            return assembly.GetName().Version?.ToString(3) ?? "0.0.0";
        }
    }

    public static string VersionText => $"Version {Version}";
}
