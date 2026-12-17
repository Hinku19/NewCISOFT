using System;
using System.Data;
using CISOFTDataOperations.Database;

namespace CISOFTNEW.Servicios
{
    public class ServicioAdeudosPendientes
    {
        public int ContarAlumnosConAdeudo()
        {
            const string sql =
                "SELECT COUNT(*) FROM dbo.vw_StudentDebtSummary;";

            object resultado = DataOperations.ExecuteScalar(
                Connection.NewCiSoft(),
                sql);

            if (resultado == null || resultado == DBNull.Value)
                return 0;

            return Convert.ToInt32(resultado);
        }

        public DataTable ObtenerAlumnosConAdeudo()
        {
            const string sql = @"
                SELECT
                    StudentId,
                    StudentName,
                    TotalDebt,
                    UnpaidInscriptionCount
                FROM dbo.vw_StudentDebtSummary
                ORDER BY TotalDebt DESC, StudentName;";

            DataSet ds = DataOperations.GetData(
                Connection.NewCiSoft(),
                sql);

            if (ds == null || ds.Tables.Count == 0)
                return new DataTable();

            return ds.Tables[0];
        }
    }
}