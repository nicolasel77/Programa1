namespace Programa1
{
    using System;
    using System.Diagnostics;
    using System.Drawing;
    using System.IO;
    using System.Threading.Tasks;
    using System.Windows.Forms;

    /// <summary>
    /// Muestra "Hay una versión nueva" en el menú cuando Nicolas publica una versión,
    /// y permite actualizar en el momento (cierra Programa1 y lo vuelve a abrir con
    /// la versión nueva usando Iniciar_Programa1.exe).
    ///
    /// Solo funciona cuando Programa1 se abrió desde Iniciar_Programa1.exe, que deja
    /// al lado del programa los archivos version.txt y lanzador.txt. Si no están
    /// (por ejemplo, corriendo desde Visual Studio), no hace nada.
    /// </summary>
    class AvisoVersion
    {
        const int MinutosEntreControles = 10;

        readonly Form formulario;
        readonly ToolStripMenuItem mnuVersionNueva;
        readonly Timer timer = new Timer();
        readonly string versionLocal;
        readonly string lanzador;
        readonly string archivoActual;
        bool controlando;

        /// <summary>
        /// Si Programa1 está instalado por el lanzador (%LOCALAPPDATA%\Programa1) pero se abrió
        /// sin pasar por él, abre Iniciar_Programa1.exe y devuelve true para que este se cierre.
        /// El lanzador abre Programa1 con "/lanzador", y en ese caso no hace nada.
        /// </summary>
        public static bool AbrirDesdeLanzador(string[] args)
        {
            try
            {
                foreach (string a in args)
                {
                    if (a.Trim().ToLower() == "/lanzador") return false;
                }
                // Evita dar vueltas si el lanzador de la red todavía es uno viejo que no pasa "/lanzador".
                if (Environment.GetEnvironmentVariable("PROGRAMA1_REDIRIGIDO") == "1") return false;

                string carpetaLocal = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programa1");
                string carpeta = Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory);
                if (!carpeta.StartsWith(carpetaLocal + "\\", StringComparison.OrdinalIgnoreCase)) return false;

                // lanzador.txt de esta carpeta o, si no está (copia vieja), de la versión vigente.
                string lanzador = Leer(Path.Combine(carpeta, "lanzador.txt"));
                if (lanzador == "")
                {
                    string actual = Leer(Path.Combine(carpetaLocal, "actual.txt"));
                    if (actual != "")
                        lanzador = Leer(Path.Combine(carpetaLocal, "Versiones", actual, "lanzador.txt"));
                }
                if (lanzador == "" || !File.Exists(lanzador)) return false;

                Environment.SetEnvironmentVariable("PROGRAMA1_REDIRIGIDO", "1");
                Process.Start(new ProcessStartInfo(lanzador)
                {
                    UseShellExecute = false, // así el lanzador (y el Programa1 que abra) heredan la variable
                    WorkingDirectory = Path.GetDirectoryName(lanzador)
                });
                return true;
            }
            catch
            {
                return false;
            }
        }

        static string Leer(string archivo)
        {
            try
            {
                return File.Exists(archivo) ? File.ReadAllText(archivo).Trim() : "";
            }
            catch
            {
                return "";
            }
        }

        public static void Iniciar(Form formulario, MenuStrip menu)
        {
            try
            {
                string carpeta = AppDomain.CurrentDomain.BaseDirectory;
                string archivoVersion = Path.Combine(carpeta, "version.txt");
                string archivoLanzador = Path.Combine(carpeta, "lanzador.txt");
                if (!File.Exists(archivoVersion) || !File.Exists(archivoLanzador)) return;

                string version = File.ReadAllText(archivoVersion).Trim();
                string lanzador = File.ReadAllText(archivoLanzador).Trim();
                if (version == "" || lanzador == "") return;

                new AvisoVersion(formulario, menu, version, lanzador);
            }
            catch
            {
                // El aviso nunca debe impedir usar el programa.
            }
        }

        AvisoVersion(Form formulario, MenuStrip menu, string versionLocal, string lanzador)
        {
            this.formulario = formulario;
            this.versionLocal = versionLocal;
            this.lanzador = lanzador;
            archivoActual = Path.Combine(Path.GetDirectoryName(lanzador), "Versiones", "actual.txt");

            mnuVersionNueva = new ToolStripMenuItem("Hay una versión nueva - Actualizar")
            {
                Alignment = ToolStripItemAlignment.Right,
                BackColor = Color.Gold,
                Font = new Font(menu.Font, FontStyle.Bold),
                Visible = false,
                ToolTipText = "Versión instalada: " + versionLocal
            };
            mnuVersionNueva.Click += MnuVersionNueva_Click;
            menu.Items.Add(mnuVersionNueva);

            timer.Interval = MinutosEntreControles * 60 * 1000;
            timer.Tick += (s, e) => Controlar();
            timer.Start();
            formulario.FormClosed += (s, e) => timer.Stop();

            Controlar();
        }

        void Controlar()
        {
            if (controlando || mnuVersionNueva.Visible) return;
            controlando = true;

            // Se lee la carpeta de red en segundo plano para no trabar la pantalla si la red está lenta.
            Task.Run(() =>
            {
                try
                {
                    return File.Exists(archivoActual) ? File.ReadAllText(archivoActual).Trim() : "";
                }
                catch
                {
                    return "";
                }
            }).ContinueWith(t =>
            {
                try
                {
                    if (formulario.IsDisposed || !formulario.IsHandleCreated) return;
                    formulario.BeginInvoke((Action)(() =>
                    {
                        controlando = false;
                        string versionRed = t.Result;
                        if (versionRed != "" && versionRed != versionLocal)
                        {
                            mnuVersionNueva.ToolTipText = "Versión instalada: " + versionLocal +
                                "\nVersión nueva: " + versionRed;
                            mnuVersionNueva.Visible = true;
                        }
                    }));
                }
                catch
                {
                    controlando = false;
                }
            });
        }

        void MnuVersionNueva_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Hay una versión nueva de Programa1.\n\n" +
                    "Se va a cerrar el programa y se abre de nuevo actualizado.\n" +
                    "Guardá lo que estés haciendo antes de seguir.\n\n¿Actualizar ahora?",
                    "Programa1", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo(lanzador, "/actualizar") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo abrir el actualizador:\n" + ex.Message +
                    "\n\nCerrá Programa1 y abrilo de nuevo desde el acceso directo.",
                    "Programa1", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            formulario.Close();
        }
    }
}
