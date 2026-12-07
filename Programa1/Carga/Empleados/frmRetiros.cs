namespace Programa1.Carga.Empleados
{
    using Programa1.Carga.Varios;
    using Programa1.DB;
    using Programa1.DB.Sucursales;
    using System;
    using System.Data;
    using System.Drawing;
    using System.Windows.Forms;

    public partial class frmRetiros : Form
    {
        private Retiros retiros = new Retiros();

        // Resumen por empleado de la sucursal y semana (como en la web): abajo de la grilla de retiros
        private readonly ResumenRetiros resumen = new ResumenRetiros();
        private SplitContainer splitResumen;
        private DataGridView grdResumen;
        private Label lblResumen;
        private int resumenSuc = -1;
        private DateTime resumenSemana;

        public frmRetiros()
        {
            InitializeComponent();
            Armar_Resumen();
            int[] n = { 13, 32, 42, 43, 45, 46, 47, 112, 123 };
            grdRetiros.TeclasManejadas = n;

            //Cargar las semanas en el listbox lstSemanas
            Semanas sem = new Semanas();
            Herramientas.Herramientas h = new Herramientas.Herramientas();
            
            //Cargar los tipos de retiro en el listbox lstTipos
            h.Llenar_List(lstTipos, retiros.Tipo.Datos());

            //El intercambio de columnas para estas teclas
            grdRetiros.AgregarTeclas(Convert.ToInt32(Keys.Subtract), 5, 8);
            grdRetiros.AgregarTeclas(Convert.ToInt32(Keys.Add), 2, 3, 5, 8);
        }

        private void lstSemanas_SelectedIndexChanged(object sender, EventArgs e)
        {
            Cargar_Datos();
        }
        private void cSuc_Cambio_Seleccion(object sender, EventArgs e)
        {
            Cargar_Datos();
            Resumen_Desde_Filtros();
        }
        private void lstTipos_SelectedIndexChanged(object sender, EventArgs e)
        {
            Cargar_Datos();
        }
        private void lstTipos_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Middle)
            {
                // Si se hace click con el boton del medio, se limpia el filtro de tipo
                lstTipos.SelectedIndex = -1;
            }


        }

        private void grdRetiros_Editado(short f, short c, object a)
        {
            // Verificar si es la última fila (registro nuevo)
            bool esRegistroNuevo = (f == grdRetiros.Rows - 1);

            // Obtener los índices de las columnas
            byte c_Fecha = Convert.ToByte(grdRetiros.get_ColIndex("Fecha"));
            byte c_Suc = Convert.ToByte(grdRetiros.get_ColIndex("Suc"));
            byte c_Emp = Convert.ToByte(grdRetiros.get_ColIndex("Emp"));
            byte c_Nombre = Convert.ToByte(grdRetiros.get_ColIndex("Nombre"));
            byte c_Tipo = Convert.ToByte(grdRetiros.get_ColIndex("Tipo"));

            // Si es un registro nuevo y se está editando la fecha
            if (c == c_Fecha)
            {
                try
                {
                    DateTime fechaEditada = Convert.ToDateTime(a);

                    if (!esRegistroNuevo)
                    {
                        // Si no es un registro nuevo, actualizar la fecha de imputación de ese registro
                        retiros.Id = Convert.ToInt32(grdRetiros.get_Texto(f, 0));
                        retiros.Sucursal.ID = c_Suc;
                        retiros.Empleado.ID = c_Emp;
                        retiros.Tipo.ID = c_Tipo;
                        retiros.Importe = Convert.ToSingle(grdRetiros.get_Texto(f, grdRetiros.get_ColIndex("Importe")));
                        retiros.Fecha = fechaEditada;
                        retiros.Fecha_Imputacion = fechaEditada;
                        retiros.Actualizar();
                    }

                    // Escribir el texto en la grilla
                    grdRetiros.set_Texto(f, c, a);

                    if (esRegistroNuevo)
                    {
                        // Activar la celda de la columna Suc en la fila actual
                        grdRetiros.ActivarCelda(f, c_Suc);
                    }
                    else
                    {
                        // Activar la celda de la columna Suc en la fila actual
                        grdRetiros.ActivarCelda(f + 1, c);

                    }
                }
                catch (Exception)
                {
                    // Manejar error de conversión de fecha
                    MessageBox.Show("Formato de fecha inválido.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    grdRetiros.ErrorEnTxt();
                }
            }
            // Si la columna editada es Suc
            else if (c == c_Suc)
            {
                try
                {
                    int sucId = Convert.ToInt32(a);
                    if (sucId < 1000)
                    {

                        Sucursales sucursal = new Sucursales();
                        sucursal.ID = sucId;

                        if (sucursal.Existe())
                        {
                            // Escribir el valor en la grilla
                            grdRetiros.set_Texto(f, c, a);
                            Resumen_Desde_Fila(f);

                            // Activar la celda de la columna Emp
                            grdRetiros.ActivarCelda(f, c_Emp);

                            if (esRegistroNuevo)
                            {
                                // Si es un registro nuevo, buscar el primer empleado en la tabla dbEmpleados.dbo.Registro_Asistencias que tenga la sucursal seleccionada
                                Fichador fichador = new Fichador();
                                int empId = fichador.Fichadas_EnSuc(Convert.ToDateTime(grdRetiros.get_Texto(f, c_Fecha)), sucId);

                                // si se encontró un empleado, escribir su ID en la columna Emp
                                if (empId > 0)
                                {
                                    grdRetiros.set_Texto(f, c_Emp, empId);
                                    // Cargar los datos del empleado para obtener el nombre
                                    Empleados empleado = new Empleados();
                                    empleado.ID = empId;

                                    if (empleado.Existe())
                                    {
                                        // Escribir el nombre en la columna Nombre
                                        grdRetiros.set_Texto(f, c_Nombre, empleado.Nombre);
                                        // Activar la celda de la columna Tipo
                                        grdRetiros.ActivarCelda(f, c_Tipo);
                                        Mostrar_Sueldo();
                                    }
                                }
                                else
                                {
                                    MessageBox.Show($"No se encontraron empleados para la sucursal {sucId} en la fecha {grdRetiros.get_Texto(f, c_Fecha)}.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                    grdRetiros.ErrorEnTxt();
                                }

                            }
                        }
                        else
                        {
                            MessageBox.Show($"No se encontró la sucursal {sucId}.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            grdRetiros.ErrorEnTxt();
                        }
                    }
                }
                catch (Exception)
                {
                    MessageBox.Show("Formato de sucursal inválido.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    grdRetiros.ErrorEnTxt();
                }
            }
            // Si la columna editada es Emp
            else if (c == c_Emp)
            {
                try
                {
                    int empId = Convert.ToInt32(a);
                    Empleados empleado = new Empleados();
                    empleado.ID = empId;

                    if (empleado.Existe())
                    {
                        // Cargar los datos del empleado para obtener el nombre
                        empleado.Mostrar_Bajas = true;
                        var dtEmpleado = empleado.Datos($"Id={empId}");
                        if (dtEmpleado.Rows.Count > 0)
                        {
                            string nombreEmpleado = dtEmpleado.Rows[0]["Nombre"].ToString();

                            // Escribir el valor del empleado en la grilla
                            grdRetiros.set_Texto(f, c, a);

                            // Escribir el nombre en la columna Nombre
                            grdRetiros.set_Texto(f, c_Nombre, nombreEmpleado);

                            Mostrar_Sueldo();

                            // Activar la celda de la columna Tipo
                            grdRetiros.ActivarCelda(f, c_Tipo);
                        }

                    }
                    else
                    {
                        MessageBox.Show($"No se encontró el empleado {empId}.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        grdRetiros.ErrorEnTxt();
                    }
                }
                catch (Exception)
                {
                    MessageBox.Show("Formato de empleado inválido.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    grdRetiros.ErrorEnTxt();
                }
            }
            // si la columna es el tipo de retiro
            else if (c == c_Tipo)
            {
                try
                {
                    int tipoId = Convert.ToInt32(a);
                    if (retiros.Tipo.Existe(tipoId))
                    {
                        // Escribir el valor en la grilla
                        grdRetiros.set_Texto(f, c, a);

                        grdRetiros.set_Texto(f, c + 1, retiros.Tipo.Nombre);

                        // Activar la celda de la columna Importe
                        grdRetiros.ActivarCelda(f, Convert.ToByte(grdRetiros.get_ColIndex("Importe")));
                    }
                    else
                    {
                        MessageBox.Show($"No se encontró el tipo de retiro {tipoId}.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        grdRetiros.ErrorEnTxt();
                    }
                }
                catch (Exception)
                {
                    MessageBox.Show("Formato de tipo de retiro inválido.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    grdRetiros.ErrorEnTxt();
                }
            }

            // Si se está editando la columna Importe
            else if (c == grdRetiros.get_ColIndex("Importe"))
            {
                try
                {
                    // Convertir el valor a decimal y escribirlo en la grilla
                    float importe = Convert.ToSingle(a);
                    grdRetiros.set_Texto(f, c, importe);

                    int empId = Convert.ToInt32(grdRetiros.get_Texto(f, c_Emp));
                    int sucId = Convert.ToInt32(grdRetiros.get_Texto(f, c_Suc));
                    int tipoId = Convert.ToInt32(grdRetiros.get_Texto(f, c_Tipo));

                    DateTime fecha = Convert.ToDateTime(grdRetiros.get_Texto(f, c_Fecha));

                    // Si es un registro nuevo, agregar una fila repitiendo los valores de fecha y suc
                    // activar la celda de la columna empleado para continuar
                    if (esRegistroNuevo)
                    {
                        // Enviar el dato
                        retiros.Id = 0; // Asignar un ID temporal para el nuevo registro
                        retiros.Fecha = fecha;
                        retiros.Fecha_Imputacion = fecha;
                        retiros.Sucursal.ID = sucId;
                        retiros.Empleado.ID = empId;
                        retiros.Tipo.ID = tipoId;
                        retiros.Importe = importe;
                        retiros.Actualizar();

                        grdRetiros.set_Texto(f, 0, retiros.Id);

                        grdRetiros.AgregarFila();
                        grdRetiros.set_Texto(f + 1, c_Fecha, grdRetiros.get_Texto(f, c_Fecha));
                        grdRetiros.set_Texto(f + 1, c_Suc, grdRetiros.get_Texto(f, c_Suc));

                        // buscar el proximo empleado en la sucursal
                        Fichador fichador = new Fichador();
                        empId = fichador.Fichadas_EnSuc(fecha, sucId, empId);
                        if (empId > 0)
                        {
                            grdRetiros.set_Texto(f + 1, c_Emp, empId);
                            // Cargar los datos del empleado para obtener el nombre
                            Empleados empleado = new Empleados();
                            empleado.ID = empId;

                            if (empleado.Existe())
                            {
                                grdRetiros.set_Texto(f + 1, c_Nombre, empleado.Nombre);
                                grdRetiros.set_Texto(f + 1, c_Tipo, tipoId);
                                grdRetiros.set_Texto(f + 1, c_Tipo + 1, grdRetiros.get_Texto(f, c_Tipo + 1));
                                grdRetiros.ActivarCelda(f + 1, c); // Activar la celda de Importe
                            }
                        }
                        else
                        {
                            grdRetiros.ActivarCelda(f + 1, c_Emp);
                        }
                        total();
                        Resumen_Desde_Fila(f, true);
                    }
                    else
                    {
                        retiros.Id = (Convert.ToInt32(grdRetiros.get_Texto(f, 0)));
                        retiros.Fecha = fecha;
                        retiros.Fecha_Imputacion = fecha;
                        retiros.Sucursal.ID = sucId;
                        retiros.Empleado.ID = empId;
                        retiros.Tipo.ID = tipoId;
                        retiros.Importe = importe;
                        retiros.Actualizar();
                        Resumen_Desde_Fila(f, true);
                    }
                }
                catch (Exception)
                {
                    MessageBox.Show("Formato de importe inválido.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    grdRetiros.ErrorEnTxt();
                }
            }
        }

        private void cmdLimpiar_Click(object sender, EventArgs e)
        {
            grdRetiros.Rows = 1;
            grdRetiros.Rows = 2;
            total();
        }

        private void grdRetiros_KeyUp(object sender, short e)
        {
            bool esRegistroNuevo = (grdRetiros.Row == grdRetiros.Rows - 1);
            // Si se presiona F1 y es un registro nuevo, mostrar el buscador de empleados
            if (esRegistroNuevo)
            {
                if (e == 112)
                {
                    // Mostrar el buscador con empleados                            
                    frmAyuda_Generico frmAyuda = new frmAyuda_Generico {
                        Tabla = "dbEmpleados2.dbo.Empleados",
                        Vista = "dbEmpleados2.dbo.Empleados",
                        Filtro = "ISNULL(Baja, 0) = '1/1/1900'",
                    };
                    frmAyuda.ShowDialog();


                    // Obtener el ID del empleado seleccionado
                    int empId = frmAyuda.ID_Seleccionado;
                    int col_Actual = grdRetiros.Col;

                    if (empId > 0)
                    {
                        grdRetiros_Editado(Convert.ToInt16(grdRetiros.Row), Convert.ToInt16(grdRetiros.get_ColIndex("Emp")), empId);
                    }
                    grdRetiros.ActivarCelda(grdRetiros.Row, col_Actual);
                }
            }
            else
            {
                if (e == 46)
                {
                    int id = Convert.ToInt32(grdRetiros.get_Texto(grdRetiros.Row, 0));
                    if (id > 0)
                    {
                        if (MessageBox.Show($"¿Esta segura/o de borrar el registro?", "Borrar", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                        {
                            retiros.Id = id;
                            retiros.Borrar();
                            Resumen_Desde_Fila(grdRetiros.Row, true);
                            grdRetiros.BorrarFila(grdRetiros.Row);
                            grdRetiros.ActivarCelda();
                            total();
                            lblSueldo.Text = "";
                        }
                    }
                }
            }
        }

        private void grdRetiros_KeyPress(object sender, short e)
        {
            int f = grdRetiros.Row;
            bool esRegistroNuevo = (f == grdRetiros.Rows - 1);

            // si la tecla presionada es Enter y la celda activa es la última fila
            if (e == 13)
            {
                if (grdRetiros.Col == 5 || grdRetiros.Col == 8)
                {
                    SendKeys.Send("{ESC}"); // Simula el escape para salir de la celda activa
                    if (esRegistroNuevo)
                    {
                        int sucId = Convert.ToInt32(grdRetiros.get_Texto(f, grdRetiros.get_ColIndex("Suc")));
                        int empId = Convert.ToInt32(grdRetiros.get_Texto(f, grdRetiros.get_ColIndex("Emp")));

                        // Si es un registro nuevo, buscar el primer empleado en la tabla dbEmpleados.dbo.Registro_Asistencias que tenga la sucursal seleccionada
                        Fichador fichador = new Fichador();
                        empId = fichador.Fichadas_EnSuc(Convert.ToDateTime(grdRetiros.get_Texto(f, 1)), sucId, empId);

                        // si se encontró un empleado, escribir su ID en la columna Emp
                        if (empId > 0)
                        {
                            grdRetiros.set_Texto(f, 3, empId);
                            // Cargar los datos del empleado para obtener el nombre
                            Empleados empleado = new Empleados();
                            empleado.ID = empId;
                            var dtEmpleado = empleado.Datos($"Id={empId}");
                            if (dtEmpleado.Rows.Count > 0)
                            {
                                string nombreEmpleado = dtEmpleado.Rows[0]["Nombre"].ToString();
                                // Escribir el nombre en la columna Nombre
                                grdRetiros.set_Texto(f, 4, nombreEmpleado);
                                Mostrar_Sueldo();
                            }
                        }
                        else
                        {
                            MessageBox.Show($"No se encontraron empleados para la sucursal {sucId} en la fecha {grdRetiros.get_Texto(f, 1)}.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            grdRetiros.ErrorEnTxt();
                        }
                    }
                }
            }
            // tecla espacio
            else
            {
                if (e == 32)
                {
                    if (esRegistroNuevo)
                    {
                        int suc = Convert.ToInt32(grdRetiros.get_Texto(f, grdRetiros.get_ColIndex("Suc")));
                        Sucursales sucursal = new Sucursales();
                        sucursal.ID = suc;
                        sucursal.Siguiente();
                        suc = sucursal.ID;

                        grdRetiros.set_Texto(f, grdRetiros.get_ColIndex("Suc"), sucursal.ID);
                        grdRetiros.set_Texto(f, grdRetiros.get_ColIndex("Suc") + 1, sucursal.Nombre);

                        SendKeys.Send("{ENTER}"); // Simula el Enter para buscar el empleado siguiente
                    }
                }
            }
        }

        private void Cargar_Datos()
        {
            Cursor = Cursors.WaitCursor;
            

            int tipo = 0;
            if (lstTipos.SelectedIndex != -1)
            {
                Herramientas.Herramientas h = new Herramientas.Herramientas();
                tipo = h.Codigo_Seleccionado(lstTipos.Text);
            }

            string sucursal = cSuc.Cadena("Suc");

            grdRetiros.MostrarDatos(retiros.Datos_Semana(cFecha.Cadena("CAST(Semana AS DATE)"), sucursal, tipo), true, true);
            grdRetiros.AutosizeAll();
            grdRetiros.set_ColW(0, 0);
            grdRetiros.set_ColW(1, 60);
            grdRetiros.set_ColW(4, 200);
            grdRetiros.set_ColW(7, 200);
            grdRetiros.set_ColW(8, 100);

            // Darle formato numero a la columna Importe y que sea negrita
            grdRetiros.Columnas[grdRetiros.get_ColIndex("Fecha")].Format = "dd/MM/yy";
            grdRetiros.Columnas[grdRetiros.get_ColIndex("Importe")].Format = "N2";
            grdRetiros.Columnas[grdRetiros.get_ColIndex("Importe")].Style.Font = new System.Drawing.Font("Arial", 9, System.Drawing.FontStyle.Bold);
            total();

            grdRetiros.ActivarCelda(grdRetiros.Rows - 1, Convert.ToByte(grdRetiros.get_ColIndex("Fecha")));

            Cursor = Cursors.Default;
        }

        private void total()
        {
            double total = 0;
            total = grdRetiros.SumarCol(8, false);
            lblTotal.Text = $"Total: {total:N2}";
        }

        private void Mostrar_Sueldo()
        {
            int empId = Convert.ToInt32(grdRetiros.get_Texto(grdRetiros.Row, grdRetiros.get_ColIndex("Emp")));
            if (empId > 0)
            {
                Sueldos sueldos = new Sueldos {
                    Empleado = new Empleados { ID = empId },
                    Fecha = Convert.ToDateTime(grdRetiros.get_Texto(grdRetiros.Row, grdRetiros.get_ColIndex("Fecha")))                    
                };
                // Siempre el Sueldo Mes: el tipo de la fila es el tipo de RETIRO (sueldo, franco, ajuste...),
                // no el tipo de sueldo; con un ajuste (10) buscaba el sueldo "A Prueba" y no traía nada.
                sueldos.Tipo.ID = Sueldos.TipoSueldoMes;
                sueldos.Buscar();

                lblSueldo.Text = ""; // Limpiar el label antes de mostrar el nuevo sueldo
                if (sueldos.Sueldo > 0)
                {
                    lblSueldo.Text = $"{grdRetiros.get_Texto(grdRetiros.Row, grdRetiros.get_ColIndex("Nombre"))} - Sueldo Mes: {sueldos.Sueldo:N2} - Sueldo Semana: {sueldos.Sueldo / 30 * 7:N2}";
                } 
            }
        }

        private void cFecha_Cambio_Seleccion(object sender, EventArgs e)
        {
            Cargar_Datos();
            Resumen_Desde_Filtros();
        }

        private void frmRetiros_Load(object sender, EventArgs e)
        {
            // La grilla de retiros arriba y el resumen abajo
            if (splitResumen.Height > 200)
            {
                splitResumen.SplitterDistance = splitResumen.Height * 55 / 100;
            }
        }

        // ---------- Resumen por empleado ----------

        private void Armar_Resumen()
        {
            splitResumen = new SplitContainer
            {
                Orientation = Orientation.Horizontal,
                Dock = DockStyle.Fill,
                SplitterWidth = 8
            };

            // La grilla de retiros pasa al panel de arriba
            splitContainer1.Panel1.Controls.Remove(grdRetiros);
            grdRetiros.Dock = DockStyle.Fill;
            splitResumen.Panel1.Controls.Add(grdRetiros);

            grdResumen = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                Font = new Font("Segoe UI", 10F)
            };
            Estilo_Resumen();
            grdResumen.CellFormatting += grdResumen_CellFormatting;

            lblResumen = new Label
            {
                Dock = DockStyle.Top,
                Height = 28,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI Semibold", 10.5F),
                ForeColor = ColTexto,
                BackColor = ColFondo,
                Padding = new Padding(6, 0, 0, 0),
                Text = "Resumen: elegí una sucursal o cargá un retiro"
            };

            // Primero el que llena y después el de arriba, para que el título quede encima
            splitResumen.Panel2.Controls.Add(grdResumen);
            splitResumen.Panel2.Controls.Add(lblResumen);

            splitContainer1.Panel1.Controls.Add(splitResumen);
            splitResumen.BringToFront(); // la barra de totales queda abajo

            grdRetiros.CambioFila += new Grilla2.SpeedGrilla.CambioFilaEventHandler(grdRetiros_CambioFila);
        }

        private void grdRetiros_CambioFila(short Fila)
        {
            Resumen_Desde_Fila(Fila);
        }

        // Si hay una sola sucursal elegida, el resumen de esa sucursal y la semana elegida
        private void Resumen_Desde_Filtros()
        {
            if (cSuc.Cantidad_Seleccionada() == 1 && cSuc.Valor_Actual > 0)
            {
                Mostrar_Resumen(cSuc.Valor_Actual, cFecha.fecha_Actual);
            }
        }

        // El resumen de la sucursal y semana de la fila de retiros (la que se está cargando o mirando)
        private void Resumen_Desde_Fila(int f, bool forzar = false)
        {
            if (f < 1 || f >= grdRetiros.Rows) return;
            int.TryParse(Convert.ToString(grdRetiros.get_Texto(f, grdRetiros.get_ColIndex("Suc"))), out int suc);
            if (suc <= 0) return;
            if (!DateTime.TryParse(Convert.ToString(grdRetiros.get_Texto(f, grdRetiros.get_ColIndex("Fecha"))), out DateTime fecha))
            {
                fecha = cFecha.fecha_Actual;
            }
            Mostrar_Resumen(suc, fecha, forzar);
        }

        private void Mostrar_Resumen(int suc, DateTime fecha, bool forzar = false)
        {
            DateTime lunes = ResumenRetiros.Lunes(fecha);
            if (!forzar && suc == resumenSuc && lunes == resumenSemana) return;

            Cursor = Cursors.WaitCursor;
            try
            {
                DataTable dt = resumen.Datos(suc, lunes);
                resumenSuc = suc;
                resumenSemana = lunes;

                grdResumen.DataSource = dt;
                grdResumen.Columns["Id"].Visible = false;
                grdResumen.Columns["Nombre"].FillWeight = 220;
                grdResumen.Columns["Sueldo"].HeaderText = "Sueldo sem.";
                grdResumen.Columns["Retiro"].HeaderText = "Ret. sueldo";
                grdResumen.Columns["Saldo_Ant"].HeaderText = "Saldo ant.";
                grdResumen.Columns["Descuentos"].HeaderText = "Desc.";
                grdResumen.Columns["Ajustes"].HeaderText = "Ajustes";
                grdResumen.Columns["Franco"].HeaderText = "Valor franco";
                foreach (DataGridViewColumn col in grdResumen.Columns)
                {
                    if (col.ValueType == typeof(double))
                    {
                        col.DefaultCellStyle.Format = "N0";
                        col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    }
                }
                grdResumen.Columns["Nombre"].HeaderText = "Empleado";
                grdResumen.Columns["Nombre"].DefaultCellStyle.Font = new Font("Segoe UI Semibold", 10F);
                grdResumen.Columns["Saldo"].DefaultCellStyle.Font = new Font("Segoe UI Semibold", 10F);

                double saldo = 0;
                foreach (DataRow r in dt.Rows) saldo += (double)r["Saldo"];
                lblResumen.Text = $"Resumen sucursal {suc} - Semana del {lunes:dd/MM/yy} - Saldo total: {saldo:N0}   (los ajustes entran en el saldo; los extras no)";
            }
            catch (Exception ex)
            {
                grdResumen.DataSource = null;
                lblResumen.Text = $"No se pudo cargar el resumen de la sucursal {suc}: {ex.Message}";
            }
            Cursor = Cursors.Default;
        }

        // Paleta suave (pastel) para el resumen
        private static readonly Color ColFondo = Color.FromArgb(250, 248, 245);
        private static readonly Color ColTexto = Color.FromArgb(60, 60, 64);
        private static readonly Color ColTextoSuave = Color.FromArgb(125, 122, 118);
        private static readonly Color ColLinea = Color.FromArgb(236, 232, 226);
        private static readonly Color ColSeleccion = Color.FromArgb(238, 234, 228);
        // Saldo: negativo rosado, positivo verde agua, cero celeste (mismo criterio que el programa Retiros, en pastel)
        private static readonly Color FondoNegativo = Color.FromArgb(253, 236, 236);
        private static readonly Color FondoPositivo = Color.FromArgb(234, 246, 238);
        private static readonly Color FondoCero = Color.FromArgb(234, 242, 251);
        private static readonly Color TextoNegativo = Color.FromArgb(184, 72, 72);
        private static readonly Color TextoPositivo = Color.FromArgb(60, 130, 90);
        private static readonly Color TextoCero = Color.FromArgb(70, 110, 160);

        private void Estilo_Resumen()
        {
            var g = grdResumen;
            g.BackgroundColor = Color.White;
            g.BorderStyle = BorderStyle.None;
            g.GridColor = ColLinea;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = 32;
            g.ColumnHeadersDefaultCellStyle.BackColor = ColFondo;
            g.ColumnHeadersDefaultCellStyle.ForeColor = ColTextoSuave;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = ColFondo;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F);
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
            g.RowTemplate.Height = 28;
            g.DefaultCellStyle.ForeColor = ColTexto;
            g.DefaultCellStyle.BackColor = Color.White;
            g.DefaultCellStyle.SelectionBackColor = ColSeleccion;
            g.DefaultCellStyle.SelectionForeColor = ColTexto;
            g.DefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
        }

        // Fila con un tinte pastel según el saldo y el saldo en un tono más marcado
        private void grdResumen_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || !grdResumen.Columns.Contains("Saldo")) return;
            object v = grdResumen.Rows[e.RowIndex].Cells["Saldo"].Value;
            double saldo = v == null || v == DBNull.Value ? 0 : Convert.ToDouble(v);
            Color fondo = saldo < 0 ? FondoNegativo : saldo > 0 ? FondoPositivo : FondoCero;
            e.CellStyle.BackColor = fondo;
            e.CellStyle.SelectionBackColor = Color.FromArgb(fondo.R - 12, fondo.G - 12, fondo.B - 12);
            if (grdResumen.Columns[e.ColumnIndex].Name == "Saldo")
            {
                Color texto = saldo < 0 ? TextoNegativo : saldo > 0 ? TextoPositivo : TextoCero;
                e.CellStyle.ForeColor = texto;
                e.CellStyle.SelectionForeColor = texto;
            }
        }
    }
}
