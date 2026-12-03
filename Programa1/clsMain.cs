namespace Programa1
{
    using Programa1.DB.Varios;
    using System;

    class clsMain
    {
        [STAThread]
        static public void Main(string[] args)
        {
            // Si se abrió el exe local directo (por ejemplo desde un ícono anclado en la barra
            // de tareas), se pasa por Iniciar_Programa1.exe para tomar la versión vigente.
            if (AvisoVersion.AbrirDesdeLanzador(args)) return;

            Usuarios usuario = new Usuarios();
            usuario.Nombre = System.Environment.UserName;
            //usuario.Nombre = "Brichu";
            //usuario.Nombre = "Ale";
            //usuario.Nombre = "Edi";
            //usuario.Nombre = "Matias";
            //usuario.Nombre = "Administrador"; //System.Environment.UserName;

            frmMain fr = new frmMain();
            fr.usuario = usuario;
            fr.ShowDialog();
        }
    }
}
