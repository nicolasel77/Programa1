namespace Programa1.DB
{
    using Programa1.Clases;
    using System;
    using System.Data;
    using System.Data.SqlClient;
    using System.Windows.Forms;

    /// <summary>
    /// Stock diario por producto: kilos de cada producto por sucursal y fecha
    /// (tabla Stock_Diario_Productos, un registro por fecha + sucursal + producto).
    /// Lo carga la sucursal en Sistema-Web y desde Programa1 se puede ver, agregar,
    /// corregir y borrar cualquier producto. Después de cada cambio se recalculan los
    /// totales de Stock_Diario (Pollo = productos 300 a 399, Carne = el resto), igual que la API.
    /// </summary>
    public class Stock_Diario_Productos : c_Base
    {
        public Stock_Diario_Productos()
        {
            Tabla = "Stock_Diario_Productos";
            // Vista armada en línea para no depender de una vista en la base
            Vista = "(SELECT S.Id, S.Fecha, S.Id_Sucursales, Su.Nombre, S.Id_Productos, P.Nombre Producto, S.Kilos, S.Modificado " +
                    "FROM Stock_Diario_Productos S LEFT JOIN Sucursales Su ON Su.Id = S.Id_Sucursales " +
                    "LEFT JOIN Productos P ON P.Id = S.Id_Productos) AS vw_StockDiarioProductos";
            ID_Automatico = true;
        }

        // Mismo rango que Reglas:StockDiario de la API (appsettings.json)
        public const int PolloDesde = 300;
        public const int PolloHasta = 399;

        public static bool Es_Pollo(int idProducto)
        {
            return idProducto >= PolloDesde && idProducto <= PolloHasta;
        }

        public DateTime Fecha { get; set; }

        public Sucursales.Sucursales Sucursal { get; set; } = new Sucursales.Sucursales();

        public Productos Producto { get; set; } = new Productos();

        public decimal Kilos { get; set; }

        // Recalcula Carne/Pollo de Stock_Diario para @f y @s (los usa el inicio de la web)
        private const string RecalcularTotales = @"
            DECLARE @c DECIMAL(10,2), @po DECIMAL(10,2);
            SELECT @c  = ISNULL(SUM(CASE WHEN Id_Productos BETWEEN @pd AND @ph THEN 0 ELSE Kilos END), 0),
                   @po = ISNULL(SUM(CASE WHEN Id_Productos BETWEEN @pd AND @ph THEN Kilos ELSE 0 END), 0)
            FROM Stock_Diario_Productos WHERE Fecha=@f AND Id_Sucursales=@s;
            UPDATE Stock_Diario SET Carne=@c, Pollo=@po, Modificado=GETDATE() WHERE Fecha=@f AND Id_Sucursales=@s;
            IF @@ROWCOUNT = 0
                INSERT INTO Stock_Diario (Fecha, Id_Sucursales, Carne, Pollo) VALUES (@f, @s, @c, @po);";

        private static void Parametros_Pollo(SqlCommand cmd)
        {
            cmd.Parameters.Add("@pd", SqlDbType.Int).Value = PolloDesde;
            cmd.Parameters.Add("@ph", SqlDbType.Int).Value = PolloHasta;
        }

        private bool Ejecutar(SqlCommand cmd, SqlConnection cnn)
        {
            try
            {
                cnn.Open();
                cmd.ExecuteNonQuery();
                return true;
            }
            catch (Exception e)
            {
                MessageBox.Show(e.Message, "Error");
                return false;
            }
            finally
            {
                cnn.Close();
            }
        }

        /// <summary>
        /// Agrega un registro con Fecha, Sucursal, Producto y Kilos. Deja el Id nuevo en ID (0 si falla).
        /// </summary>
        public new void Agregar()
        {
            var cnn = new SqlConnection(cadCN);
            try
            {
                SqlCommand cmd = new SqlCommand(
                    "SET XACT_ABORT ON; BEGIN TRAN; " +
                    "DECLARE @id INT; " +
                    "INSERT INTO Stock_Diario_Productos (Fecha, Id_Sucursales, Id_Productos, Kilos) VALUES (@f, @s, @p, @k); " +
                    "SET @id = CAST(SCOPE_IDENTITY() AS INT); " +
                    RecalcularTotales +
                    " COMMIT; SELECT @id;", cnn);
                cmd.Parameters.Add("@f", SqlDbType.Date).Value = Fecha.Date;
                cmd.Parameters.Add("@s", SqlDbType.Int).Value = Sucursal.ID;
                cmd.Parameters.Add("@p", SqlDbType.Int).Value = Producto.ID;
                cmd.Parameters.Add("@k", SqlDbType.Decimal).Value = Kilos;
                Parametros_Pollo(cmd);

                cnn.Open();
                ID = Convert.ToInt32(cmd.ExecuteScalar());
            }
            catch (Exception e)
            {
                ID = 0;
                MessageBox.Show("No se pudo guardar el registro." + Environment.NewLine + e.Message, "Error");
            }
            finally
            {
                cnn.Close();
            }
        }

        /// <summary>
        /// Cambia los kilos de un registro y recalcula los totales del día de esa sucursal.
        /// </summary>
        public bool Actualizar_Kilos(int id, decimal kilos)
        {
            var cnn = new SqlConnection(cadCN);
            SqlCommand cmd = new SqlCommand(
                "SET XACT_ABORT ON; BEGIN TRAN; DECLARE @f DATE, @s INT; " +
                "UPDATE Stock_Diario_Productos SET Kilos=@k, Modificado=GETDATE(), @f=Fecha, @s=Id_Sucursales WHERE Id=@id; " +
                "IF @f IS NOT NULL BEGIN " + RecalcularTotales + " END; COMMIT;", cnn);
            cmd.Parameters.Add("@k", SqlDbType.Decimal).Value = kilos;
            cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
            Parametros_Pollo(cmd);
            return Ejecutar(cmd, cnn);
        }

        /// <summary>
        /// Cambia el producto de un registro (puede pasar de carne a pollo) y recalcula los totales.
        /// </summary>
        public bool Actualizar_Producto(int id, int idProducto)
        {
            var cnn = new SqlConnection(cadCN);
            SqlCommand cmd = new SqlCommand(
                "SET XACT_ABORT ON; BEGIN TRAN; DECLARE @f DATE, @s INT; " +
                "UPDATE Stock_Diario_Productos SET Id_Productos=@p, Modificado=GETDATE(), @f=Fecha, @s=Id_Sucursales WHERE Id=@id; " +
                "IF @f IS NOT NULL BEGIN " + RecalcularTotales + " END; COMMIT;", cnn);
            cmd.Parameters.Add("@p", SqlDbType.Int).Value = idProducto;
            cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
            Parametros_Pollo(cmd);
            return Ejecutar(cmd, cnn);
        }

        /// <summary>
        /// Borra un registro y recalcula los totales del día de esa sucursal.
        /// </summary>
        public bool Borrar_Registro(int id)
        {
            var cnn = new SqlConnection(cadCN);
            SqlCommand cmd = new SqlCommand(
                "SET XACT_ABORT ON; BEGIN TRAN; DECLARE @f DATE, @s INT; " +
                "SELECT @f=Fecha, @s=Id_Sucursales FROM Stock_Diario_Productos WHERE Id=@id; " +
                "DELETE FROM Stock_Diario_Productos WHERE Id=@id; " +
                "IF @f IS NOT NULL BEGIN " + RecalcularTotales + " END; COMMIT;", cnn);
            cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
            Parametros_Pollo(cmd);
            return Ejecutar(cmd, cnn);
        }

        /// <summary>
        /// True si ya hay otro registro con la misma fecha, sucursal y producto (la tabla admite uno solo).
        /// </summary>
        public bool Existe_Dato(int idProducto, int idExcluir)
        {
            var cnn = new SqlConnection(cadCN);
            try
            {
                SqlCommand cmd = new SqlCommand(
                    "SELECT COUNT(*) FROM Stock_Diario_Productos WHERE Fecha=@f AND Id_Sucursales=@s AND Id_Productos=@p AND Id<>@id", cnn);
                cmd.Parameters.Add("@f", SqlDbType.Date).Value = Fecha.Date;
                cmd.Parameters.Add("@s", SqlDbType.Int).Value = Sucursal.ID;
                cmd.Parameters.Add("@p", SqlDbType.Int).Value = idProducto;
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = idExcluir;
                cnn.Open();
                return (int)cmd.ExecuteScalar() > 0;
            }
            catch (Exception)
            {
                return false;
            }
            finally
            {
                cnn.Close();
            }
        }

        /// <summary>
        /// Carga Fecha, Sucursal, Producto y Kilos de un registro guardado.
        /// </summary>
        public void Cargar_Fila(int id)
        {
            var dt = new DataTable("Datos");
            var cnn = new SqlConnection(cadCN);
            try
            {
                SqlCommand cmd = new SqlCommand("SELECT Fecha, Id_Sucursales, Id_Productos, Kilos FROM Stock_Diario_Productos WHERE Id=@id", cnn);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                new SqlDataAdapter(cmd).Fill(dt);

                DataRow dr = dt.Rows[0];
                ID = id;
                Fecha = Convert.ToDateTime(dr["Fecha"]);
                Sucursal.ID = Convert.ToInt32(dr["Id_Sucursales"]);
                Producto.ID = Convert.ToInt32(dr["Id_Productos"]);
                Kilos = Convert.ToDecimal(dr["Kilos"]);
            }
            catch (Exception)
            {
                ID = 0;
                Fecha = DateTime.MinValue;
                Sucursal.ID = 0;
                Producto.ID = 0;
                Kilos = 0;
            }
        }
    }
}
