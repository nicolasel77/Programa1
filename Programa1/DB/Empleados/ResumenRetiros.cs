namespace Programa1.DB
{
    using System;
    using System.Collections.Generic;
    using System.Data;
    using System.Data.SqlClient;

    /// <summary>
    /// Resumen por empleado de una sucursal y semana, igual al de la web (Retiros Empleados):
    /// Saldo = sueldo semanal - retiros de sueldo - descuentos - ajustes + saldo anterior.
    /// Franco, feriado trabajado, bono, etc. son extras y no entran en el saldo.
    /// </summary>
    public class ResumenRetiros
    {
        // Tipos de retiro (dbEmpleados.dbo.Tipos_Retiro)
        public static readonly int[] TiposSueldo = { 1 };
        public static readonly int[] TiposAjuste = { 10 }; // Ajustes: entran en el saldo (como en f_Saldo)
        public static readonly int[] TiposNoEntran = { 4, 5, 40, 6, 7 }; // aguinaldo, vacaciones, aguinaldo, descuentos y pago de préstamo (ya en Descuentos de sp_Retiros)
        public const double DiasSemana = 7;
        public const double DiasMes = 30;
        public const int HoraCierreSemana = 20; // como Retiros_Semana de la API

        /// <summary>Lunes de la semana de la fecha.</summary>
        public static DateTime Lunes(DateTime fecha)
        {
            int dias = ((int)fecha.DayOfWeek + 6) % 7;
            return fecha.Date.AddDays(-dias);
        }

        /// <summary>
        /// Columnas: Id, Nombre, Saldo_Ant, Sueldo (semanal), Retiro (de sueldo), Descuentos, Ajustes, Extras, Saldo, Franco.
        /// </summary>
        public DataTable Datos(int suc, DateTime semana)
        {
            DateTime lunes = Lunes(semana);

            var dt = new DataTable("Resumen");
            dt.Columns.Add("Id", typeof(int));
            dt.Columns.Add("Nombre", typeof(string));
            // Orden pedido: saldo anterior, sueldo semanal, retiro sueldo, descuentos, extras, saldo, valor franco
            dt.Columns.Add("Saldo_Ant", typeof(double));
            dt.Columns.Add("Sueldo", typeof(double));
            dt.Columns.Add("Retiro", typeof(double));
            dt.Columns.Add("Descuentos", typeof(double));
            dt.Columns.Add("Ajustes", typeof(double));
            dt.Columns.Add("Extras", typeof(double));
            dt.Columns.Add("Saldo", typeof(double));
            dt.Columns.Add("Franco", typeof(double));

            var sp = new DataTable();
            var retiros = new DataTable();
            using (var cnn = new SqlConnection(Programa1.Properties.Settings.Default.dbDatosConnectionString))
            {
                cnn.Open();

                // Mismo procedimiento que el programa Retiros: sucursal, semana (lunes), empleado (0 = todos)
                using (var cmd = new SqlCommand("EXEC dbEmpleados.dbo.sp_Retiros @suc, @semana, @empleado", cnn))
                {
                    cmd.Parameters.Add("@suc", SqlDbType.Int).Value = suc;
                    cmd.Parameters.Add("@semana", SqlDbType.DateTime).Value = lunes;
                    cmd.Parameters.Add("@empleado", SqlDbType.Int).Value = 0;
                    using (var da = new SqlDataAdapter(cmd)) { da.Fill(sp); }
                }

                string sueldo = string.Join(", ", TiposSueldo);
                string ajuste = string.Join(", ", TiposAjuste);
                string noEntran = string.Join(", ", TiposNoEntran);
                string cadena =
                    "SELECT Empleado, MAX(Nombre) Nombre, " +
                    $"SUM(CASE WHEN Tipo IN({sueldo}) THEN Importe ELSE 0 END) Retiro, " +
                    $"SUM(CASE WHEN Tipo IN({ajuste}) THEN Importe ELSE 0 END) Ajustes, " +
                    $"SUM(CASE WHEN Tipo IN({sueldo}) OR Tipo IN({ajuste}) THEN 0 ELSE Importe END) Extras " +
                    "FROM dbEmpleados.dbo.vw_Retiros " +
                    "WHERE Suc=@suc AND Semana BETWEEN @semana AND DATEADD(HOUR, @hora, DATEADD(DAY, 6, @semana)) " +
                    $"AND Tipo NOT IN({noEntran}) GROUP BY Empleado";
                using (var cmd = new SqlCommand(cadena, cnn))
                {
                    cmd.Parameters.Add("@suc", SqlDbType.Int).Value = suc;
                    cmd.Parameters.Add("@semana", SqlDbType.DateTime).Value = lunes;
                    cmd.Parameters.Add("@hora", SqlDbType.Int).Value = HoraCierreSemana;
                    using (var da = new SqlDataAdapter(cmd)) { da.Fill(retiros); }
                }
            }

            var filas = new Dictionary<int, DataRow>();
            foreach (DataRow r in sp.Rows)
            {
                int id = Convert.ToInt32(Valor(r, "Id"));
                if (filas.ContainsKey(id)) continue;
                double mensual = Valor(r, "Sueldo");
                // sp_Retiros toma el sueldo con fecha <= lunes: a quien se le cargó el sueldo
                // después del lunes (altas nuevas) le da 0. En ese caso se busca aparte.
                if (mensual == 0) mensual = Sueldos.Sueldo_Mes(id, lunes.AddDays(6));
                DataRow f = dt.NewRow();
                f["Id"] = id;
                f["Nombre"] = sp.Columns.Contains("Nombre") ? r["Nombre"].ToString() : "";
                // El procedimiento trae el sueldo mensual; cobran por semana
                f["Sueldo"] = Math.Round(mensual * DiasSemana / DiasMes);
                f["Retiro"] = 0d;
                f["Descuentos"] = Valor(r, "Descuentos");
                f["Saldo_Ant"] = Valor(r, "Saldo_Ant");
                f["Ajustes"] = 0d;
                f["Extras"] = 0d;
                // Franco = valor del día
                f["Franco"] = Math.Round(mensual / DiasMes);
                dt.Rows.Add(f);
                filas[id] = f;
            }

            // Empleados que retiraron en la sucursal aunque el procedimiento no los traiga
            foreach (DataRow r in retiros.Rows)
            {
                int id = Convert.ToInt32(r["Empleado"]);
                if (!filas.TryGetValue(id, out DataRow f))
                {
                    f = dt.NewRow();
                    f["Id"] = id;
                    f["Nombre"] = r["Nombre"].ToString();
                    f["Sueldo"] = Math.Round(Sueldos.Sueldo_Mes(id, lunes.AddDays(6)) * DiasSemana / DiasMes);
                    f["Descuentos"] = 0d;
                    f["Saldo_Ant"] = 0d;
                    f["Franco"] = 0d;
                    dt.Rows.Add(f);
                    filas[id] = f;
                }
                f["Retiro"] = Valor(r, "Retiro");
                f["Ajustes"] = Valor(r, "Ajustes");
                f["Extras"] = Valor(r, "Extras");
            }

            foreach (DataRow f in dt.Rows)
            {
                f["Saldo"] = (double)f["Sueldo"] - (double)f["Retiro"] - (double)f["Descuentos"] - (double)f["Ajustes"] + (double)f["Saldo_Ant"];
            }

            dt.DefaultView.Sort = "Nombre";
            return dt.DefaultView.ToTable();
        }

        // Número de la columna, o 0 si no existe o viene vacía
        private static double Valor(DataRow r, string columna)
        {
            if (!r.Table.Columns.Contains(columna) || r[columna] == DBNull.Value) return 0;
            return Convert.ToDouble(r[columna]);
        }
    }
}
