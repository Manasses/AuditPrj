using System.Threading.Tasks;

namespace RM.Adp.RPA.Contratos
{
  /// <summary>
  /// IRobotsTxtAnalise
  /// </summary>
  public interface IRobotsTxtAnalise
  {
    /// <summary>
    /// LoadAsync
    /// </summary>
    /// <param name="baseUrl">BaseUrl</param>
    /// <returns></returns>
    Task LoadAsync(string baseUrl);

    /// <summary>
    /// IsPathAllowed
    /// </summary>
    /// <param name="userAgent">UserAgent</param>
    /// <param name="path">Path</param>
    /// <returns></returns>
    bool IsPathAllowed(string userAgent, string path);
  }
}
