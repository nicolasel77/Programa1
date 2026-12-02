using System.Drawing;
using System.Windows.Forms;

namespace Lanzador
{
    /// <summary>Ventanita "Actualizando Programa1..." mientras se copian los archivos.</summary>
    class frmCopiando : Form
    {
        public frmCopiando(string mensaje)
        {
            Text = "Programa1";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            ControlBox = false;
            ShowInTaskbar = true;
            ClientSize = new Size(420, 110);
            Font = new Font("Segoe UI", 10F);

            Label lbl = new Label
            {
                Text = mensaje,
                AutoSize = false,
                Location = new Point(20, 18),
                Size = new Size(380, 40)
            };
            ProgressBar barra = new ProgressBar
            {
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 30,
                Location = new Point(20, 66),
                Size = new Size(380, 22)
            };
            Controls.Add(lbl);
            Controls.Add(barra);
        }
    }
}
