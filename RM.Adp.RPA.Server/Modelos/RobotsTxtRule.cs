using System.Collections.Generic;

namespace RM.Adp.RPA.Modelos
{
  /// <summary>
  /// RobotsTxtRule
  /// </summary>
  public class RobotsTxtRule
  {
    /// <summary>
    /// UserAgent
    /// </summary>
    public string UserAgent { get; set; }

    /// <summary>
    /// Disallow
    /// </summary>
    public List<string> Disallow { get; set; } = new List<string>();

    /// <summary>
    /// Allow
    /// </summary>
    public List<string> Allow { get; set; } = new List<string>();
  }
}
