namespace Programa1.DB.Sucursales
{
    using Programa1.Clases;
    using System;
    using System.Collections.Generic;
    using System.Data;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;

    public class Franquicia : c_Base
    {
        
        public Franquicia()
        {
            Tabla = "valor_Franquicia";
            Vista = "vw_valor_Franquicia";
        }

        public DataTable valores(string filtro = "")
        {
            var dt = new DataTable("Franquicia");
            try
            {
                dt = Datos_Vista(filtro, "*" , "fecha, id_sucursal");
            }
            catch (Exception)
            {
                dt = null;
            }
            return dt;
        }
        public DataTable impuestos(string filtro = "")
        {
            var dt = new DataTable("Franquicia");
            try
            {
                //dt = Datos_Genericos($"SELECT * FROM vw_valor_impuestos WHERE fecha BETWEEN '{fecha:yyyy-MM-dd}' AND '{fecha.AddDays(6):yyyy-MM-dd}' ORDER BY fecha, id_sucursal");
                dt = Datos_Genericos($"SELECT * FROM vw_valor_impuestos {Donde(filtro)} ORDER BY fecha, id_sucursal");
            }
            catch (Exception)
            {
                dt = null;
            }
            return dt;
        }
        public DataTable gastos(string filtro = "")
        {
            var dt = new DataTable("Franquicia");
            try
            {
                //dt = Datos_Genericos($"SELECT * FROM vw_valor_gasto WHERE fecha BETWEEN '{fecha:yyyy-MM-dd}' AND '{fecha.AddDays(6):yyyy-MM-dd}' ORDER BY fecha, id_sucursal");
                dt = Datos_Genericos($"SELECT * FROM vw_valor_gasto {Donde(filtro)} ORDER BY fecha, id_sucursal");
            }
            catch (Exception)
            {
                dt = null;
            }
            return dt;
        }

        internal DataTable cargasSociales(string filtro = "")
        {
            var dt = new DataTable("Franquicia");
            try
            {
                //dt = Datos_Genericos($"SELECT * FROM vw_valor_gasto WHERE fecha BETWEEN '{fecha:yyyy-MM-dd}' AND '{fecha.AddDays(6):yyyy-MM-dd}' ORDER BY fecha, id_sucursal");
                dt = Datos_Genericos($"SELECT * FROM vw_valor_cargassociales {Donde(filtro)} ORDER BY fecha, id_sucursal");
            }
            catch (Exception)
            {
                dt = null;
            }
            return dt;
        }

        internal DataTable devolucionEmpleados(string filtro = "")
        {
            var dt = new DataTable("Franquicia");
            try
            {
                dt = Datos_Genericos("SELECT v.Fecha, v.id_Sucursal, s.Nombre AS Sucursal, v.Importe FROM dbDatos.dbo.valor_devolucionempleado v LEFT JOIN Sucursales s ON s.id = v.id_Sucursal " + Donde(filtro) + " ORDER BY v.Fecha, v.id_Sucursal");
            }
            catch (Exception)
            {
                dt = null;
            }
            return dt;
        }

        /// <summary>
        /// Arma el WHERE con el filtro de fechas (viene de cFechas.Cadena, solo fechas generadas por el control).
        /// </summary>
        private static string Donde(string filtro)
        {
            return string.IsNullOrWhiteSpace(filtro) ? "" : "WHERE " + filtro;
        }
    }
}
