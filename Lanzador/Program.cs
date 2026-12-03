using System;
using System.Collections.Generic;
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
    /// publicada a una carpeta local de la PC (%LOCALAPPDATA%\Programa1\Versiones\<version>)
    /// y abre Programa1 desde ahí, así la carpeta de la red nunca queda bloqueada.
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
        // Una carpeta por versión: %LOCALAPPDATA%\Programa1\Versiones\<version>\
        // Nunca se mueve ni se pisa una carpeta en uso, así que no importa si Programa1
        // (u otro programa como el antivirus) tiene archivos abiertos.
        static string CarpetaVersionesLocal => Path.Combine(CarpetaLocal, "Versiones");
        static string ArchivoActualLocal => Path.Combine(CarpetaLocal, "actual.txt");
        static string CarpetaDe(string version) => Path.Combine(CarpetaVersionesLocal, version);
        static string ExeDe(string version) => Path.Combine(CarpetaDe(version), NombreExe);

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
            string versionLocal = LeerTexto(ArchivoActualLocal);
            bool hayLocal = versionLocal != "" && File.Exists(ExeDe(versionLocal));

            if (versionRed == "" || !Directory.Exists(Path.Combine(carpetaVersiones, versionRed)))
            {
                // No se puede leer la carpeta de la red (o todavía no hay nada publicado).
                if (hayLocal)
                {
                    Abrir(versionLocal);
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
                if (Verificar(Path.Combine(carpetaVersiones, versionRed), versionLocal))
                    Abrir(versionLocal);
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
                    Abrir(versionLocal);
                    return;
                }
            }

            string error = Instalar(carpetaVersiones, versionRed, hayLocal);
            if (error != null)
            {
                if (hayLocal)
                {
                    MessageBox.Show("No se pudo actualizar Programa1:\n" + error +
                        "\n\nSe va a abrir la versión anterior. Probá de nuevo en un rato.",
                        Titulo, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    Abrir(versionLocal);
                }
                else
                {
                    MessageBox.Show("No se pudo instalar Programa1:\n" + error,
                        Titulo, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return;
            }

            if (!Verificar(Path.Combine(carpetaVersiones, versionRed), versionRed)) return;
            Abrir(versionRed);
            Limpiar(versionRed, hayLocal ? versionLocal : null);
        }

        /// <summary>Copia la versión de la red a la PC. Devuelve null si salió bien, o el error.</summary>
        static string Instalar(string carpetaVersiones, string version, bool actualizando)
        {
            string origen = Path.Combine(carpetaVersiones, version);
            string destino = CarpetaDe(version);
            string error = null;

            using (frmCopiando fr = new frmCopiando(actualizando
                ? "Actualizando Programa1 a la versión " + version + "..."
                : "Instalando Programa1 en esta PC..."))
            {
                fr.Shown += (s, e) =>
                {
                    Task.Run(() =>
                    {
                        try
                        {
                            // Si quedó copiada completa de un intento anterior, se usa tal cual.
                            bool completa = File.Exists(Path.Combine(destino, ArchivoVersion))
                                         && File.Exists(Path.Combine(destino, NombreExe));
                            if (!completa)
                            {
                                CopiarCarpeta(origen, destino);
                                Reintentar(() => File.WriteAllText(Path.Combine(destino, ArchivoLanzador), Application.ExecutablePath));
                                // version.txt va último: marca que la copia terminó bien.
                                Reintentar(() => File.WriteAllText(Path.Combine(destino, ArchivoVersion), version));
                            }
                            else
                            {
                                Reintentar(() => File.WriteAllText(Path.Combine(destino, ArchivoLanzador), Application.ExecutablePath));
                            }
                            Reintentar(() => File.WriteAllText(ArchivoActualLocal, version));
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

        /// <summary>
        /// Compara la copia local con la de la red (nombre, tamaño y fecha de cada archivo)
        /// y vuelve a copiar lo que falte o sea distinto. Así una copia incompleta o con una
        /// DLL vieja (por ejemplo Grilla2.dll) se arregla sola. Devuelve false si no se pudo
        /// reparar y no conviene abrir el programa.
        /// </summary>
        static bool Verificar(string origen, string version)
        {
            string destino = CarpetaDe(version);
            List<string> distintos;
            try
            {
                distintos = Diferencias(origen, destino);
            }
            catch
            {
                return true; // Sin acceso a la red: se abre lo que hay.
            }
            if (distintos.Count == 0) return true;

            string error = null;
            using (frmCopiando fr = new frmCopiando("Reparando Programa1 (" + distintos.Count +
                (distintos.Count == 1 ? " archivo" : " archivos") + ")..."))
            {
                fr.Shown += (s, e) =>
                {
                    Task.Run(() =>
                    {
                        try
                        {
                            foreach (string relativo in distintos)
                            {
                                string archivoOrigen = Path.Combine(origen, relativo);
                                string archivoDestino = Path.Combine(destino, relativo);
                                Directory.CreateDirectory(Path.GetDirectoryName(archivoDestino));
                                if (File.Exists(archivoDestino))
                                    File.SetAttributes(archivoDestino, FileAttributes.Normal);
                                Reintentar(() => File.Copy(archivoOrigen, archivoDestino, true));
                            }
                        }
                        catch (Exception ex)
                        {
                            error = ex.Message;
                        }
                    }).ContinueWith(t => fr.BeginInvoke((Action)fr.Close));
                };
                fr.ShowDialog();
            }

            if (error != null)
            {
                MessageBox.Show("Programa1 está incompleto en esta PC y no se pudo reparar:\n" + error +
                    "\n\nCerrá todas las ventanas de Programa1 y volvé a abrirlo.",
                    Titulo, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        /// <summary>Archivos (rutas relativas) de la red que faltan o son distintos en la copia local.</summary>
        static List<string> Diferencias(string origen, string destino)
        {
            List<string> distintos = new List<string>();
            string baseOrigen = origen.TrimEnd('\\') + "\\";
            foreach (string archivo in Directory.GetFiles(origen, "*", SearchOption.AllDirectories))
            {
                string relativo = archivo.Substring(baseOrigen.Length);
                FileInfo red = new FileInfo(archivo);
                FileInfo local = new FileInfo(Path.Combine(destino, relativo));
                if (!local.Exists
                    || local.Length != red.Length
                    || Math.Abs((local.LastWriteTimeUtc - red.LastWriteTimeUtc).TotalSeconds) > 2)
                {
                    distintos.Add(relativo);
                }
            }
            return distintos;
        }

        /// <summary>
        /// Borra las versiones locales viejas (deja la actual y la anterior). Lo que esté en uso
        /// se saltea y se borra en otra actualización. También borra la carpeta App del esquema anterior.
        /// </summary>
        static void Limpiar(string actual, string anterior)
        {
            try
            {
                foreach (string carpeta in Directory.GetDirectories(CarpetaVersionesLocal))
                {
                    string nombre = Path.GetFileName(carpeta);
                    if (nombre == actual || nombre == anterior) continue;
                    BorrarSiEstaLibre(carpeta);
                }
                foreach (string vieja in new[] { "App", "App_nueva", "App_vieja" })
                {
                    BorrarSiEstaLibre(Path.Combine(CarpetaLocal, vieja));
                }
            }
            catch
            {
                // Limpiar nunca debe molestar al usuario.
            }
        }

        /// <summary>
        /// Borra una carpeta de versión vieja solo si ningún Programa1.exe de ahí está abierto.
        /// Antes se borraba "lo que se pudiera" y quedaba un Programa1.exe sin sus DLLs: si alguien
        /// lo abría (por ejemplo desde un ícono anclado en la barra de tareas) fallaba con Grilla2,
        /// MaterialSkin, etc. Ahora se borra el exe primero y, si no se puede, no se toca nada.
        /// </summary>
        static void BorrarSiEstaLibre(string carpeta)
        {
            try
            {
                if (!Directory.Exists(carpeta)) return;
                string[] exes = Directory.GetFiles(carpeta, "*.exe", SearchOption.TopDirectoryOnly);
                foreach (string exe in exes)
                {
                    // Un exe en ejecución no se puede abrir en exclusiva.
                    using (new FileStream(exe, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
                }
                foreach (string exe in exes)
                {
                    File.SetAttributes(exe, FileAttributes.Normal);
                    File.Delete(exe);
                }
                BorrarCarpeta(carpeta);
            }
            catch
            {
                // En uso: se intenta de nuevo en otra actualización.
            }
        }

        static void Abrir(string version)
        {
            try
            {
                // "/lanzador" le avisa a Programa1 que ya viene del lanzador (ver clsMain).
                ProcessStartInfo psi = new ProcessStartInfo(ExeDe(version), "/lanzador")
                {
                    WorkingDirectory = CarpetaDe(version),
                    UseShellExecute = false
                };
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo abrir Programa1:\n" + ex.Message,
                    Titulo, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Repite una operación de archivos unos segundos si el archivo está ocupado
        /// (por ejemplo, el antivirus revisando un archivo recién copiado).
        /// </summary>
        static void Reintentar(Action accion)
        {
            for (int intento = 1; ; intento++)
            {
                try
                {
                    accion();
                    return;
                }
                catch (IOException)
                {
                    if (intento >= 10) throw;
                    Thread.Sleep(1000);
                }
                catch (UnauthorizedAccessException)
                {
                    if (intento >= 10) throw;
                    Thread.Sleep(1000);
                }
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
                string archivoDestino = Path.Combine(destino, Path.GetFileName(archivo));
                Reintentar(() => File.Copy(archivo, archivoDestino, true));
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
