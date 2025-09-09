using RM.Lib;
using System;
using System.Data;

namespace RM.Adp.RPA.Intf
{
  /// <summary>
  /// IAdpTabCalcMod
  /// </summary>
  public interface IAdpTabCalcMod : IRMSModule
  {
    /// <summary>
    /// ValidaTipoTabCalculoWebScraping
    /// </summary>
    /// <param name="tipo">Tipo</param>
    /// <returns></returns>
    bool ValidaTipoTabCalculoWebScraping(string tipo);

    /// <summary>
    /// DefiniFinalidade
    /// </summary>
    /// <param name="tipo">Tipo</param>
    /// <param name="inicioDaVigencia">InicioDaVigencia</param>
    /// <param name="ehINSS_REFORMA">EhINSS_REFORMA</param>
    /// <param name="nome">Nome</param>
    /// <param name="finalidade">Finalidade</param>
    /// <returns></returns>
    void DefiniFinalidade(string tipo, DateTime inicioDaVigencia, ref bool ehINSS_REFORMA, ref string nome, ref int finalidade);

    /// <summary>
    /// DataTableColig
    /// </summary>
    /// <param name="codSistema">CodSistema</param>
    /// <param name="codUsuario">CodUsuario</param>
    /// <param name="skipSecurity">SkipSecurity</param>
    /// <param name="restricaoSecExp">RestricaoSecExp</param>
    /// <param name="dBS"></param>
    /// <returns></returns>
    DataTable DataTableColig(string codSistema, string codUsuario, bool skipSecurity, string restricaoSecExp);

    /// <summary>
    /// HaColigadaParaUsuario
    /// </summary>
    /// <param name="dataTable">DataTable</param>
    /// <returns></returns>
    bool NaoHaColigadaParaUsuario(DataTable dataTable);

    /// <summary>
    /// TabelaCalculoJaExiste
    /// </summary>
    /// <param name="dataSet">DataSet</param>
    /// <returns></returns>
    bool TabelaCalculoJaExiste(DataSet dataSet);

  }
}
