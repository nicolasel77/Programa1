using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Lanzador
{
    /// <summary>
    /// Iniciar_Programa1.exe
    ///
    /// Vive en la carpeta compartida de la red, al lado de la carpeta "Versiones".
    /// Cada usuario abre Programa1 desde este lanzador. El lanzador copia la versión
    /// publicada a una carpeta local de la PC (%LOCALAPPDATA%\Programa1\App) y abre
    /// Programa1 desde ahí, así la carpeta de la red nunca queda bloqueada.
    ///
    /// Carpeta de red:
    ///   Iniciar_Programa1.exe
    ///   Versiones\actual.txt          nombre de la versión vigente (lo escribe Publicar_Programa1)
    ///   Versiones\2026-12-02_101530\  la versión completa (Programa1.exe, dlls, config...)
    ///
    /// Parámetros:
    ///   /actualizar   actualiza sin preguntar (lo usa Programa1 desde el aviso de versión nueva)
    /// </summary>
    static class Program
    {
        public const string NombreExe = "Programa1.exe";
        public const string ArchivoVersion = "version.txt";
        public const string ArchivoLanzador = "lanzador.txt";
        public const string ArchivoNovedades = "novedades.txt";
        const string Titulo = "Programa1";

        static string CarpetaLocal => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programa1");
        static string CarpetaApp => Path.Combine(CarpetaLocal, "App");
        static string CarpetaNueva => Path.Combine(CarpetaLocal, "App_nueva");
        static string CarpetaVieja => Path.Combine(CarpetaLocal, "App_vieja");
        static string ExeLocal => Path.Combine(CarpetaApp, NombreExe);

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool sinPreguntar = false;
            foreach (string a in args)
            {
                if (a.Trim().ToLower() == "/actualizar") sinPreguntar = true;
            }

            string carpetaVersiones = Path.Combine(
                Path.GetDirectoryName(Application.ExecutablePath), "Versiones");

            string versionRed = LeerTexto(Path.Combine(carpetaVersiones, "actual.txt"));
            string versionLocal = LeerTexto(Path.Combine(CarpetaApp, ArchivoVersion));
            bool hayLocal = File.Exists(ExeLocal);

            if (versionRed == "" || !Directory.Exists(Path.Combine(carpetaVersiones, versionRed)))
            {
                // No se puede leer la carpeta de la red (o todavía no hay nada publicado).
                if (hayLocal)
                {
                    Abrir();
                }
                else
                {
                    MessageBox.Show("No se encontró ninguna versión de Programa1 para instalar.\n\n" +
                        "Carpeta buscada:\n" + carpetaVersiones + "\n\n" +
                        "Revisá que la PC esté conectada a la red y avisale a Nicolas.",
                        Titulo, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return;
            }

            if (hayLocal && versionLocal == versionRed)
            {
                Abrir();
                return;
            }

            if (hayLocal && !sinPreguntar)
            {
                string novedades = LeerTexto(Path.Combine(carpetaVersiones, versionRed, ArchivoNovedades));
                string texto = "Hay una versión nueva de Programa1 (" + versionRed + ").";
                if (novedades != "") texto += "\n\nNovedades:\n" + novedades;
                texto += "\n\n¿Querés actualizar ahora? Tarda unos segundos.\n" +
                         "Si elegís No, se abre la versión que ya tenés y podés actualizar más tarde.";

                if (MessageBox.Show(texto, Titulo, MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                    != DialogResult.Yes)
                {
                    Abrir();
                    return;
                }
            }

            if (hayLocal && !EsperarQueSeCierre())
            {
                MessageBox.Show("Programa1 sigue abierto en esta PC.\n\n" +
                    "Cerralo y volvé a abrirlo para actualizar.",
                    Titulo, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string error = Instalar(carpetaVersiones, versionRed);
            if (error != null)
            {
                if (File.Exists(ExeLocal))
                {
                    MessageBox.Show("No se pudo actualizar Programa1:\n" + error +
                        "\n\nSe va a abrir la versión anterior.",
                        Titulo, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    Abrir();
                }
                else
                {
                    MessageBox.Show("No se pudo instalar Programa1:\n" + error,
                        Titulo, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return;
            }

            Abrir();
        }

        /// <summary>Copia la versión de la red a la PC. Devuelve null si salió bien, o el error.</summary>
        static string Instalar(string carpetaVersiones, string version)
        {
            string origen = Path.Combine(carpetaVersiones, version);
            string error = null;

            using (frmCopiando fr = new frmCopiando(File.Exists(ExeLocal)
                ? "Actualizando Programa1 a la versión " + version + "..."
                : "Instalando Programa1 en esta PC..."))
            {
                fr.Shown += (s, e) =>
                {
                    Task.Run(() =>
                    {
                        try
                        {
                            Directory.CreateDirectory(CarpetaLocal);
                            BorrarCarpeta(CarpetaNueva);
                            CopiarCarpeta(origen, CarpetaNueva);
                            File.WriteAllText(Path.Combine(CarpetaNueva, ArchivoVersion), version);
                            File.WriteAllText(Path.Combine(CarpetaNueva, ArchivoLanzador), Application.ExecutablePath);

                            // Reemplazo: App -> App_vieja, App_nueva -> App
                            BorrarCarpeta(CarpetaVieja);
                            if (Directory.Exists(CarpetaApp)) Directory.Move(CarpetaApp, CarpetaVieja);
                            try
                            {
                                Directory.Move(CarpetaNueva, CarpetaApp);
                            }
                            catch
                            {
                                if (!Directory.Exists(CarpetaApp) && Directory.Exists(CarpetaVieja))
                                    Directory.Move(CarpetaVieja, CarpetaApp);
                                throw;
                            }
                            try { BorrarCarpeta(CarpetaVieja); } catch { /* se borra la próxima vez */ }
                        }
                        catch (Exception ex)
                        {
                            error = ex.Message;
                        }
                    }).ContinueWith(t => fr.BeginInvoke((Action)fr.Close));
                };
                fr.ShowDialog();
            }
            return error;
        }

        /// <summary>Espera hasta 30 segundos a que se cierre el Programa1 local de esta PC.</summary>
        static bool EsperarQueSeCierre()
        {
            for (int i = 0; i < 60; i++)
            {
                if (!ProgramaAbierto()) return true;
                Thread.Sleep(500);
            }
            return false;
        }

        static bool ProgramaAbierto()
        {
            string exe = Path.GetFullPath(ExeLocal).ToLower();
            foreach (Process p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(NombreExe)))
            {
                try
                {
                    if (p.MainModule.FileName.ToLower() == exe) return true;
                }
                catch
                {
                    // Proceso de otro usuario de Windows: no lo podemos leer y usa su propia carpeta.
                }
            }
            return false;
        }

        static void Abrir()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(ExeLocal)
                {
                    WorkingDirectory = CarpetaApp,
                    UseShellExecute = true
                };
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo abrir Programa1:\n" + ex.Message,
                    Titulo, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        static string LeerTexto(string archivo)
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

        static void CopiarCarpeta(string origen, string destino)
        {
            Directory.CreateDirectory(destino);
            foreach (string archivo in Directory.GetFiles(origen))
            {
                File.Copy(archivo, Path.Combine(destino, Path.GetFileName(archivo)), true);
            }
            foreach (string carpeta in Directory.GetDirectories(origen))
            {
                CopiarCarpeta(carpeta, Path.Combine(destino, Path.GetFileName(carpeta)));
            }
        }

        static void BorrarCarpeta(string carpeta)
        {
            if (!Directory.Exists(carpeta)) return;
            foreach (string archivo in Directory.GetFiles(carpeta, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(archivo, FileAttributes.Normal);
            }
            Directory.Delete(carpeta, true);
        }
    }
}
