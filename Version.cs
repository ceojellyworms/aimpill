using System.Reflection;
[assembly:AssemblyTitle("aimpill")]
[assembly:AssemblyProduct("aimpill")]
[assembly:AssemblyVersion("0.4.0.0")]
[assembly:AssemblyFileVersion("0.4.0.0")]
static class ClientVersion {
    public static string Current{get{return Assembly.GetExecutingAssembly().GetName().Version.ToString(3);}}
}
