using RM.Lib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;

namespace RM.Adp.RPA.Intf
{
  /// <summary>
  /// FopTabCalcParams
  /// </summary>
  [Serializable]
  [DataContract(Namespace = "http://www.totvs.com.br/RM/")]

  public class AdpTabCalcParams : RMSParamsProc
  {
    [DataMember]
    public string Tipo { get; set; }

    [DataMember]
    public string Codigo { get; set; }
  }
}
