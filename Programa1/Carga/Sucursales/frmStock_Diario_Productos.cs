namespace Programa1.Carga
{
    using Programa1.DB;
    using System;
    using System.Windows.Forms;

    /// <summary>
    /// Stock diario: ver y editar los kilos de todos los productos que cargan las sucursales
    /// en Sistema-Web (tabla Stock_Diario_Productos). Se puede agregar un producto en la última
    /// fila (Fecha, Suc, Producto, Kilos), cambiar el producto o los kilos y borrar con Supr.
    /// Los totales de Stock_Diario (Carne/Pollo que muestra el inicio de la web) se recalculan solos.
    /// </summary>
    public partial class frmStock_Diario_Productos : Form
    {
        private Stock_Diario_Productos Stock;

        private const string Orden = "Fecha, Id_Sucursales, Id_Productos";

        #region " Columnas "
        private Byte c_Id;
        private Byte c_Fecha;
        private Byte c_IdSuc;
        private Byte c_IdProd;
        private Byte c_Kilos;
        private Byte c_Modificado;
        #endregion

        public frmStock_Diario_Productos()
        {
            InitializeComponent();

            int[] n = { 13, 32, 42, 43, 45, 46, 47, 112, 123 };
            grdStock.TeclasManejadas = n;

            Stock = new Stock_Diario_Productos();
            grdStock.MostrarDatos(Stock.Datos_Vista("Id=0", "*", Orden), true);

            c_Id = Convert.ToByte(grdStock.get_ColIndex("Id"));
            c_Fecha = Convert.ToByte(grdStock.get_ColIndex("Fecha"));
            c_IdSuc = Convert.ToByte(grdStock.get_ColIndex("Id_Sucursales"));
            c_IdProd = Convert.ToByte(grdStock.get_ColIndex("Id_Productos"));
            c_Kilos = Convert.ToByte(grdStock.get_ColIndex("Kilos"));
            c_Modificado = Convert.ToByte(grdStock.get_ColIndex("Modificado"));

            formato_Grilla();

            //El intercambio de columnas para estas teclas
            grdStock.AgregarTeclas(Convert.ToInt32(Keys.Multiply), c_IdProd, c_Kilos);

            Totales();
        }

        private void FrmStock_Diario_Productos_KeyUp(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Add:
                    if (e.Control)
                    {
                        e.Handled = true;
                        cSucs.Siguiente();
                    }
                    break;
                case Keys.Subtract:
                    if (e.Control)
                    {
                        e.Handled = true;
                        cSucs.Anterior();
                    }
                    break;
            }
        }

        #region "Mensaje"
        private void Mensaje(string Mensaje)
        {
            System.Media.SystemSounds.Beep.Play();
            lblMensaje.Text = Mensaje;
            tiMensaje.Start();
        }
        private void TiMensaje_Tick(object sender, EventArgs e)
        {
            lblMensaje.Text = "";
            tiMensaje.Stop();
        }
        #endregion

        private void CmdMostrar_Click(object sender, EventArgs e)
        {
            this.Cursor = Cursors.WaitCursor;

            string s = Armar_Cadena();
            grdStock.MostrarDatos(Stock.Datos_Vista(s, "*", Orden), true);
            formato_Grilla();
            Preparar_Fila_Nueva();
            Totales();
            grdStock.ActivarCelda(grdStock.Rows - 1, c_Fecha);
            grdStock.Focus();

            this.Cursor = Cursors.Default;
        }

        private string Armar_Cadena()
        {
            string s = cSucs.Cadena("Id_Sucursales");
            string f = cFecha.Cadena();

            Herramientas.Herramientas h = new Herramientas.Herramientas();

            return h.Unir(f, s);
        }

        private void formato_Grilla()
        {
            grdStock.set_ColW(c_Id, 0);
            grdStock.set_ColW(c_Fecha, 70);
            grdStock.set_ColW(c_IdSuc, 30);
            grdStock.set_ColW(c_IdSuc + 1, 120);
            grdStock.set_ColW(c_IdProd, 40);
            grdStock.set_ColW(c_IdProd + 1, 180);
            grdStock.set_ColW(c_Kilos, 80);
            grdStock.set_ColW(c_Modificado, 110);

            grdStock.Columnas[c_Kilos].Format = "N2";
            grdStock.Columnas[c_Modificado].Format = "dd/MM/yy HH:mm";
            grdStock.Columnas[c_Kilos].Style.Font = new System.Drawing.Font("Arial", 8, System.Drawing.FontStyle.Bold);

            grdStock.set_Texto(0, c_IdSuc, "Suc");
            grdStock.set_Texto(0, c_IdSuc + 1, "Sucursal");
            grdStock.set_Texto(0, c_IdProd, "Prod");
            grdStock.set_Texto(0, c_IdProd + 1, "Producto");
            grdStock.set_Texto(0, c_Kilos, "Kilos");
        }

        // Fila vacía del final: misma fecha y sucursal que la anterior (o la del filtro),
        // así se pueden cargar varios productos seguidos del mismo día
        private void Preparar_Fila_Nueva()
        {
            int f = grdStock.Rows - 1;
            if (Entero(grdStock.get_Texto(f, c_Id)) != 0) return;

            if (f > 1)
            {
                grdStock.set_Texto(f, c_Fecha, grdStock.get_Texto(f - 1, c_Fecha));
                grdStock.set_Texto(f, c_IdSuc, grdStock.get_Texto(f - 1, c_IdSuc));
                grdStock.set_Texto(f, c_IdSuc + 1, grdStock.get_Texto(f - 1, c_IdSuc + 1));
            }
            else
            {
                grdStock.set_Texto(f, c_Fecha, cFecha.fecha_Actual);
            }
        }

        // Lee un número de la grilla (0 si la celda está vacía, como en la última fila)
        private static int Entero(object o)
        {
            int.TryParse(Convert.ToString(o), out int n);
            return n;
        }

        private void Sumar(int filaInicio, int filaFin)
        {
            double k = 0;
            double p = 0;
            int c = 0;
            for (int i = filaInicio; i <= filaFin; i++)
            {
                if (Entero(grdStock.get_Texto(i, c_Id)) == 0) continue;
                double.TryParse(Convert.ToString(grdStock.get_Texto(i, c_Kilos)), out double kilos);
                if (Stock_Diario_Productos.Es_Pollo(Entero(grdStock.get_Texto(i, c_IdProd)))) p += kilos; else k += kilos;
                c++;
            }
            lblCant.Text = $"Registros: {c:N0}";
            lblTotal.Text = $"Kilos: {k + p:N2}";
            lblPollo.Text = $"Pollo: {p:N2}";
        }

        private void Totales()
        {
            Sumar(1, grdStock.Rows - 1);
        }

        private void CmdLimpiar_Click(object sender, EventArgs e)
        {
            grdStock.Rows = 1;
            grdStock.Rows = 2;
            Totales();
        }

        private void CSucs_Cambio_Seleccion(object sender, EventArgs e)
        {
            cmdMostrar.PerformClick();
        }

        private void CFecha_Cambio_Seleccion(object sender, EventArgs e)
        {
            string vFecha = cFecha.Cadena();
            cSucs.Filtro_In = $" (SELECT DISTINCT Id_Sucursales FROM Stock_Diario_Productos WHERE {vFecha})";
            cmdMostrar.PerformClick();
        }

        private bool Leer_Kilos(object a, out decimal kilos)
        {
            if (decimal.TryParse(Convert.ToString(a), out kilos) && kilos >= 0)
            {
                return true;
            }
            Mensaje("Ingrese un número de kilos válido (mayor o igual a 0).");
            grdStock.ErrorEnTxt();
            return false;
        }

        private void GrdStock_Editado(short f, short c, object a)
        {
            int id = Entero(grdStock.get_Texto(f, c_Id));
            bool nueva = id == 0 && f == grdStock.Rows - 1;

            if (!nueva && (c == c_Fecha || c == c_IdSuc))
            {
                Mensaje("La fecha y la sucursal no se cambian: borre el registro y cárguelo de nuevo.");
                grdStock.ErrorEnTxt();
                return;
            }

            if (c == c_Fecha)
            {
                if (!DateTime.TryParse(Convert.ToString(a), out DateTime df))
                {
                    Mensaje("Ingrese una fecha válida.");
                    grdStock.ErrorEnTxt();
                }
                else if (Stock.Fecha_Cerrada(df))
                {
                    Mensaje("La fecha ingresada se encuentra cerrada.");
                    grdStock.ErrorEnTxt();
                }
                else
                {
                    Stock.Fecha = df;
                    grdStock.set_Texto(f, c, df);
                    grdStock.ActivarCelda(f, c_IdSuc);
                }
            }
            else if (c == c_IdSuc)
            {
                Stock.Sucursal.ID = Entero(a);
                if (Stock.Sucursal.Existe() == false)
                {
                    Mensaje("No se encontró la sucursal " + Convert.ToString(a));
                    grdStock.ErrorEnTxt();
                }
                else
                {
                    grdStock.set_Texto(f, c, Stock.Sucursal.ID);
                    grdStock.set_Texto(f, c + 1, Stock.Sucursal.Nombre);
                    grdStock.ActivarCelda(f, c_IdProd);
                }
            }
            else if (c == c_IdProd)
            {
                int idProd = Entero(a);
                Productos prod = new Productos { ID = idProd };
                if (idProd == 0 || prod.Existe() == false)
                {
                    Mensaje("No se encontró el producto " + Convert.ToString(a));
                    grdStock.ErrorEnTxt();
                    return;
                }

                if (nueva)
                {
                    Stock.Fecha = Convert.ToDateTime(grdStock.get_Texto(f, c_Fecha));
                    Stock.Sucursal.ID = Entero(grdStock.get_Texto(f, c_IdSuc));
                }
                if (Stock.Existe_Dato(idProd, id))
                {
                    Mensaje("Ese producto ya está cargado para esa fecha y sucursal.");
                    grdStock.ErrorEnTxt();
                    return;
                }

                if (!nueva)
                {
                    if (Stock.Fecha_Cerrada(Stock.Fecha))
                    {
                        Mensaje("La fecha ingresada se encuentra cerrada.");
                        return;
                    }
                    if (!Stock.Actualizar_Producto(id, idProd)) return;
                    grdStock.set_Texto(f, c_Modificado, DateTime.Now);
                }

                Stock.Producto.ID = idProd;
                grdStock.set_Texto(f, c, idProd);
                grdStock.set_Texto(f, c + 1, prod.Nombre);
                grdStock.ActivarCelda(f, c_Kilos);
                Totales();
            }
            else if (c == c_Kilos)
            {
                if (!Leer_Kilos(a, out decimal kilos)) return;

                if (nueva)
                {
                    // Fila nueva: se graba al completar los kilos
                    Stock.Fecha = Convert.ToDateTime(grdStock.get_Texto(f, c_Fecha));
                    Stock.Sucursal.ID = Entero(grdStock.get_Texto(f, c_IdSuc));
                    Stock.Producto.ID = Entero(grdStock.get_Texto(f, c_IdProd));

                    if (Stock.Sucursal.ID == 0 || Stock.Producto.ID == 0)
                    {
                        Mensaje("Complete la sucursal y el producto antes de los kilos.");
                        grdStock.ActivarCelda(f, Stock.Sucursal.ID == 0 ? c_IdSuc : c_IdProd);
                        return;
                    }
                    if (Stock.Fecha_Cerrada(Stock.Fecha))
                    {
                        Mensaje("La fecha ingresada se encuentra cerrada.");
                        return;
                    }
                    if (Stock.Existe_Dato(Stock.Producto.ID, 0))
                    {
                        Mensaje("Ese producto ya está cargado para esa fecha y sucursal.");
                        grdStock.ActivarCelda(f, c_IdProd);
                        return;
                    }

                    Stock.Kilos = kilos;
                    Stock.Agregar();
                    if (Stock.ID == 0) { return; }

                    grdStock.set_Texto(f, c, kilos);
                    grdStock.set_Texto(f, c_Id, Stock.ID);
                    grdStock.set_Texto(f, c_Modificado, DateTime.Now);
                    grdStock.AgregarFila();
                    Preparar_Fila_Nueva();
                    grdStock.ActivarCelda(f + 1, c_IdProd);
                }
                else
                {
                    if (Stock.Fecha_Cerrada(Stock.Fecha))
                    {
                        Mensaje("La fecha ingresada se encuentra cerrada.");
                        return;
                    }
                    if (!Stock.Actualizar_Kilos(id, kilos)) return;

                    grdStock.set_Texto(f, c, kilos);
                    grdStock.set_Texto(f, c_Modificado, DateTime.Now);
                    grdStock.ActivarCelda(f + 1, c_Kilos);
                }
                Totales();
            }
            else
            {
                Mensaje("Esa columna no se edita.");
                grdStock.ErrorEnTxt();
            }
        }

        private void GrdStock_CambioFila(short Fila)
        {
            int i = Entero(grdStock.get_Texto(Fila, c_Id));
            if (i > 0)
            {
                Stock.Cargar_Fila(i);
            }
            else
            {
                Stock.ID = 0;
                DateTime.TryParse(Convert.ToString(grdStock.get_Texto(Fila, c_Fecha)), out DateTime df);
                Stock.Fecha = df;
                Stock.Sucursal.ID = Entero(grdStock.get_Texto(Fila, c_IdSuc));
                Stock.Producto.ID = Entero(grdStock.get_Texto(Fila, c_IdProd));
                Stock.Kilos = 0;
            }
        }

        private void GrdStock_KeyUp(object sender, short e)
        {
            switch (Convert.ToInt32(e))
            {
                case 46: //Delete
                    int id = Entero(grdStock.get_Texto(grdStock.Row, c_Id));
                    if (id != 0)
                    {
                        Stock.Cargar_Fila(id);
                        if (Stock.Fecha_Cerrada(Stock.Fecha) == false)
                        {
                            if (MessageBox.Show($"¿Esta segura/o de borrar el registro?", "Borrar", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                            {
                                if (Stock.Borrar_Registro(id))
                                {
                                    grdStock.BorrarFila(grdStock.Row);
                                    GrdStock_CambioFila(Convert.ToInt16(grdStock.Row));
                                    Totales();
                                }
                            }
                        }
                        else
                        {
                            Mensaje("La fecha ingresada se encuentra cerrada.");
                        }
                    }
                    break;
            }
        }

        private void LblCant_Click(object sender, EventArgs e)
        {
            ToolStripStatusLabel lbl = sender as ToolStripStatusLabel;
            string s = lbl.Text.Substring(lbl.Text.IndexOf(":") + 1).Trim();

            Clipboard.SetText(s);

            Mensaje($"Copiado: {s}");
        }

        private void grdStock_SeleccionCambio(int FilaInicio, int FilaFin, int ColInicio, int ColFin)
        {
            if (FilaInicio == FilaFin)
            {
                Totales();
            }
            else
            {
                Sumar(FilaInicio, FilaFin);
            }
        }
    }
}
