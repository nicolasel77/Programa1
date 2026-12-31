using Programa1.DB.Varios;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace Programa1.Carga.Varios
{
    public partial class frmCapitalDeTrabajo : Form
    {
        private const int SEMANAS_EVOLUCION = 8;

        readonly Capital_Trabajo ct = new Capital_Trabajo();

        //  Totales ya calculados desde que se abrió la pantalla, para no repetir las consultas de cada semana.
        readonly Dictionary<DateTime, Capital_Trabajo.Resumen> totales = new Dictionary<DateTime, Capital_Trabajo.Resumen>();

        //  Cambia con cada semana elegida: la evolución que quedó vieja se descarta.
        private int pedido = 0;

        public frmCapitalDeTrabajo()
        {
            InitializeComponent();
            split1.SplitterDistance = split1.Width - 100;

            Herramientas.Herramientas h = new Herramientas.Herramientas();
            h.Llenar_List(lstSemanas, ct.Semanas_Terminadas(), "dd/MM/yyy");
        }

        private async void lstSemanas_SelectedIndexChanged(object sender, System.EventArgs e)
        {
            if (lstSemanas.SelectedIndex < 0) { return; }

            DateTime semana = Convert.ToDateTime(lstSemanas.Text);
            int estePedido = ++pedido;

            this.Cursor = Cursors.WaitCursor;
            try
            {
                Mostrar(ct.Calcular(semana));
            }
            finally
            {
                this.Cursor = Cursors.Default;
            }

            await Evolucion(semana, estePedido);
        }

        private void Mostrar(Capital_Trabajo.Detalle d)
        {
            totales[d.Actual.Semana] = d.Actual;

            Llenar(grdActivos, d.Activos, true);
            Llenar(grdPasivos, d.Pasivos, true);
            Llenar(grdResultado, d.Resultado, false);

            C1.Win.C1FlexGrid.CellStyle verde = grdResultado.Styles.Add("Verde");
            C1.Win.C1FlexGrid.CellStyle rosa = grdResultado.Styles.Add("Rosa");
            verde.BackColor = Color.LightGreen;
            rosa.BackColor = Color.LightSalmon;

            for (int i = 1; i < grdResultado.Rows; i++)
            {
                if (grdResultado.get_Texto(i, 0).ToString() == Capital_Trabajo.RESULTADO)
                {
                    if (d.Actual.Resultado > 0) { grdResultado.Filas[i].Style = verde; }
                    if (d.Actual.Resultado < 0) { grdResultado.Filas[i].Style = rosa; }
                }
            }

            List<string> errores = d.Actual.Errores.Concat(d.Anterior.Errores).ToList();
            if (errores.Count > 0)
            {
                lblTotales.ForeColor = Color.Firebrick;
                lblTotales.Text = "Totales incompletos. No se pudo calcular: " + string.Join(", ", errores);
            }
            else
            {
                lblTotales.ForeColor = SystemColors.ControlText;
                lblTotales.Text = $"Capital (Activos - Pasivos): {d.Actual.Capital:C1}";
            }
        }

        private void Llenar(Grilla2.SpeedGrilla grilla, DataTable dt, bool total)
        {
            if (total) { grilla.MostrarDatos(dt, true, 1); } else { grilla.MostrarDatos(dt, true, false); }
            grilla.set_ColW(0, 200);
            grilla.set_ColW(1, 100);
            grilla.Columnas[1].Format = "N1";
        }

        /// <summary>
        /// Capital, resultado y diferencia acumulada de las últimas semanas, en millones.
        /// La diferencia de una sola semana tiene mucho ruido por la fecha en que se carga cada cosa.
        /// </summary>
        private async Task Evolucion(DateTime semana, int estePedido)
        {
            lblEvolucion.ForeColor = SystemColors.ControlText;
            lblEvolucion.Text = "Evolución: calculando...";

            //  Una semana más que las que se muestran, para la variación del capital de la primera.
            List<Capital_Trabajo.Resumen> semanas = new List<Capital_Trabajo.Resumen>();
            try
            {
                for (int i = SEMANAS_EVOLUCION; i >= 0; i--)
                {
                    DateTime f = semana.AddDays(-7 * i);
                    if (!totales.TryGetValue(f, out Capital_Trabajo.Resumen r))
                    {
                        r = await Task.Run(() => ct.Totales(f));
                        if (IsDisposed) { return; }
                        if (r.Errores.Count == 0) { totales[f] = r; }
                    }
                    if (estePedido != pedido) { return; }
                    semanas.Add(r);
                }
            }
            catch (Exception er)
            {
                if (!IsDisposed && estePedido == pedido) { Avisar_Evolucion(er.Message); }
                return;
            }

            string[] errores = semanas.SelectMany(s => s.Errores).ToArray();
            if (errores.Length > 0)
            {
                Avisar_Evolucion("no se pudo calcular " + string.Join(", ", errores));
                return;
            }

            const double MILLON = 1000000;
            DataTable dt = new DataTable("Datos");
            dt.Columns.Add("Semana", typeof(string));
            dt.Columns.Add("Capital", typeof(double));
            dt.Columns.Add("Resultado", typeof(double));
            dt.Columns.Add("Diferencia", typeof(double));
            dt.Columns.Add("Dif. Acum.", typeof(double));

            Series capital = chEvolucion.Series["Capital"];
            Series resultado = chEvolucion.Series["Resultado"];
            capital.Points.Clear();
            resultado.Points.Clear();

            double acumulada = 0;
            for (int i = 1; i < semanas.Count; i++)
            {
                Capital_Trabajo.Resumen s = semanas[i];
                double diferencia = s.Diferencia(semanas[i - 1]);
                acumulada += diferencia;

                string nombre = s.Semana.ToString("dd/MM");
                dt.Rows.Add(nombre, s.Capital / MILLON, s.Resultado / MILLON, diferencia / MILLON, acumulada / MILLON);

                capital.Points.AddXY(nombre, s.Capital / MILLON);
                int p = resultado.Points.AddXY(nombre, s.Resultado / MILLON);
                resultado.Points[p].Color = s.Resultado < 0 ? Color.LightSalmon : Color.LightGreen;
            }

            grdEvolucion.MostrarDatos(dt, true, false);
            grdEvolucion.set_ColW(0, 60);
            for (int c = 1; c < dt.Columns.Count; c++)
            {
                grdEvolucion.set_ColW(c, 75);
                grdEvolucion.Columnas[c].Format = "N1";
            }

            lblEvolucion.Text = $"Últimas {SEMANAS_EVOLUCION} semanas (en millones)";
        }

        private void Avisar_Evolucion(string mensaje)
        {
            chEvolucion.Series["Capital"].Points.Clear();
            chEvolucion.Series["Resultado"].Points.Clear();
            grdEvolucion.Rows = 1;
            lblEvolucion.ForeColor = Color.Firebrick;
            lblEvolucion.Text = "Evolución: " + mensaje;
        }
    }
}
