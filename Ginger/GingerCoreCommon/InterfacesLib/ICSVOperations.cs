using System;
using System.Collections.Generic;
using System.Data;

namespace Amdocs.Ginger.Common.InterfacesLib
{
    public interface ICSVOperations : IDisposable
    {
        DataTable CSVReadData(
            string fileName,
            string filter,
            bool selectAllRows,
            string headerRowNumber,
            string delimiter,
            bool includeSourceRowNumber = false);

        bool CSVWriteData(
            string fileName,
            string filter,
            List<Tuple<string, object>> updateValues,
            string headerRowNumber,
            string delimiter,
            bool updateAllRows);
    }
}
