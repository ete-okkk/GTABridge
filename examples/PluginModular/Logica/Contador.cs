using System;
using System.IO;
using GTABridge;
using Newtonsoft.Json;

namespace PluginModular
{
    /// <summary>
    /// Persistencia minima con una dependencia de terceros (Newtonsoft.Json).
    ///
    /// El fichero vive junto al <c>.net.dll</c>, no en la carpeta del juego: asi cada mod
    /// guarda lo suyo. <c>Deploy</c> copia <c>Newtonsoft.Json.dll</c> al lado del plugin y
    /// el CLR lo resuelve desde ahi; no hay que registrar nada a mano.
    /// </summary>
    public sealed class Contador
    {
        private readonly string _ruta;
        private int _total;
        private string _ultimaAccion = "(ninguna)";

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
                    _ultimaAccion = datos.UltimaAccion ?? "(ninguna)";
                }
            }
            catch (Exception ex)
            {
                // Un JSON corrupto no puede tumbar el juego: se avisa y se empieza de cero.
                Diagnostics.Warn("PluginModular: no se pudo leer " + _ruta + " (" + ex.Message + ")");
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
                Diagnostics.Warn("PluginModular: no se pudo guardar " + _ruta + " (" + ex.Message + ")");
            }
        }

        /// <summary>Forma que se serializa; separada de la clase para no guardar la ruta.</summary>
        private sealed class Datos
        {
            public int Total;
            public string UltimaAccion;
        }
    }
}
