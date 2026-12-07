namespace Programa1.DB
{
    using System;
    using System.Data;
    using System.Data.SqlClient;
    using System.Windows.Forms;

    class Sueldos
    {
        public Sueldos()
        {

        }


        public int Id { get; set; }
        public DateTime Fecha { get; set; }
        public Empleados Empleado { get; set; } = new Empleados();
        public TipoSueldo Tipo { get; set; } = new TipoSueldo();
        public float Sueldo { get; set; }

        // Tipo de sueldo "Sueldo Mes" (dbEmpleados.dbo.TipoSueldos). Los demás (2 Adelanto, 3 Plus Feriado,
        // 10 A Prueba, 11 Baja) no son el sueldo del empleado.
        public const int TipoSueldoMes = 1;

        /// <summary>
        /// Sueldo del empleado a la fecha. Si se pasa un tipo distinto de 0 se busca ese tipo; si no, el Sueldo Mes.
        /// </summary>
        public float Buscar()
        {
            int tipo = Tipo.ID > 0 ? Tipo.ID : TipoSueldoMes;
            Sueldo = Convert.ToSingle(Sueldo_Mes(Empleado.ID, Fecha, tipo));
            return Sueldo;
        }

        /// <summary>
        /// Último sueldo del empleado con fecha hasta la indicada. Si no tiene ninguno hasta esa fecha
        /// (alta nueva a la que se le cargó el sueldo unos días después), toma el primero que tenga.
        /// </summary>
        public static double Sueldo_Mes(int empleado, DateTime hasta, int tipo = TipoSueldoMes)
        {
            const string cadena =
                "SELECT TOP 1 ISNULL(Sueldo, 0) FROM dbEmpleados.dbo.Sueldos " +
                "WHERE Empleado=@empleado AND Tipo=@tipo " +
                "ORDER BY CASE WHEN Fecha<=@hasta THEN 0 ELSE 1 END, " +
                "CASE WHEN Fecha<=@hasta THEN Fecha END DESC, Fecha";
            try
            {
                using (var cnn = new SqlConnection(Programa1.Properties.Settings.Default.dbDatosConnectionString))
                using (var cmd = new SqlCommand(cadena, cnn))
                {
                    cmd.Parameters.Add("@empleado", SqlDbType.Int).Value = empleado;
                    cmd.Parameters.Add("@tipo", SqlDbType.Int).Value = tipo;
                    cmd.Parameters.Add("@hasta", SqlDbType.DateTime).Value = hasta.Date;
                    cnn.Open();
                    object d = cmd.ExecuteScalar();
                    return d == null || d == DBNull.Value ? 0 : Convert.ToDouble(d);
                }
            }
            catch (Exception)
            {
                return 0;
            }
        }


        public DataTable Datos(string filtro = "")
        {
            var dt = new DataTable("Datos");
            var conexionSql = new SqlConnection(Programa1.Properties.Settings.Default.dbDatosConnectionString);

            if (filtro.Length > 0)
            {
                filtro = " WHERE " + filtro;
            }

            try
            {
                SqlCommand comandoSql = new SqlCommand("SELECT * FROM vw_Sueldos" + filtro, conexionSql);
                comandoSql.CommandType = CommandType.Text;

                SqlDataAdapter SqlDat = new SqlDataAdapter(comandoSql);
                SqlDat.Fill(dt);

            }
            catch (Exception)
            {
                dt = null;
            }

            return dt;
        }

        public void Actualizar()
        {
            var sql = new SqlConnection(Programa1.Properties.Settings.Default.dbDatosConnectionString);

            try
            {
                SqlCommand command =
                    new SqlCommand($"DELETE FROM  Sueldos WHERE Fecha='{Fecha:MM/dd/yyy}' AND Id_Tipo={Tipo.ID} AND Id_Empleados={Empleado.ID}", sql);
                command.CommandType = CommandType.Text;
                command.Connection = sql;
                sql.Open();

                var d = command.ExecuteNonQuery();

                command.CommandText = $"INSERT INTO Sueldos (Fecha, Id_Empleados, Id_Tipo, Sueldo) VALUES(" +
                    $"'{Fecha:MM/dd/yyy}', {Empleado.ID}, {Tipo.ID}, {Sueldo.ToString().Replace(",", ".")})";
                command.CommandType = CommandType.Text;
                command.Connection = sql;


                d = command.ExecuteNonQuery();

                sql.Close();
            }
            catch (Exception e)
            {
                MessageBox.Show(e.Message, "Error");
            }
        }

        public void Agregar()
        {
            var sql = new SqlConnection(Programa1.Properties.Settings.Default.dbDatosConnectionString);

            try
            {
                SqlCommand command =
                    new SqlCommand($"INSERT INTO Sueldos (Fecha, Id_Tipo, Id_Empleados, Sueldo) " +
                    $"VALUES('{Fecha:MM/dd/yyy}', {Tipo.ID}, {Empleado.ID}, {Sueldo.ToString().Replace(",", ".")} )", sql);
                command.CommandType = CommandType.Text;
                command.Connection = sql;
                sql.Open();

                var d = command.ExecuteNonQuery();

                sql.Close();
            }
            catch (Exception e)
            {
                MessageBox.Show(e.Message, "Error");
            }
        }

        public void Borrar()
        {
            var sql = new SqlConnection(Programa1.Properties.Settings.Default.dbDatosConnectionString);

            try
            {
                SqlCommand command = new SqlCommand("DELETE FROM Sueldos WHERE Id=" + Id, sql);
                command.CommandType = CommandType.Text;
                command.Connection = sql;
                sql.Open();

                if (Id == 0)
                {
                    command.CommandText = $"DELETE FROM Sueldos WHERE " +
                        $"Fecha='{Fecha:MM/dd/yyy}'" +
                        $" AND Id_Tipo={Tipo.ID}" +
                        $" AND Id_Empleados={Empleado.ID}";
                }

                var d = command.ExecuteNonQuery();

                Id = 0;

                sql.Close();
            }
            catch (Exception e)
            {
                MessageBox.Show(e.Message, "Error");
            }
        }
    }
}


