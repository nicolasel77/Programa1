using Programa1.Clases;
using System;
using System.Collections.Generic;
using System.Data;

namespace Programa1.DB.Varios
{
    /// <summary>
    /// Capital de trabajo semanal. Los renglones salen de la tabla CTrabajo:
    /// Tipo 0 Activos, 1 Pasivos, 2 y 3 Resultado, 4 Inversión externa (retiros menos aportes).
    /// Los renglones con Multiplicador = 0 están deshabilitados y no se calculan.
    /// </summary>
    public class Capital_Trabajo : c_Base
    {
        public const string RESULTADO = "Resultado";
        public const string DIF_CAPITAL = "Dif Capital Ant";
        public const string DIFERENCIA = "Diferencia";

        public Capital_Trabajo()
        {
            Tabla = "CTrabajo";
            Vista = "CTrabajo";
        }

        /// <summary>Totales de una semana, sin comparar con la anterior.</summary>
        public class Resumen
        {
            public DateTime Semana { get; set; }
            public double Activos { get; set; }
            public double Pasivos { get; set; }
            public double Resultado { get; set; }
            public double Inversion { get; set; }
            public double Capital => Activos - Pasivos;

            /// <summary>Renglones que no se pudieron calcular. Si hay alguno, los totales no son confiables.</summary>
            public List<string> Errores { get; } = new List<string>();

            /// <summary>
            /// Lo que el resultado no explica de la variación del capital. Con todo bien cargado da cerca de 0.
            /// </summary>
            public double Diferencia(Resumen anterior)
            {
                return Resultado - (Capital - anterior.Capital) - Inversion;
            }
        }

        /// <summary>Lo que muestra la pantalla para una semana.</summary>
        public class Detalle
        {
            public DataTable Activos { get; set; }
            public DataTable Pasivos { get; set; }
            public DataTable Resultado { get; set; }
            public Resumen Actual { get; set; }
            public Resumen Anterior { get; set; }
        }

        /// <summary>Semanas terminadas, de la más nueva a la más vieja.</summary>
        public DataTable Semanas_Terminadas()
        {
            return new Semanas().Datos_Vista($"Semana<='{DateTime.Today.AddDays(-7):yyyyMMdd}'", "TOP 100 Semana", "Semana DESC");
        }

        public Detalle Calcular(DateTime semana)
        {
            Resumen actual = new Resumen { Semana = semana };
            Resumen anterior = new Resumen { Semana = semana.AddDays(-7) };

            Detalle d = new Detalle { Actual = actual, Anterior = anterior };
            d.Activos = Renglones("Tipo=0", semana, actual.Errores);
            d.Pasivos = Renglones("Tipo=1", semana, actual.Errores);
            d.Resultado = Renglones("Tipo IN(2,3)", semana, actual.Errores);
            DataTable inversion = Renglones("Tipo=4", semana, actual.Errores);

            actual.Activos = Sumar(d.Activos);
            actual.Pasivos = Sumar(d.Pasivos);
            actual.Resultado = Sumar(d.Resultado);
            actual.Inversion = Sumar(inversion);

            Capital(anterior);

            d.Resultado.Rows.Add(RESULTADO, actual.Resultado);
            d.Resultado.Rows.Add(DIF_CAPITAL, actual.Capital - anterior.Capital);
            foreach (DataRow dr in inversion.Rows)
            {
                d.Resultado.Rows.Add(dr[0], dr[1]);
            }
            d.Resultado.Rows.Add(DIFERENCIA, actual.Diferencia(anterior));

            return d;
        }

        /// <summary>Solo los totales de la semana, para la evolución.</summary>
        public Resumen Totales(DateTime semana)
        {
            Resumen r = new Resumen { Semana = semana };
            Capital(r);
            r.Resultado = Sumar(Renglones("Tipo IN(2,3)", semana, r.Errores));
            r.Inversion = Sumar(Renglones("Tipo=4", semana, r.Errores));
            return r;
        }

        private void Capital(Resumen r)
        {
            r.Activos = Sumar(Renglones("Tipo=0", r.Semana, r.Errores));
            r.Pasivos = Sumar(Renglones("Tipo=1", r.Semana, r.Errores));
        }

        private static double Sumar(DataTable dt)
        {
            double t = 0;
            foreach (DataRow dr in dt.Rows) { t += Convert.ToDouble(dr[1]); }
            return t;
        }

        private DataTable Renglones(string filtro, DateTime semana, List<string> errores)
        {
            DataTable dtDatos = new DataTable("Datos");
            dtDatos.Columns.Add("Descripcion", typeof(String));
            dtDatos.Columns.Add("Importe", typeof(Double));

            DataTable dt = Datos_Vista(filtro + " AND Multiplicador<>0", "*", "Tipo, Orden");
            if (dt == null)
            {
                errores.Add("la lista de renglones (CTrabajo)");
                return dtDatos;
            }

            Datos_Genericos dg = new Datos_Genericos();
            foreach (DataRow dr in dt.Rows)
            {
                string consulta = dr["SQL_Consulta"].ToString()
                    .Replace("{vFecha}", $"'{semana:MM/dd/yy}'")
                    .Replace("{vFechaFin}", $"'{semana.AddDays(6):MM/dd/yy}'")
                    .Replace("{vFecha+7}", $"'{semana.AddDays(7):MM/dd/yy}'");

                DataTable dtg = dg.Datos(consulta);

                //  Una consulta que falla no es lo mismo que un importe en 0: se avisa en pantalla.
                if (dtg == null)
                {
                    errores.Add($"{dr["Texto"]} ({semana:dd/MM/yy})");
                    continue;
                }
                if (dtg.Rows.Count == 0 || dtg.Rows[0][0] == DBNull.Value) { continue; }

                double importe = Convert.ToDouble(dtg.Rows[0][0]) * Convert.ToDouble(dr["Multiplicador"]);
                if (importe != 0) { dtDatos.Rows.Add(dr["Texto"], importe); }
            }
            return dtDatos;
        }
    }
}
