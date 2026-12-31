using System;
using System.Data;
using CISOFTDataOperations.Database;

namespace CISOFTNEW.Servicios
{
    public class ServicioAdeudosPendientes
    {
        // Adeudos de las inscripciones actuales y del histórico (vista dbo.NewCisoft_AllInscriptions,
        // script Sql/CrearVistaAllInscriptions.sql). Solo inscripciones numeradas, activas y con saldo.
        private const string Adeudos = @"
                SELECT
                    StudentId,
                    MAX(StudentName) AS StudentName,
                    SUM(Balance) AS TotalDebt,
                    COUNT(*) AS UnpaidInscriptionCount
                FROM dbo.NewCisoft_AllInscriptions
                WHERE InscriptionId IS NOT NULL
                  AND Status = 1
                  AND Balance > 0
                GROUP BY StudentId";

        public int ContarAlumnosConAdeudo()
        {
            const string sql =
                "SELECT COUNT(*) FROM (" + Adeudos + ") AS A;";

            object resultado = DataOperations.ExecuteScalar(
                Connection.NewCiSoft(),
                sql);

            if (resultado == null || resultado == DBNull.Value)
                return 0;

            return Convert.ToInt32(resultado);
        }

        public DataTable ObtenerAlumnosConAdeudo()
        {
            const string sql =
                Adeudos + @"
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