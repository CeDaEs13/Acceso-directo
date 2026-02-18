using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Serialization;
// removed Microsoft.VisualBasic to avoid assembly reference issues; use local Prompt dialog

namespace Acceso_directo
{
    public partial class Form1 : Form
    {
        private BindingList<Record> records = new BindingList<Record>();
        private string dataFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "records.xml");

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            dgvRecords.DataSource = records;
            LoadRecords();
        }

        private void LoadRecords()
        {
            try
            {
                if (File.Exists(dataFile))
                {
                    var xs = new XmlSerializer(typeof(List<Record>));
                    using (var fs = File.OpenRead(dataFile))
                    {
                        var list = (List<Record>)xs.Deserialize(fs);
                        records = new BindingList<Record>(list);
                        dgvRecords.DataSource = records;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error cargando registros: " + ex.Message);
            }
        }

        private void SaveRecords()
        {
            try
            {
                var xs = new XmlSerializer(typeof(List<Record>));
                using (var fs = File.Create(dataFile))
                {
                    xs.Serialize(fs, records.ToList());
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error guardando registros: " + ex.Message);
            }
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text))
            {
                MessageBox.Show("Ingrese un nombre.");
                return;
            }
            var r = new Record
            {
                Nombre = txtNombre.Text,
                Carrera = txtCarrera.Text,
                Ruta = string.Empty
            };
            records.Add(r);
        }

        private Record GetSelectedRecord()
        {
            if (dgvRecords.CurrentRow == null) return null;
            return dgvRecords.CurrentRow.DataBoundItem as Record;
        }

        private void btnModify_Click(object sender, EventArgs e)
        {
            var sel = GetSelectedRecord();
            if (sel == null) { MessageBox.Show("Seleccione un registro."); return; }
            sel.Nombre = txtNombre.Text;
            sel.Carrera = txtCarrera.Text;
            dgvRecords.Refresh();
        }

        private void btnSaveChanges_Click(object sender, EventArgs e)
        {
            SaveRecords();
            MessageBox.Show("Cambios guardados.");
        }

        private void btnSearch_Click(object sender, EventArgs e)
        {
            var q = txtBuscar.Text?.ToLower() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(q))
            {
                dgvRecords.DataSource = records;
                return;
            }
            var filtered = records.Where(r => (r.Nombre ?? "").ToLower().Contains(q) || (r.Carrera ?? "").ToLower().Contains(q) || (r.Ruta ?? "").ToLower().Contains(q)).ToList();
            dgvRecords.DataSource = new BindingList<Record>(filtered);
        }

        private void btnCreateFile_Click(object sender, EventArgs e)
        {
            using (var sfd = new SaveFileDialog())
            {
                sfd.Title = "Crear archivo";
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        File.WriteAllText(sfd.FileName, string.Empty);
                        MessageBox.Show("Archivo creado: " + sfd.FileName);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error creando archivo: " + ex.Message);
                    }
                }
            }
        }

        private void btnOpenFile_Click(object sender, EventArgs e)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = "Abrir archivo";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(ofd.FileName) { UseShellExecute = true });
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error abriendo archivo: " + ex.Message);
                    }
                }
            }
        }

        private void btnCreateFolder_Click(object sender, EventArgs e)
        {
            using (var fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Seleccione carpeta padre (se creará una nueva dentro).";
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    string name = Prompt.ShowDialog("Nombre de la carpeta:", "Crear carpeta", "Nueva carpeta");
                    if (string.IsNullOrWhiteSpace(name)) return;
                    string path = Path.Combine(fbd.SelectedPath, name);
                    try
                    {
                        Directory.CreateDirectory(path);
                        MessageBox.Show("Carpeta creada: " + path);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error creando carpeta: " + ex.Message);
                    }
                }
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            var sel = GetSelectedRecord();
            if (sel == null) { MessageBox.Show("Seleccione un registro."); return; }
            if (MessageBox.Show("Eliminar registro seleccionado?", "Confirmar", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                records.Remove(sel);
            }
        }

        private void btnRename_Click(object sender, EventArgs e)
        {
            var sel = GetSelectedRecord();
            if (sel == null) { MessageBox.Show("Seleccione un registro."); return; }
            if (string.IsNullOrWhiteSpace(sel.Ruta) || (!File.Exists(sel.Ruta) && !Directory.Exists(sel.Ruta)))
            {
                MessageBox.Show("El registro no tiene una ruta válida para renombrar.");
                return;
            }
            string newName = Prompt.ShowDialog("Nuevo nombre (solo nombre):", "Renombrar", Path.GetFileName(sel.Ruta));
            if (string.IsNullOrWhiteSpace(newName)) return;
            try
            {
                string dir = Path.GetDirectoryName(sel.Ruta);
                string newPath = Path.Combine(dir, newName);
                if (File.Exists(sel.Ruta)) File.Move(sel.Ruta, newPath);
                else if (Directory.Exists(sel.Ruta)) Directory.Move(sel.Ruta, newPath);
                sel.Ruta = newPath;
                dgvRecords.Refresh();
                MessageBox.Show("Renombrado a: " + newPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error renombrando: " + ex.Message);
            }
        }

        private void btnCopyFile_Click(object sender, EventArgs e)
        {
            var sel = GetSelectedRecord();
            if (sel == null) { MessageBox.Show("Seleccione un registro."); return; }
            if (string.IsNullOrWhiteSpace(sel.Ruta) || !File.Exists(sel.Ruta)) { MessageBox.Show("Registro no tiene un archivo válido para copiar."); return; }
            using (var sfd = new SaveFileDialog())
            {
                sfd.Title = "Copiar archivo a";
                sfd.FileName = Path.GetFileName(sel.Ruta);
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        File.Copy(sel.Ruta, sfd.FileName, true);
                        MessageBox.Show("Archivo copiado a: " + sfd.FileName);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error copiando archivo: " + ex.Message);
                    }
                }
            }
        }

        private void btnProperties_Click(object sender, EventArgs e)
        {
            var sel = GetSelectedRecord();
            if (sel == null) { MessageBox.Show("Seleccione un registro."); return; }
            if (string.IsNullOrWhiteSpace(sel.Ruta)) { MessageBox.Show("Registro no tiene ruta."); return; }
            try
            {
                FileAttributes attr = File.GetAttributes(sel.Ruta);
                var info = new StringBuilder();
                info.AppendLine("Ruta: " + sel.Ruta);
                info.AppendLine("Es carpeta: " + attr.HasFlag(FileAttributes.Directory));
                if (!attr.HasFlag(FileAttributes.Directory))
                {
                    var fi = new FileInfo(sel.Ruta);
                    info.AppendLine("Tamaño: " + fi.Length);
                    info.AppendLine("Última modificación: " + fi.LastWriteTime);
                }
                MessageBox.Show(info.ToString(), "Propiedades");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error obteniendo propiedades: " + ex.Message);
            }
        }

        private void dgvRecords_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            var sel = GetSelectedRecord();
            if (sel == null) return;
            txtNombre.Text = sel.Nombre;
            txtCarrera.Text = sel.Carrera;
        }

        private void btnOpenFile_Click_1(object sender, EventArgs e)
        {
            // unused
        }

        // Allow assigning a path to a record via dialog
        private void btnOpenFileAssignPath_Click(object sender, EventArgs e)
        {
            var sel = GetSelectedRecord();
            if (sel == null) { MessageBox.Show("Seleccione un registro para asignar ruta."); return; }
            using (var ofd = new OpenFileDialog())
            {
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    sel.Ruta = ofd.FileName;
                    dgvRecords.Refresh();
                }
            }
        }

        private void btnOpenFolderAssignPath_Click(object sender, EventArgs e)
        {
            var sel = GetSelectedRecord();
            if (sel == null) { MessageBox.Show("Seleccione un registro para asignar ruta."); return; }
            using (var fbd = new FolderBrowserDialog())
            {
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    sel.Ruta = fbd.SelectedPath;
                    dgvRecords.Refresh();
                }
            }
        }

        private void btnOpenFile_Click(object sender, EventArgs e, string forced)
        {
            // placeholder
        }

        private void btnOpenRecordPath_Click(object sender, EventArgs e)
        {
            var sel = GetSelectedRecord();
            if (sel == null) { MessageBox.Show("Seleccione un registro."); return; }
            if (string.IsNullOrWhiteSpace(sel.Ruta)) { MessageBox.Show("Registro no tiene ruta."); return; }
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(sel.Ruta) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error abriendo ruta: " + ex.Message);
            }
        }
    }

    public class Record
    {
        public string Nombre { get; set; }
        public string Carrera { get; set; }
        public string Ruta { get; set; }
    }

    // Simple input box replacement
    public static class Prompt
    {
        public static string ShowDialog(string text, string caption, string defaultValue = "")
        {
            Form prompt = new Form()
            {
                Width = 400,
                Height = 150,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                Text = caption,
                StartPosition = FormStartPosition.CenterParent
            };
            Label textLabel = new Label() { Left = 10, Top = 10, Text = text, AutoSize = true };
            TextBox input = new TextBox() { Left = 10, Top = 35, Width = 360, Text = defaultValue };
            Button confirmation = new Button() { Text = "OK", Left = 220, Width = 75, Top = 70, DialogResult = DialogResult.OK };
            Button cancel = new Button() { Text = "Cancelar", Left = 295, Width = 75, Top = 70, DialogResult = DialogResult.Cancel };
            prompt.Controls.Add(textLabel);
            prompt.Controls.Add(input);
            prompt.Controls.Add(confirmation);
            prompt.Controls.Add(cancel);
            prompt.AcceptButton = confirmation;
            prompt.CancelButton = cancel;

            return prompt.ShowDialog() == DialogResult.OK ? input.Text : string.Empty;
        }
    }
}
