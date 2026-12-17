using System.Data;
using Microsoft.Data.SqlClient;

namespace CISOFTNEW.Servicios
{
    /// <summary>Un abono del reporte de pagos: lo que se aplicó de una factura a una inscripción.</summary>
    public record PagoReporte(
        int DetalleId,
        int PagoId,
        int InscripcionId,
        int Matricula,
        string Nombre,
        int? GrupoId,
        string Grupo,
        string Periodo,
        DateTime? Fecha,
        string Factura,
        decimal Importe,
        bool Aplicado)
    {
        public string Estatus => Aplicado ? "APLICADO" : "CANCELADO";
    }

    /// <summary>Filtros del reporte de pagos. null = sin filtro.</summary>
    /// <param name="Aplicados">true = solo aplicados, false = solo cancelados.</param>
    public record FiltroPagos(
        int? PeriodoId,
        int? GrupoId,
        int? Matricula,
        DateTime? Desde,
        DateTime? Hasta,
        bool? Aplicados);

    /// <summary>Consultas de pagos para los reportes (SP dbo.NewCisoft_PaymentsReport, Sql/NewCisoft_PaymentsReport.sql).
    /// Registrar y cancelar pagos lo hacen las pantallas de WinForms con los SP de Adán.</summary>
    public class ServicioPagos
    {
        private const string SP = "dbo.NewCisoft_PaymentsReport";

        /// <summary>Abonos aplicados y cancelados que cumplen los filtros, por fecha.</summary>
        public List<PagoReporte> Reporte(FiltroPagos filtro)
        {
            DataSet ds = CISOFTDataOperations.Database.DataOperations.ExecuteProcedure(
                CISOFTDataOperations.Database.Connection.NewCiSoft(),
                SP,
                P("@PeriodId", filtro.PeriodoId),
                P("@GroupId", filtro.GrupoId),
                P("@StudentId", filtro.Matricula),
                new SqlParameter("@StartDate", SqlDbType.DateTime) { Value = (object?)filtro.Desde?.Date ?? DBNull.Value },
                new SqlParameter("@EndDate", SqlDbType.DateTime) { Value = (object?)filtro.Hasta?.Date ?? DBNull.Value },
                new SqlParameter("@Applied", SqlDbType.Bit) { Value = (object?)filtro.Aplicados ?? DBNull.Value });

            var lista = new List<PagoReporte>();

            if (ds == null || ds.Tables.Count == 0)
                return lista;

            foreach (DataRow r in ds.Tables[0].Rows)
            {
                lista.Add(new PagoReporte(
                    Entero(r, "PayDetailsId") ?? 0,
                    Entero(r, "PayId") ?? 0,
                    Entero(r, "InscriptionId") ?? 0,
                    Entero(r, "StudentId") ?? 0,
                    Texto(r, "StudentName"),
                    Entero(r, "GroupId"),
                    Texto(r, "GroupName"),
                    Texto(r, "PeriodCode"),
                    r["AppliedAt"] == DBNull.Value ? null : Convert.ToDateTime(r["AppliedAt"]),
                    Texto(r, "DocumentNumber"),
                    r["AmountApplied"] == DBNull.Value ? 0 : Convert.ToDecimal(r["AmountApplied"]),
                    r["Applied"] != DBNull.Value && Convert.ToBoolean(r["Applied"])));
            }

            return lista;
        }

        // Convierte null de C# en NULL de SQL
        private static SqlParameter P(string nombre, int? valor) =>
            new SqlParameter(nombre, SqlDbType.Int) { Value = (object?)valor ?? DBNull.Value };

        private static int? Entero(DataRow r, string columna) =>
            r[columna] == DBNull.Value ? null : Convert.ToInt32(r[columna]);

        private static string Texto(DataRow r, string columna) =>
            r[columna] == DBNull.Value ? "" : Convert.ToString(r[columna])?.Trim() ?? "";
    }
}
