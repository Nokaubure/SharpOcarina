using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Ionic.Zip;
using RedCell.Net;
using SharpOcarina;
using Timer = System.Threading.Timer;

namespace RedCell.Diagnostics.Update
{
    public class Updater
    {
        #region Constants
        /// <summary>
        /// The default check interval
        /// </summary>
        public const int DefaultCheckInterval = 900; // 900s == 15 min
        public const int FirstCheckDelay = 15;

        /// <summary>
        /// The default configuration file
        /// </summary>
        public static string DefaultConfigFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"XML/update.xml");

        public static readonly string WorkPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "work");
        #endregion

        #region Fields
        private Timer _timer;
        private volatile bool _updating;
        private readonly Manifest _localConfig;
        private Manifest _remoteConfig;
        private readonly FileInfo _localConfigFile;
        #endregion

        #region Initialization
        /// <summary>
        /// Initializes a new instance of the <see cref="Updater"/> class.
        /// </summary>
        public Updater()
            : this(new FileInfo(DefaultConfigFile))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Updater"/> class.
        /// </summary>
        /// <param name="configFile">The configuration file.</param>
        public Updater (FileInfo configFile)
        {
            Log.Debug = true;
            System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Tls12;
            _localConfigFile = configFile;
            Log.Write("Loaded.");
            Log.Write("Initializing using file '{0}'.", configFile.FullName);
            if (!configFile.Exists)
            {
                Log.Write("Config file '{0}' does not exist, stopping.", configFile.Name);
                return;
            }

            string data = File.ReadAllText(configFile.FullName);
            this._localConfig = new Manifest(data);
        }
        #endregion

        #region Methods
        /// <summary>
        /// Starts the monitoring.
        /// </summary>
        public void StartMonitoring ()
        {
            Log.Write("Starting monitoring every {0}s.", this._localConfig.CheckInterval);
            _timer = new Timer(Check, null, 5000, this._localConfig.CheckInterval * 1000);
        }

        /// <summary>
        /// Stops the monitoring.
        /// </summary>
        public void StopMonitoring ()
        {
            Log.Write("Stopping monitoring.");
            if (_timer == null)
            {
                Log.Write("Monitoring was already stopped.");
                return;
            }
            _timer.Dispose();
        }

        /// <summary>
        /// Checks the specified state.
        /// </summary>
        /// <param name="state">The state.</param>
        private void Check (object state)
        {
            Log.Write("Check starting.");

            if (_updating)
            {
                Log.Write("Updater is already updating.");
                Log.Write("Check ending.");
            }
            var remoteUri = new Uri(this._localConfig.RemoteConfigUri);

            Log.Write("Fetching '{0}'.", remoteUri.AbsoluteUri);
            var http = new Fetch { Retries = 5, RetrySleep = 30000, Timeout = 30000 };
            http.Load(remoteUri.AbsoluteUri);
            if (!http.Success)
            {
              //  Log.Write("Fetch error: {0}", http.Response.StatusDescription);
               // this._remoteConfig = null;
                StopMonitoring();
                return;
            }

            string data = Encoding.UTF8.GetString(http.ResponseData);
            this._remoteConfig = new Manifest(data);

            if (this._remoteConfig == null)
                return;

            if (this._localConfig.SecurityToken != this._remoteConfig.SecurityToken)
            {
                Log.Write("Security token mismatch.");
                return;
            }
            Log.Write("Remote config is valid.");
            Log.Write("Local version is  {0}.", this._localConfig.Version);
            Log.Write("Remote version is {0}.", this._remoteConfig.Version);

            if (this._remoteConfig.Version == this._localConfig.Version)
            {
                Log.Write("Versions are the same.");
                Log.Write("Check ending.");
                return;
            }
            if (this._remoteConfig.Version < this._localConfig.Version)
            {
                Log.Write("Remote version is older. That's weird.");
                Log.Write("Check ending.");
                return;
            }
            MainForm.updateavailable = true;
            DialogResult dialogResult = MessageBox.Show("There's a new version " + _remoteConfig.Version + " available, update SharpOcarina?", "Update", MessageBoxButtons.YesNo);
            if (dialogResult == DialogResult.Yes)
            {

                //PleaseWait pleasewait = new PleaseWait();
                //pleasewait.Show();

                Log.Write("Remote version is newer. Updating.");
                _updating = true;
                MainForm.updating = true;
                Update();
                _updating = false;
            }


            Log.Write("Check ending.");
        }

        /// <summary>
        /// Updates this instance.
        /// </summary>
        private void Update ()
        {

            Log.Write("Updating '{0}' files.", this._remoteConfig.Payloads.Length);

            // Clean up failed attempts.
            if (Directory.Exists(WorkPath))
            {
                Log.Write("WARNING: Work directory already exists.");
                try { Directory.Delete(WorkPath, true); }
                catch (IOException)
                {
                    Log.Write("Cannot delete open directory '{0}'.", WorkPath);
                    return;
                }
            }

            Directory.CreateDirectory(WorkPath);
            
            // Download files in manifest.
            foreach (string update in this._remoteConfig.Payloads)
            {
                Log.Write("Fetching '{0}'.", update);


                string url = this._remoteConfig.BaseUri + update;

                PleaseWait pleasewait = new PleaseWait(url, Path.Combine(WorkPath, update), Path.GetDirectoryName(Path.Combine(WorkPath, update)), true);
                pleasewait.ShowDialog();
                /*
                var file = Fetch.Get(url);
                if (file == null)
                {
                    Log.Write("Fetch failed.");
                    return;
                }
                var info = new FileInfo(Path.Combine(WorkPath, update));
                Directory.CreateDirectory(info.DirectoryName);
                File.WriteAllBytes(Path.Combine(WorkPath, update), file);

                // Unzip
                if ( Regex.IsMatch(update, @"\.zip"))
                {
                    try
                    {
                        var zipfile = Path.Combine(WorkPath, update);
                        using (var zip = ZipFile.Read(zipfile))
                            zip.ExtractAll(WorkPath, ExtractExistingFileAction.Throw);
                        File.Delete(zipfile);
                    }
                    catch (Exception ex)
                    {
                        Log.Write("Unpack failed: {0}", ex.Message);
                        return;
                    }
                }*/
            }

            // Change the currently running executable so it can be overwritten.
            Process thisprocess = Process.GetCurrentProcess();
            string me = thisprocess.MainModule.FileName;
            string bak = me + ".bak";
            Log.Write("Renaming running process to '{0}'.", bak);
            if(File.Exists(bak))
                File.Delete(bak);
            File.Move(me, bak);
            File.Copy(bak, me);

            // Copy everything.
            var directory = new DirectoryInfo(WorkPath);
            var files = directory.GetFiles("*.*", SearchOption.AllDirectories);
            foreach (FileInfo file in files)
            {
                string destination = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, file.FullName.Substring(directory.FullName.Length + 1));
                Log.Write("installing file '{0}'.", destination);
                Directory.CreateDirectory(new FileInfo(destination).DirectoryName);
                try
                {
                    file.CopyTo(destination, true);
                }
                catch (System.IO.IOException)
                {
                    //continue
                }

            }

            // save the manifest where startup reads it
            Directory.CreateDirectory(_localConfigFile.DirectoryName);
            _remoteConfig.Write(_localConfigFile.FullName);

            // Clean up.
            Log.Write("Deleting work directory.");
            Directory.Delete(WorkPath, true);


            // Restart.
            Log.Write("Spawning new process.");
            var spawn = Process.Start(me);
            Log.Write("New process ID is {0}", spawn.Id);
            Log.Write("Closing old running process {0}.", thisprocess.Id);
            thisprocess.CloseMainWindow();
            thisprocess.Close();
            thisprocess.Dispose();

            //open changelog
            System.Diagnostics.Process.Start(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ChangeLog.txt"));
        }
        #endregion
    }
}
