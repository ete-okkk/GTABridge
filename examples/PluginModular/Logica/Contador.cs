using System;
using System.IO;
using GTABridge;
using Newtonsoft.Json;

namespace PluginModular
{
    /// <summary>
    /// Minimal persistence with a third-party dependency (Newtonsoft.Json).
    ///
    /// The file lives next to the <c>.net.dll</c>, not in the game folder: that way each mod
    /// saves its own data. <c>Deploy</c> copies <c>Newtonsoft.Json.dll</c> next to the plugin and
    /// the CLR resolves it from there; nothing has to be registered by hand.
    /// </summary>
    public sealed class Contador
    {
        private readonly string _ruta;
        private int _total;
        private string _ultimaAccion = "(none)";

        public Contador(string archivo)
        {
            string carpeta = Path.GetDirectoryName(typeof(Contador).Assembly.Location);
            _ruta = Path.Combine(carpeta, archivo);
        }

        public int Total
        {
            get { return _total; }
        }

        public string UltimaAccion
        {
            get { return _ultimaAccion; }
        }

        public void Load()
        {
            try
            {
                if (!File.Exists(_ruta))
                    return;

                Datos datos = JsonConvert.DeserializeObject<Datos>(File.ReadAllText(_ruta));
                if (datos != null)
                {
                    _total = datos.Total;
                    _ultimaAccion = datos.UltimaAccion ?? "(none)";
                }
            }
            catch (Exception ex)
            {
                // A corrupt JSON file cannot bring the game down: it warns and starts from zero.
                Diagnostics.Warn("PluginModular: could not read " + _ruta + " (" + ex.Message + ")");
            }
        }

        public void Sumar(string accion)
        {
            _total++;
            _ultimaAccion = accion;
            Save();
        }

        public void Save()
        {
            try
            {
                var datos = new Datos { Total = _total, UltimaAccion = _ultimaAccion };
                File.WriteAllText(_ruta, JsonConvert.SerializeObject(datos, Formatting.Indented));
            }
            catch (Exception ex)
            {
                Diagnostics.Warn("PluginModular: could not save " + _ruta + " (" + ex.Message + ")");
            }
        }

        /// <summary>Shape that gets serialized; kept separate from the class so the path is not saved.</summary>
        private sealed class Datos
        {
            public int Total;
            public string UltimaAccion;
        }
    }
}
