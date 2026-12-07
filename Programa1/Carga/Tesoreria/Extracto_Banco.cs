namespace Programa1.Carga.Tesoreria
{
    using System;
    using System.Collections.Generic;
    using System.Data;
    using System.Linq;

    /// <summary>Un renglón del extracto bancario (formato Galicia: Fecha; Descripción; Origen; Débitos; Créditos; ...).</summary>
    public class Movimiento_Banco
    {
        public int Fila;
        /// <summary>Null en los renglones de continuación (sin fecha), que completan la descripción del anterior.</summary>
        public DateTime? Fecha;
        public string Descripcion = "";
        public string Origen = "";
        public decimal Debito;
        public decimal Credito;
        public string Grupo = "";
        public string Concepto = "";
        public string Terminal = "";
        public string Observaciones = "";
        public string Comprobante = "";
        public string Leyenda1 = "";
        public string Leyenda2 = "";
        public string Leyenda3 = "";
        public string Leyenda4 = "";
        public string Tipo_Movimiento = "";
        public decimal? Saldo;

        /// <summary>
        /// Valores que recibe el formato de descripción de créditos ({0} a {9}), en el mismo orden que antes:
        /// Descripción, Origen, Débitos, Créditos, Grupo, Concepto, Terminal, Observaciones, Comprobante, Leyenda 1.
        /// </summary>
        public object[] Campos_Formato()
        {
            return new object[] { Descripcion, Origen, Debito, Credito, Grupo, Concepto, Terminal, Observaciones, Comprobante, Leyenda1 };
        }
    }

    /// <summary>
    /// Lee el extracto del banco (CSV o Excel) buscando las columnas por título, sin importar
    /// mayúsculas, acentos, espacios alrededor, codificación del archivo (UTF-8 o ANSI) ni renglones vacíos.
    /// </summary>
    public static class Extracto_Banco
    {
        /// <summary>Cuántas filas se revisan como máximo para encontrar los títulos.</summary>
        private const int Filas_Busqueda = 30;

        // Títulos aceptados para cada columna (separados por |, se comparan sin acentos ni mayúsculas)
        private const string T_Fecha = "Fecha";
        private const string T_Descripcion = "Descripción|Concepto";
        private const string T_Origen = "Origen";
        private const string T_Debitos = "Débitos|Débito|Debe";
        private const string T_Creditos = "Créditos|Crédito|Haber";
        private const string T_Grupo = "Grupo de Conceptos";
        private const string T_Concepto = "Concepto";
        private const string T_Terminal = "Número de Terminal";
        private const string T_Observaciones = "Observaciones Cliente";
        private const string T_Comprobante = "Número de Comprobante";
        private const string T_Leyenda1 = "Leyendas Adicionales1|Leyendas Adicionales 1";
        private const string T_Leyenda2 = "Leyendas Adicionales2|Leyendas Adicionales 2";
        private const string T_Leyenda3 = "Leyendas Adicionales3|Leyendas Adicionales 3";
        private const string T_Leyenda4 = "Leyendas Adicionales4|Leyendas Adicionales 4";
        private const string T_Tipo = "Tipo de Movimiento";
        private const string T_Saldo = "Saldo";

        /// <summary>
        /// Lee los movimientos. Si falta alguna columna obligatoria (Fecha, Descripción, Débitos, Créditos)
        /// lanza una excepción con un mensaje claro.
        /// </summary>
        public static List<Movimiento_Banco> Leer(Archivo_Tarjetas a)
        {
            int filaTitulos = Buscar_Titulos(a);
            if (filaTitulos == 0)
            {
                throw new InvalidOperationException(
                    $"No encontré la fila de títulos (Fecha, Descripción, Débitos, Créditos) en las primeras {Filas_Busqueda} filas del archivo.");
            }

            int cFecha = Lector_Tarjetas.Columna(a, filaTitulos, T_Fecha);
            int cDescripcion = Lector_Tarjetas.Columna(a, filaTitulos, T_Descripcion);
            int cDebitos = Lector_Tarjetas.Columna(a, filaTitulos, T_Debitos);
            int cCreditos = Lector_Tarjetas.Columna(a, filaTitulos, T_Creditos);
            int cOrigen = Lector_Tarjetas.Columna(a, filaTitulos, T_Origen);
            int cGrupo = Lector_Tarjetas.Columna(a, filaTitulos, T_Grupo);
            int cConcepto = Lector_Tarjetas.Columna(a, filaTitulos, T_Concepto);
            int cTerminal = Lector_Tarjetas.Columna(a, filaTitulos, T_Terminal);
            int cObservaciones = Lector_Tarjetas.Columna(a, filaTitulos, T_Observaciones);
            int cComprobante = Lector_Tarjetas.Columna(a, filaTitulos, T_Comprobante);
            int cLeyenda1 = Lector_Tarjetas.Columna(a, filaTitulos, T_Leyenda1);
            int cLeyenda2 = Lector_Tarjetas.Columna(a, filaTitulos, T_Leyenda2);
            int cLeyenda3 = Lector_Tarjetas.Columna(a, filaTitulos, T_Leyenda3);
            int cLeyenda4 = Lector_Tarjetas.Columna(a, filaTitulos, T_Leyenda4);
            int cTipo = Lector_Tarjetas.Columna(a, filaTitulos, T_Tipo);
            int cSaldo = Lector_Tarjetas.Columna(a, filaTitulos, T_Saldo);

            // Si "Concepto" es la misma columna que la descripción (bancos sin "Descripción"), no se repite
            if (cConcepto == cDescripcion) { cConcepto = -1; }

            var lista = new List<Movimiento_Banco>();
            for (int fila = filaTitulos + 1; fila <= a.Filas.Count; fila++)
            {
                if (Fila_Vacia(a.Filas[fila - 1])) { continue; }

                var m = new Movimiento_Banco { Fila = fila };

                DateTime fecha;
                // Las fechas viejas (antes de 2020) son basura de Excel: se toman como renglón sin fecha
                if (Lector_Tarjetas.A_Fecha(a.Celda(fila, cFecha), out fecha) && fecha.Year >= 2020) { m.Fecha = fecha.Date; }

                m.Descripcion = Texto(a, fila, cDescripcion);
                m.Origen = Texto(a, fila, cOrigen);
                m.Debito = Importe(a, fila, cDebitos);
                m.Credito = Importe(a, fila, cCreditos);
                m.Grupo = Texto(a, fila, cGrupo);
                m.Concepto = Texto(a, fila, cConcepto);
                m.Terminal = Texto(a, fila, cTerminal);
                m.Observaciones = Texto(a, fila, cObservaciones);
                m.Comprobante = Texto(a, fila, cComprobante);
                m.Leyenda1 = Texto(a, fila, cLeyenda1);
                m.Leyenda2 = Texto(a, fila, cLeyenda2);
                m.Leyenda3 = Texto(a, fila, cLeyenda3);
                m.Leyenda4 = Texto(a, fila, cLeyenda4);
                m.Tipo_Movimiento = Texto(a, fila, cTipo);

                decimal saldo;
                if (cSaldo >= 0 && Lector_Tarjetas.A_Importe(a.Celda(fila, cSaldo), false, out saldo)) { m.Saldo = saldo; }

                lista.Add(m);
            }
            return lista;
        }

        /// <summary>Primera fila (desde 1) que tiene los títulos Fecha, Descripción, Débitos y Créditos; 0 si no hay.</summary>
        private static int Buscar_Titulos(Archivo_Tarjetas a)
        {
            int ultima = Math.Min(a.Filas.Count, Filas_Busqueda);
            for (int fila = 1; fila <= ultima; fila++)
            {
                if (Lector_Tarjetas.Columna(a, fila, T_Fecha) >= 0
                    && Lector_Tarjetas.Columna(a, fila, T_Descripcion) >= 0
                    && Lector_Tarjetas.Columna(a, fila, T_Debitos) >= 0
                    && Lector_Tarjetas.Columna(a, fila, T_Creditos) >= 0)
                {
                    return fila;
                }
            }
            return 0;
        }

        private static bool Fila_Vacia(object[] f)
        {
            foreach (object v in f)
            {
                if (Lector_Tarjetas.Texto(v).Length > 0) { return false; }
            }
            return true;
        }

        private static string Texto(Archivo_Tarjetas a, int fila, int col)
        {
            return col < 0 ? "" : Lector_Tarjetas.Texto(a.Celda(fila, col));
        }

        /// <summary>Importe de la celda. Vacío o " - " (como pone el banco cuando no hay importe) es 0.</summary>
        private static decimal Importe(Archivo_Tarjetas a, int fila, int col)
        {
            decimal d;
            if (col < 0 || !Lector_Tarjetas.A_Importe(a.Celda(fila, col), false, out d)) { return 0; }
            return d;
        }

        #region " Agrupado "

        /// <summary>
        /// Créditos agrupados por fecha y descripción. La descripción se arma con <paramref name="formato"/>
        /// ({0} = Descripción, {1} = Origen, ... ver <see cref="Movimiento_Banco.Campos_Formato"/>); vacío = {0}.
        /// Columnas: Fecha, Descripcion, Importe.
        /// </summary>
        public static DataTable Creditos(List<Movimiento_Banco> movimientos, string formato)
        {
            if (string.IsNullOrWhiteSpace(formato)) { formato = "{0}"; }

            var dt = Tabla_Agrupada();
            var filas = new List<Tuple<DateTime, string, decimal>>();
            foreach (Movimiento_Banco m in movimientos)
            {
                if (m.Credito == 0 || !m.Fecha.HasValue) { continue; }

                string descripcion;
                try
                {
                    descripcion = string.Format(formato, m.Campos_Formato()).Trim();
                }
                catch (FormatException)
                {
                    throw new InvalidOperationException(
                        $"El formato de descripción \"{formato}\" no es válido: use {{0}} a {{9}} (0 = Descripción, 1 = Origen, 2 = Débitos, 3 = Créditos, 4 = Grupo, 5 = Concepto, 6 = Terminal, 7 = Observaciones, 8 = Comprobante, 9 = Leyenda 1).");
                }
                if (descripcion.StartsWith("transferencia pei", StringComparison.OrdinalIgnoreCase)) { descripcion = "Transferencia QR"; }

                filas.Add(Tuple.Create(m.Fecha.Value, descripcion, m.Credito));
            }
            Agrupar(dt, filas);
            return dt;
        }

        /// <summary>
        /// Débitos agrupados por fecha y descripción. Los renglones sin importe que siguen a un débito
        /// (sin un crédito en el medio) completan su descripción, como hace el banco con los textos largos.
        /// Columnas: Fecha, Descripcion, Importe.
        /// </summary>
        public static DataTable Debitos(List<Movimiento_Banco> movimientos)
        {
            var dt = Tabla_Agrupada();
            var debitos = new List<Movimiento_Banco>();
            Movimiento_Banco actual = null;
            DateTime? ultimaFecha = null;

            foreach (Movimiento_Banco m in movimientos)
            {
                if (m.Fecha.HasValue) { ultimaFecha = m.Fecha; }

                if (m.Debito != 0)
                {
                    actual = new Movimiento_Banco { Fecha = m.Fecha ?? ultimaFecha, Descripcion = m.Descripcion, Debito = m.Debito };
                    debitos.Add(actual);
                }
                else if (m.Credito != 0)
                {
                    // Un crédito corta la continuación del débito anterior
                    actual = null;
                }
                else if (actual != null && m.Descripcion.Length > 0)
                {
                    actual.Descripcion = (actual.Descripcion + " " + m.Descripcion).Trim();
                }
            }

            Agrupar(dt, debitos.Where(d => d.Fecha.HasValue)
                .Select(d => Tuple.Create(d.Fecha.Value, d.Descripcion, d.Debito)).ToList());
            return dt;
        }

        private static DataTable Tabla_Agrupada()
        {
            var dt = new DataTable();
            dt.Columns.Add("Fecha", typeof(DateTime));
            dt.Columns.Add("Descripcion", typeof(string));
            dt.Columns.Add("Importe", typeof(double));
            return dt;
        }

        private static void Agrupar(DataTable dt, List<Tuple<DateTime, string, decimal>> filas)
        {
            var grupos = filas
                .GroupBy(f => new { Fecha = f.Item1, Descripcion = f.Item2.ToUpperInvariant() })
                .Select(g => new { g.Key.Fecha, Descripcion = g.First().Item2, Importe = g.Sum(x => x.Item3) })
                .OrderBy(g => g.Fecha)
                .ThenBy(g => g.Descripcion, StringComparer.CurrentCultureIgnoreCase);

            foreach (var g in grupos)
            {
                dt.Rows.Add(g.Fecha, g.Descripcion, (double)g.Importe);
            }
        }

        #endregion

        /// <summary>Tabla con los movimientos leídos, para mostrar en la grilla de arriba.</summary>
        public static DataTable Tabla_Movimientos(List<Movimiento_Banco> movimientos)
        {
            var dt = new DataTable();
            dt.Columns.Add("Fecha", typeof(DateTime));
            dt.Columns.Add("Descripcion", typeof(string));
            dt.Columns.Add("Origen", typeof(string));
            dt.Columns.Add("Debitos", typeof(double));
            dt.Columns.Add("Creditos", typeof(double));
            dt.Columns.Add("Grupo", typeof(string));
            dt.Columns.Add("Concepto", typeof(string));
            dt.Columns.Add("Terminal", typeof(string));
            dt.Columns.Add("Observaciones", typeof(string));
            dt.Columns.Add("Comprobante", typeof(string));
            dt.Columns.Add("Leyenda1", typeof(string));
            dt.Columns.Add("Leyenda2", typeof(string));
            dt.Columns.Add("Leyenda3", typeof(string));
            dt.Columns.Add("Leyenda4", typeof(string));
            dt.Columns.Add("Tipo_Movimiento", typeof(string));
            dt.Columns.Add("Saldo", typeof(double));

            foreach (Movimiento_Banco m in movimientos)
            {
                dt.Rows.Add(
                    m.Fecha.HasValue ? (object)m.Fecha.Value : DBNull.Value,
                    m.Descripcion, m.Origen, (double)m.Debito, (double)m.Credito,
                    m.Grupo, m.Concepto, m.Terminal, m.Observaciones, m.Comprobante,
                    m.Leyenda1, m.Leyenda2, m.Leyenda3, m.Leyenda4, m.Tipo_Movimiento,
                    m.Saldo.HasValue ? (object)(double)m.Saldo.Value : DBNull.Value);
            }
            return dt;
        }
    }
}
