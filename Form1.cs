using System;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AfterDarkModuleSelector
{
    public partial class MainForm : Form
    {
        private string adFolderPath = "";
        private string currentSelectedModule = "";

        public MainForm()
        {
            InitializeComponent();

            // Use default system icon for tray
            trayIcon.Icon = System.Drawing.SystemIcons.Shield;
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            txtStatus.Text = "Reading After Dark settings...";
            LoadRegistrySettings();
        }

        private void LoadRegistrySettings()
        {
            try
            {
                // Get folder path
                string folderKeyPath = @"Software\Berkeley Systems\After Dark";
                using (var key = Registry.CurrentUser.OpenSubKey(folderKeyPath))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("SelectedFolder");
                        if (val != null) adFolderPath = val.ToString();
                    }
                }

                // Get current module
                string moduleKeyPath = @"Software\Berkeley Systems\After Dark\Folders";
                using (var key = Registry.CurrentUser.OpenSubKey(moduleKeyPath))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("After Dark 4.0");
                        if (val != null) currentSelectedModule = val.ToString();
                    }
                }

                if (!string.IsNullOrEmpty(adFolderPath))
                {
                    txtDirectory.Text = adFolderPath;
                    LoadModules(adFolderPath);
                }
                else
                {
                    txtStatus.Text = "No module folder found in registry.";
                }
            }
            catch (Exception ex)
            {
                txtStatus.Text = $"Error reading registry: {ex.Message}";
            }
        }

        private void LoadModules(string folderPath)
        {
            lstModules.Items.Clear();

            folderPath = @"C:\After Dark\" + folderPath;

            try
            {
                if (!Directory.Exists(folderPath))
                {
                    txtStatus.Text = $"Directory not found: {folderPath}";
                    return;
                }

                var files = Directory.GetFiles(folderPath, "*.ad", SearchOption.TopDirectoryOnly);

                if (files.Length == 0)
                {
                    txtStatus.Text = "No .ad modules found in this folder.";
                    return;
                }

                foreach (var file in files)
                {
                    string moduleName = Path.GetFileNameWithoutExtension(file);
                    lstModules.Items.Add(moduleName);

                    if (!string.IsNullOrEmpty(currentSelectedModule) &&
                        string.Equals(moduleName, currentSelectedModule, StringComparison.OrdinalIgnoreCase))
                    {
                        lstModules.SelectedItem = moduleName;
                    }
                }

                txtStatus.Text = $"Found {files.Length} module(s) in {folderPath}.";
                if (!string.IsNullOrEmpty(currentSelectedModule))
                {
                    txtStatus.Text += $" Current: {currentSelectedModule}";
                }
            }
            catch (Exception ex)
            {
                txtStatus.Text = $"Error loading modules: {ex.Message}";
            }
        }

        private void btnBrowse_Click(object sender, EventArgs e)
        {
            using (var fbd = new FolderBrowserDialog())
            {
                fbd.SelectedPath = @"C:\After Dark\" + adFolderPath;
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    adFolderPath = fbd.SelectedPath;
                    txtDirectory.Text = adFolderPath;

                    try
                    {
                        string folderKeyPath = @"Software\Berkeley Systems\After Dark";
                        using (var key = Registry.CurrentUser.CreateSubKey(folderKeyPath))
                        {
                            if (key != null)
                                adFolderPath = adFolderPath.Remove(0, 14); // @"C:\After Dark");
                            key.SetValue("SelectedFolder", adFolderPath, RegistryValueKind.String);
                        }
                    }
                    catch (Exception ex)
                    {
                        txtStatus.Text = $"Error saving folder: {ex.Message}";
                    }

                    LoadModules(adFolderPath);
                }
            }
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(adFolderPath))
            {
                txtStatus.Text = "No folder set. Browse to select one.";
                return;
            }
            LoadModules(adFolderPath);
        }

        private void btnSetModule_Click(object sender, EventArgs e)
        {
            if (lstModules.SelectedItem == null)
            {
                MessageBox.Show("Please select a module first.", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string selectedModule = lstModules.SelectedItem.ToString();

            try
            {
                string moduleKeyPath = @"Software\Berkeley Systems\After Dark\Folders";
                using (var key = Registry.CurrentUser.CreateSubKey(moduleKeyPath))
                {
                    if (key == null)
                    {
                        MessageBox.Show("Unable to open or create After Dark registry key.", "Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    key.SetValue("After Dark 4.0", selectedModule, RegistryValueKind.String);
                    currentSelectedModule = selectedModule;

                    txtStatus.Text = $"Module set to: {selectedModule}";
                }
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show("Access denied. Please run this program as Administrator.", "Permission Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to set module: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Tray behavior
        private void MainForm_Resize(object sender, EventArgs e)
        {
            if (this.WindowState == FormWindowState.Minimized)
            {
                this.Hide();
                trayIcon.Visible = true;
            }
        }

        private void trayIcon_DoubleClick(object sender, EventArgs e)
        {
            ShowForm();
        }

        private void openSelector_Click(object sender, EventArgs e)
        {
            ShowForm();
        }

        private void exit_Click(object sender, EventArgs e)
        {
            trayIcon.Visible = false;
            Application.Exit();
        }

        private void ShowForm()
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
            this.BringToFront();
        }

        private void trayIcon_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                trayMenu.Show();
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                // Cancel the closing of the form, but not the application process.
                e.Cancel = true;

                // Hide the form instead of closing it.
                this.Hide();
            }
        }
    }
}