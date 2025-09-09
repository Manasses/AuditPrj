using RM.Adp.RPA.Contratos;
using RM.Adp.RPA.Modelos;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;

namespace RM.Adp.RPA.Servicos
{
  /// <summary>
  /// RobotsTxtAnalise
  /// </summary>
  public class RobotsTxtAnalise : IRobotsTxtAnalise
  {
    private readonly List<RobotsTxtRule> _rules = new List<RobotsTxtRule>();

    /// <summary>
    /// LoadAsync
    /// </summary>
    /// <param name="baseUrl">BaseUrl</param>
    /// <returns></returns>
    public async Task LoadAsync(string baseUrl)
    {
      string robotsUrl = baseUrl.TrimEnd('/') + "/robots.txt";

      using (var client = new HttpClient())
      {
        string content = await client.GetStringAsync(robotsUrl);
        Parse(content);
      }
    }

    private void Parse(string content)
    {
      RobotsTxtRule currentRule = null;
      var lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

      foreach (var rawLine in lines)
      {
        var line = rawLine.Trim();

        // Ignora comentários
        if (line.StartsWith("#"))
          continue;

        if (line.StartsWith("User-agent", StringComparison.OrdinalIgnoreCase))
        {
          if (currentRule != null)
          {
            _rules.Add(currentRule);
          }

          currentRule = new RobotsTxtRule
          {
            UserAgent = line.Split(':')[1].Trim()
          };
        }
        else if (line.StartsWith("Disallow", StringComparison.OrdinalIgnoreCase) && currentRule != null)
        {
          var value = line.Split(':')[1].Trim();
          if (!string.IsNullOrEmpty(value))
            currentRule.Disallow.Add(value);
        }
        else if (line.StartsWith("Allow", StringComparison.OrdinalIgnoreCase) && currentRule != null)
        {
          var value = line.Split(':')[1].Trim();
          if (!string.IsNullOrEmpty(value))
            currentRule.Allow.Add(value);
        }
      }

      if (currentRule != null)
      {
        _rules.Add(currentRule);
      }
    }

    /// <summary>
    /// IsPathAllowed
    /// </summary>
    /// <param name="userAgent">UserAgent</param>
    /// <param name="path">Path</param>
    /// <returns></returns>
    public bool IsPathAllowed(string userAgent, string path)
    {
      // Procura regras específicas para o user-agent
      var rule = _rules.Find(r => r.UserAgent.Equals(userAgent, StringComparison.OrdinalIgnoreCase));

      // Se não achar, pega regras genéricas (*)
      if (rule == null)
        rule = _rules.Find(r => r.UserAgent == "*");

      if (rule == null) return true; // sem regras → tudo liberado

      // Se algum Allow cobre o path, então permitido
      foreach (var allow in rule.Allow)
      {
        if (path.StartsWith(allow, StringComparison.OrdinalIgnoreCase))
          return true;
      }

      // Se algum Disallow cobre o path, então bloqueado
      foreach (var disallow in rule.Disallow)
      {
        if (path.StartsWith(disallow, StringComparison.OrdinalIgnoreCase))
          return false;
      }

      return true; // se não casou com nada → liberado
    }
  }

}
