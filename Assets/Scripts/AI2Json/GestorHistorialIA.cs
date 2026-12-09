using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Guarda las respuestas de la IA como ficheros "historial_ia_yyyyMMdd_HHmmss.json"
/// en Application.persistentDataPath. GeneradorDeEscena3D.GenerarEscena lee el más reciente.
/// </summary>
public static class GestorHistorialIA
{
    // Carpeta donde se guardan los historiales
    private static string directorio = Application.persistentDataPath;

    /// <summary>
    /// Limpia la respuesta de la IA (ExtraccionJSON) y la guarda en un fichero nuevo.
    /// </summary>
    public static void GuardarNuevaRespuesta(string nuevaRespuesta)
    {
        string nombreArchivo = $"historial_ia_{DateTime.Now:yyyyMMdd_HHmmss}.json";
        string rutaCompleta = Path.Combine(directorio, nombreArchivo);
        string jsonLimpiado = ExtraccionJSON.ExtraerObjetos(nuevaRespuesta);
        File.WriteAllText(rutaCompleta, jsonLimpiado);

        Debug.Log($"Nueva respuesta guardada en: {rutaCompleta}");
    }

    /// <summary>
    /// Igual que GuardarNuevaRespuesta (limpia y guarda). La usan ForceJson (botón de pegar
    /// la respuesta de la IA) y GenerarEscena (para crear el historial del tutorial).
    /// </summary>
    // NOTA: hace exactamente lo mismo que GuardarNuevaRespuesta, así que sobra una de las dos.
    // Además, ExtraerObjetos puede devolver null y entonces se escribe un fichero vacío:
    // conviene comprobar null antes de escribir.
    // Y si se llama dos veces en el mismo segundo, el nombre coincide y se sobrescribe.
    public static void GuardarRespuestaForzada(string res)
    {
        string nombreArchivo = $"historial_ia_{DateTime.Now:yyyyMMdd_HHmmss}.json";
        string rutaCompleta = Path.Combine(directorio, nombreArchivo);
        res = ExtraccionJSON.ExtraerObjetos(res);
        File.WriteAllText(rutaCompleta, res);

        Debug.Log($"Nueva respuesta guardada en: {rutaCompleta}");
    }
}