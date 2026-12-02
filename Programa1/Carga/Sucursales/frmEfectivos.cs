namespace Programa1.Carga.Sucursales
{
    using Programa1.DB.Sucursales;
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Data;
    using System.Drawing;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;
    using System.Windows.Forms;

    public partial class frmEfectivos : Form
    {
        Efectivos efectivos = new Efectivos();
        public frmEfectivos()
        {
            InitializeComponent();
            grdEfectivos.TeclasManejadas = new[] { (int)Keys.Delete };
        }

        private void frmEfectivos_Load(object sender, EventArgs e)
        {
            
        }

        private void Cargar() 
        {
            string filtro = cFecha.Cadena();

            if (cSuc.Valor_Actual > 0)
            {
                filtro += " AND " + cSuc.Cadena("ID_Sucursal");
            }

            grdEfectivos.MostrarDatos(efectivos.Datos_Vista(filtro, "*", "Fecha, ID_Sucursal, id"), true, true);
            if (grdEfectivos.Rows > 0)
            {
                int c_imp = grdEfectivos.get_ColIndex("Importe");
                if (c_imp > 0)
                {
                    if (grdEfectivos.Cols > 0) { grdEfectivos.Columnas[c_imp].Style.Format = "N2"; }
                    ttTotal.Text = grdEfectivos.SumarCol(grdEfectivos.get_ColIndex("Importe"), false).ToString("C1");
                    grdEfectivos.AutosizeAll();
                }
            }
        }

        private void Cargar(object sender, EventArgs e)
        {
            Cargar();
        }

        private void grdEfectivos_Editado(short f, short c, object a)
        {
            string columna = grdEfectivos.Columnas[c].Name;
            int id;
            int.TryParse(Convert.ToString(grdEfectivos.get_Texto(f, "ID")), out id);

            if (columna == "Fecha")
            {
                DateTime fecha;
                if (!DateTime.TryParse(Convert.ToString(a), out fecha))
                {
                    grdEfectivos.ErrorEnTxt();
                    return;
                }

                grdEfectivos.set_Texto(f, c, fecha);
                if (id > 0)
                {
                    Efectivos ef = new Efectivos { ID = id };
                    ef.Actualizar("Fecha", fecha);
                    grdEfectivos.ActivarCelda(f + 1, c);
                }
            }
            else if (columna == "ID_Sucursal")
            {
                int idSucursal;
                if (!int.TryParse(Convert.ToString(a), out idSucursal))
                {
                    grdEfectivos.ErrorEnTxt();
                    return;
                }

                Programa1.DB.Sucursales.Sucursales sucursal = new Programa1.DB.Sucursales.Sucursales { ID = idSucursal };
                if (!sucursal.Existe())
                {
                    MessageBox.Show("No se encontró la sucursal " + idSucursal.ToString(), "Efectivos");
                    grdEfectivos.ErrorEnTxt();
                    return;
                }

                grdEfectivos.set_Texto(f, c, idSucursal);
                grdEfectivos.set_Texto(f, "Nombre", sucursal.Nombre);
                if (id > 0)
                {
                    Efectivos ef = new Efectivos { ID = id };
                    ef.Actualizar("ID_Sucursal", idSucursal);
                    grdEfectivos.ActivarCelda(f + 1, c);
                }
            }
            else if (columna == "Importe")
            {
                decimal importe;
                if (!decimal.TryParse(Convert.ToString(a), out importe))
                {
                    grdEfectivos.ErrorEnTxt();
                    return;
                }

                grdEfectivos.set_Texto(f, c, importe);
                if (id > 0)
                {
                    Efectivos ef = new Efectivos { ID = id };
                    ef.Actualizar("Importe", importe);
                    grdEfectivos.ActivarCelda(f + 1, c);
                }
                else
                {
                    GuardarNuevo(f, importe);
                }

                ActualizarTotal();
            }
        }

        private void GuardarNuevo(short fila, decimal importe)
        {
            DateTime fecha;
            int idSucursal;
            if (!DateTime.TryParse(Convert.ToString(grdEfectivos.get_Texto(fila, "Fecha")), out fecha)
                || !int.TryParse(Convert.ToString(grdEfectivos.get_Texto(fila, "ID_Sucursal")), out idSucursal)
                || idSucursal <= 0)
            {
                MessageBox.Show("Complete la fecha y la sucursal para agregar el registro.", "Efectivos");
                grdEfectivos.ErrorEnTxt();
                return;
            }

            Efectivos nuevo = new Efectivos();
            if (!nuevo.Agregar(fecha, idSucursal, importe))
            {
                return;
            }

            grdEfectivos.set_Texto(fila, "ID", nuevo.ID);
            grdEfectivos.AgregarFila();
        }

        private void ActualizarTotal()
        {
            int columnaImporte = grdEfectivos.get_ColIndex("Importe");
            if (columnaImporte >= 0)
            {
                ttTotal.Text = grdEfectivos.SumarCol(columnaImporte, false).ToString("C1");
            }
        }

        private void grdEfectivos_KeyUp(object sender, short e)
        {
            if (e != (short)Keys.Delete)
            {
                return;
            }

            int id;
            if (!int.TryParse(Convert.ToString(grdEfectivos.get_Texto(grdEfectivos.Row, "ID")), out id) || id <= 0)
            {
                return;
            }

            if (MessageBox.Show("¿Está seguro de borrar el registro?", "Borrar", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            {
                return;
            }

            Efectivos ef = new Efectivos { ID = id };
            ef.Borrar();
            if (ef.ID != 0)
            {
                return;
            }

            grdEfectivos.BorrarFila(grdEfectivos.Row);
            ActualizarTotal();
        }
    }
}
