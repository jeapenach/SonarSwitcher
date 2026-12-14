using System;
using System.Collections.Generic;
using System.Globalization;

namespace SonarWidget
{
    /// <summary>
    /// Textos de la interfaz en español e inglés. Usa el idioma de Windows:
    /// español si el primer idioma preferido empieza por "es", inglés en cualquier otro caso.
    /// </summary>
    public static class Loc
    {
        public static readonly bool IsSpanish = DetectSpanish();

        private static bool DetectSpanish()
        {
            try
            {
                var langs = Windows.System.UserProfile.GlobalizationPreferences.Languages;
                if (langs != null && langs.Count > 0)
                    return langs[0].StartsWith("es", StringComparison.OrdinalIgnoreCase);
            }
            catch { }
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es";
        }

        // clave -> { inglés, español }
        private static readonly Dictionary<string, string[]> Texts = new Dictionary<string, string[]>
        {
            { "all_outputs",   new[] { "All outputs", "Todas las salidas" } },
            { "all_placeholder", new[] { "Pick one device for everything", "Elegir un dispositivo para todo" } },
            { "game",          new[] { "Game", "Juego" } },
            { "chat",          new[] { "Chat", "Chat" } },
            { "media",         new[] { "Media", "Multimedia" } },
            { "aux",           new[] { "Aux", "Auxiliar" } },
            { "mic",           new[] { "Microphone", "Micrófono" } },
            { "presets",       new[] { "Presets", "Presets" } },
            { "mute",          new[] { "Mute microphone", "Silenciar micrófono" } },
            { "muted",         new[] { "Microphone muted - tap to unmute", "Micrófono silenciado - tocar para activar" } },
            { "refresh",       new[] { "Refresh", "Actualizar" } },
            { "advanced",      new[] { "Advanced options", "Opciones avanzadas" } },
            { "port_label",    new[] { "SteelSeries GG port (usually 6327)", "Puerto de SteelSeries GG (normalmente 6327)" } },
            { "port_help",     new[] { "Only change this if GG uses another port, then press Refresh. Sonar's port is detected automatically.",
                                       "Solo cambia esto si GG usa otro puerto; luego pulsa Actualizar. El puerto de Sonar se detecta solo." } },
            { "show_all",      new[] { "Show all game presets", "Mostrar todos los presets de juego" } },
            { "show_all_help", new[] { "By default the Game channel shows Custom, your GG favorites and the generic presets (Music, Movie, Flat, FPS Footsteps).",
                                       "Por defecto el canal Juego muestra Custom, tus favoritos de GG y los presets genéricos (Music, Movie, Flat, FPS Footsteps)." } },

            { "connecting",    new[] { "Connecting to Sonar...", "Conectando con Sonar..." } },
            { "ready",         new[] { "Ready.", "Listo." } },
            { "connect_error", new[] { "Could not talk to Sonar: {0}\nMake sure SteelSeries GG and Sonar are open and check GG's port.",
                                       "No se pudo hablar con Sonar: {0}\nVerifica que SteelSeries GG y Sonar estén abiertos y el puerto de GG." } },
            { "applying",      new[] { "Applying: {0}...", "Aplicando: {0}..." } },
            { "applied",       new[] { "Done: {0}", "Listo: {0}" } },
            { "not_applied",   new[] { "Sonar did not apply the change on: {0}", "Sonar no aplicó el cambio en: {0}" } },
            { "apply_error",   new[] { "Error while applying: {0}", "Error al aplicar: {0}" } },
            { "preset_ok",     new[] { "Preset applied: {0}", "Preset aplicado: {0}" } },
            { "preset_fail",   new[] { "Sonar did not apply the preset: {0}", "Sonar no aplicó el preset: {0}" } },
            { "presets_unavailable", new[] { "Presets and mute unavailable: {0}", "Presets y silencio no disponibles: {0}" } },
            { "mic_muted_ok",  new[] { "Microphone muted.", "Micrófono silenciado." } },
            { "mic_unmuted_ok", new[] { "Microphone active.", "Micrófono activado." } },
            { "mute_fail",     new[] { "Sonar did not change the microphone mute state.", "Sonar no cambió el estado de silencio del micrófono." } },
        };

        public static string T(string key)
        {
            string[] v;
            if (!Texts.TryGetValue(key, out v)) return key;
            return v[IsSpanish ? 1 : 0];
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }
    }
}
