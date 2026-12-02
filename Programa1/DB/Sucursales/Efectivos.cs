namespace Programa1.DB.Sucursales
{
    using Programa1.Clases;
    using System;
    using System.Collections.Generic;
    using System.Data;
    using System.Data.SqlClient;
    using System.Linq;
    using System.Windows.Forms;
    using System.Text;
    using System.Threading.Tasks;

    public class Efectivos : c_Base
    {
        public Efectivos()
        {
            ID_Automatico = true;
            Tabla = "dbGastos.dbo.Efectivos";
            Vista = "dbDatos.dbo.vw_Efectivos";
        }

        public bool Agregar(DateTime fecha, int idSucursal, decimal importe)
        {
            using (SqlConnection sql = new SqlConnection(Programa1.Properties.Settings.Default.dbDatosConnectionString))
            using (SqlCommand command = new SqlCommand(
                "INSERT INTO dbGastos.dbo.Efectivos (Fecha, ID_Sucursal, Importe, Cargado) " +
                "OUTPUT INSERTED.ID VALUES (@Fecha, @ID_Sucursal, @Importe, 0)", sql))
            {
                command.Parameters.Add("@Fecha", SqlDbType.DateTime).Value = fecha;
                command.Parameters.Add("@ID_Sucursal", SqlDbType.Int).Value = idSucursal;
                command.Parameters.Add("@Importe", SqlDbType.Decimal).Value = importe;

                try
                {
                    sql.Open();
                    ID = Convert.ToInt32(command.ExecuteScalar());
                    return ID > 0;
                }
                catch (Exception e)
                {
                    MessageBox.Show(e.Message, "Error");
                    return false;
                }
            }
        }

        internal DataTable Agrupados()
        {
            return Datos_Vista("Cargado = 0", "ID_Sucursal, Nombre, SUM(Importe) AS Importe", "ID_Sucursal", "ID_Sucursal, Nombre");
        }

        internal DataTable SinCargar()
        {
            return Datos_Vista("Cargado = 0", "*", "ID_Sucursal, Fecha, ID");
        }
    }
}
