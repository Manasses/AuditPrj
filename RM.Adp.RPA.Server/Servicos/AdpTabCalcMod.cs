using RM.Adp.RPA.Intf;
using RM.Lib.Server;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RM.Adp.RPA.Servicos
{
  public class AdpTabCalcMod : RMSModule, IAdpTabCalcMod
  {
    public DataTable DataTableColig(string codSistema, string codUsuario, bool skipSecurity, string restricaoSecExp)
    {
      string secExp = string.Concat(" AND ", restricaoSecExp);

      return this.DBS.QuerySelectUnSec("Coligadas",
          string.Format(@"SELECT GCOLIGADA.CODCOLIGADA
                          FROM GCOLIGADA (NOLOCK) , GPERMIS (NOLOCK) , PPARAM (NOLOCK) 
                         WHERE PPARAM.CODCOLIGADA = GCOLIGADA.CODCOLIGADA
                           AND GCOLIGADA.CODCOLIGADA = GPERMIS.CODCOLIGADA
                           AND GCOLIGADA.ATIVO = 'T'
                           AND GCOLIGADA.CODCOLIGADA <> 0
                           AND GPERMIS.CODSISTEMA = :CODSISTEMA
                           AND GPERMIS.CODUSUARIO = :CODUSUARIO {0} /*AND*/ ", (!skipSecurity ? secExp : string.Empty)),
                            new object[] { codSistema, codUsuario });
    }

    /// <summary>
    /// DefiniFinalidade
    /// </summary>
    /// <param name="tipo">Tipo</param>
    /// <param name="inicioDaVigencia">InicioDaVigencia</param>
    /// <param name="ehINSS_REFORMA">EhINSS_REFORMA</param>
    /// <param name="nome">Nome</param>
    /// <param name="finalidade">Finalidade</param>
    /// <returns></returns>
    public void DefiniFinalidade(string tipo, DateTime inicioDaVigencia, ref bool ehINSS_REFORMA, ref string nome, ref int finalidade)
    {
      nome = string.Empty;
      finalidade = -1;

      // verificar se é INSS
      if (tipo.Equals("INSS"))
      {
        // sendo INSS verificar se é INSS OU INSS_REFORMA para a finalidade
        ehINSS_REFORMA = inicioDaVigencia >= new DateTime(2020, 3, 1) ? true : false;
        if (ehINSS_REFORMA)
        {
          nome = string.Format("INSS REFORMA - {0}", inicioDaVigencia.Year);
          finalidade = 5;
        }
        else
        {
          nome = string.Format("INSS  - {0}", inicioDaVigencia.Year);
          finalidade = 1;
        }
      }
      else if (tipo.Equals("IRRF"))
      {
        nome = string.Format("IRRF  - {0}", inicioDaVigencia.Year);
        finalidade = 2;
      }

    }

    /// <summary>
    /// ValidaTipoTabCalculoWebScraping
    /// </summary>
    /// <param name="tipo">Tipo</param>
    /// <returns></returns>
    public bool ValidaTipoTabCalculoWebScraping(string tipo)
    {
      bool retorno = true;
      // verificar se é INSS
      if (tipo.Equals("INSS") || tipo.Equals("IRRF"))
        retorno = true;
      else
        retorno = false;
      return retorno;
    }

    public bool NaoHaColigadaParaUsuario(DataTable dataTable)
    {
      return (dataTable == null || dataTable.Rows == null || dataTable.Rows.Count <= 0);
    }

    /// <summary>
    /// TabelaCalculoJaExiste
    /// </summary>
    /// <param name="dataSet">DataSet</param>
    /// <returns></returns>
    public bool TabelaCalculoJaExiste(DataSet dataSet)
    {
      return (dataSet != null && dataSet.Tables.Count >= 1 && dataSet.Tables[0].Rows.Count >= 1);
    }
  }
}
