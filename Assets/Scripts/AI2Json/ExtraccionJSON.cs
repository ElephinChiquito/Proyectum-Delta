using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Extrae el JSON de una respuesta de IA (que suele venir rodeada de texto y de ```json ... ```).
/// Estrategia en 3 fases:
/// 1) Buscar el INICIO con marcas exactas del tipo "{ \"objects\": [" (muchas variantes de espacios y saltos de línea).
/// 2) Si no se encuentra, buscar una valla de código (```json) y tomar la primera "{" que sigue.
/// 3) Si tampoco, usar la última "{" de la respuesta como último intento.
/// Después busca el FINAL con varios patrones de cierre ("}\n}", "]\n}", "}}"...).
/// </summary>
public class ExtraccionJSON
{
    /// <summary>
    /// Devuelve solo el JSON de la respuesta de la IA, o null si no encuentra el final.
    /// </summary>
    /// <param name="respuestaIA">Texto completo pegado desde la IA.</param>
    public static string ExtraerObjetos(string respuestaIA)
    {
        string extraido = "";

        // =====================================================================
        // FASE 1: marcas de inicio exactas
        // El ORDEN importa: se usa la primera que aparezca en el texto.
        // NOTA: esta lista es una combinación de variantes (objects/Objects, espacios, \n/\r\n).
        // Una alternativa más corta es buscar la clave "objects" con Regex o recorrer el texto
        // hasta la primera '{' y emparejar llaves. Aquí se deja como está.
        // =====================================================================
        LinkedList<string> marcasDeInicio = new LinkedList<string>();

        // --- Con salto de línea \n ---
        marcasDeInicio.AddLast("{\n    \"objects\": [");
        marcasDeInicio.AddLast("{\n   \"objects\": [");
        marcasDeInicio.AddLast("{\n  \"objects\": [");
        marcasDeInicio.AddLast("{\n \"objects\": [");
        marcasDeInicio.AddLast("{\n\"objects\": [");

        marcasDeInicio.AddLast("{\n    \"Objects\": [");
        marcasDeInicio.AddLast("{\n   \"Objects\": [");
        marcasDeInicio.AddLast("{\n  \"Objects\": [");
        marcasDeInicio.AddLast("{\n \"Objects\": [");
        marcasDeInicio.AddLast("{\n\"Objects\": [");

        marcasDeInicio.AddLast("{\n    \"objects\":[");
        marcasDeInicio.AddLast("{\n   \"objects\":[");
        marcasDeInicio.AddLast("{\n  \"objects\":[");
        marcasDeInicio.AddLast("{\n \"objects\":[");
        marcasDeInicio.AddLast("{\n\"objects\":[");

        marcasDeInicio.AddLast("{\n    \"Objects\":[");
        marcasDeInicio.AddLast("{\n   \"Objects\":[");
        marcasDeInicio.AddLast("{\n  \"Objects\":[");
        marcasDeInicio.AddLast("{\n \"Objects\":[");
        marcasDeInicio.AddLast("{\n\"Objects\":[");

        // --- Con salto de línea \r\n (Windows) ---
        marcasDeInicio.AddLast("{\r\n    \"objects\": [");
        marcasDeInicio.AddLast("{\r\n   \"objects\": [");
        marcasDeInicio.AddLast("{\r\n  \"objects\": [");
        marcasDeInicio.AddLast("{\r\n \"objects\": [");
        marcasDeInicio.AddLast("{\r\n\"objects\": [");

        marcasDeInicio.AddLast("{\r\n    \"Objects\": [");
        marcasDeInicio.AddLast("{\r\n   \"Objects\": [");
        marcasDeInicio.AddLast("{\r\n  \"Objects\": [");
        marcasDeInicio.AddLast("{\r\n \"Objects\": [");
        marcasDeInicio.AddLast("{\r\n\"Objects\": [");

        marcasDeInicio.AddLast("{\r\n    \"objects\":[");
        marcasDeInicio.AddLast("{\r\n   \"objects\":[");
        marcasDeInicio.AddLast("{\r\n  \"objects\":[");
        marcasDeInicio.AddLast("{\r\n \"objects\":[");
        marcasDeInicio.AddLast("{\r\n\"objects\":[");

        marcasDeInicio.AddLast("{\r\n    \"Objects\":[");
        marcasDeInicio.AddLast("{\r\n   \"Objects\":[");
        marcasDeInicio.AddLast("{\r\n  \"Objects\":[");
        marcasDeInicio.AddLast("{\r\n \"Objects\":[");
        marcasDeInicio.AddLast("{\r\n\"Objects\":[");

        // --- Todo en la misma línea ---
        marcasDeInicio.AddLast("{\"Objects\":[");
        marcasDeInicio.AddLast("{ \"Objects\":[");
        marcasDeInicio.AddLast("{  \"Objects\":[");
        marcasDeInicio.AddLast("{   \"Objects\":[");
        marcasDeInicio.AddLast("{    \"Objects\":[");

        marcasDeInicio.AddLast("{\"Objects\": [");
        marcasDeInicio.AddLast("{ \"Objects\": [");
        marcasDeInicio.AddLast("{  \"Objects\": [");
        marcasDeInicio.AddLast("{   \"Objects\": [");
        marcasDeInicio.AddLast("{    \"Objects\": [");

        marcasDeInicio.AddLast("{\"objects\":[");
        marcasDeInicio.AddLast("{ \"objects\":[");
        marcasDeInicio.AddLast("{  \"objects\":[");
        marcasDeInicio.AddLast("{   \"objects\":[");
        marcasDeInicio.AddLast("{    \"objects\":[");

        marcasDeInicio.AddLast("{\"objects\": [");
        marcasDeInicio.AddLast("{ \"objects\": [");
        marcasDeInicio.AddLast("{  \"objects\": [");
        marcasDeInicio.AddLast("{   \"objects\": [");
        marcasDeInicio.AddLast("{    \"objects\": [");

        // Probar las marcas una a una hasta que alguna aparezca
        int inicio = -1;
        LinkedListNode<string> cursor = marcasDeInicio.First;
        while (inicio == -1 && cursor != null)
        {
            string marcaInicio = cursor.Value;
            inicio = ConseguirInicio(respuestaIA, marcaInicio);

            Debug.Log("inicio: " + inicio + " | marcaInicio: " + marcaInicio);
            cursor = cursor.Next;
        }

        // =====================================================================
        // FASE 2 ("Last Chance"): buscar una valla de código y la primera "{" tras ella
        // NOTA: ConseguirInicio usa LastIndexOf, así que con "```" encuentra la valla de CIERRE
        // (la última), y la "{" buscada después no existe (-1). Es un posible fallo de esta fase:
        // para localizar la valla de apertura haría falta IndexOf.
        // =====================================================================
        if (inicio == -1)
        {
            marcasDeInicio = new LinkedList<string>();
            marcasDeInicio.AddLast("````");
            marcasDeInicio.AddLast("```");
            marcasDeInicio.AddLast("``");
            marcasDeInicio.AddLast("````json");
            marcasDeInicio.AddLast("```json");
            marcasDeInicio.AddLast("``json");
            marcasDeInicio.AddLast("```` json");
            marcasDeInicio.AddLast("``` json");
            marcasDeInicio.AddLast("`` json");
            marcasDeInicio.AddLast("````  json");
            marcasDeInicio.AddLast("```  json");
            marcasDeInicio.AddLast("``  json");
            marcasDeInicio.AddLast("````   json");
            marcasDeInicio.AddLast("```   json");
            marcasDeInicio.AddLast("``   json");
            marcasDeInicio.AddLast("json");

            cursor = marcasDeInicio.First;
            string marcaInicio = null;
            while (inicio == -1 && cursor != null)
            {
                marcaInicio = cursor.Value;
                inicio = ConseguirInicio(respuestaIA, marcaInicio);

                Debug.Log("inicio: " + inicio + " | marcaInicio: " + marcaInicio);
                cursor = cursor.Next;
            }
            if (inicio != -1)
            {
                string respuestaIA2 = respuestaIA.Substring(inicio);
                // Posición donde empieza la valla + posición de la primera "{" a partir de ahí
                // (puede que haga falta sumar 1)
                inicio = inicio + ConseguirInicio(respuestaIA2, "{");
            }
        }

        // =====================================================================
        // FASE 3: último intento desesperado -> la última "{" del texto
        // NOTA: si tampoco hay "{", inicio sigue en -1 y Substring(-1) lanza excepción.
        // Convendría devolver null antes de llegar a Substring.
        // =====================================================================
        if (inicio == -1)
        {
            Debug.LogError("ERROR, comienzo del json no encontrado.");
            inicio = ConseguirInicio(respuestaIA, "{");
        }

        // Recortar todo lo anterior al inicio
        extraido = respuestaIA.Substring(inicio);

        // =====================================================================
        // BÚSQUEDA DEL FINAL
        // Con activity el final es "}\n}"; sin activity sería "]\n}".
        // Se prueban los patrones en orden hasta que alguno aparezca (LastIndexOf = el último).
        // =====================================================================
        int indiceFinal = extraido.LastIndexOf("}\n}");
        if (indiceFinal == -1)
        {
            indiceFinal = extraido.LastIndexOf("}\r\n}");
        }
        if (indiceFinal == -1)
        {
            indiceFinal = extraido.LastIndexOf("}}");
            if (indiceFinal != -1)
                indiceFinal = indiceFinal - 1;
        }
        if (indiceFinal == -1)
        {
            indiceFinal = extraido.LastIndexOf("} }");
        }
        if (indiceFinal == -1)
        {
            indiceFinal = extraido.LastIndexOf("}  }");
            if (indiceFinal != -1)
                indiceFinal = indiceFinal + 1;
        }

        // --- Sin activity ---
        if (indiceFinal == -1)
        {
            indiceFinal = extraido.LastIndexOf("]\n}");
        }
        if (indiceFinal == -1)
        {
            indiceFinal = extraido.LastIndexOf("]\r\n}");
        }
        if (indiceFinal == -1)
        {
            indiceFinal = extraido.LastIndexOf("]}");
            if (indiceFinal != -1)
                indiceFinal = indiceFinal - 1;
        }
        if (indiceFinal == -1)
        {
            indiceFinal = extraido.LastIndexOf("] }");
        }
        if (indiceFinal == -1)
        {
            indiceFinal = extraido.LastIndexOf("]  }");
            if (indiceFinal != -1)
                indiceFinal = indiceFinal + 1;
        }
        if (indiceFinal == -1)
        {
            Debug.LogWarning("No se encontro el final del JSON.");
            return null;
        }

        // Cortar justo después del cierre (incluido).
        // NOTA: en el log, "indiceFinal+4" se concatena como texto ("12" + "4" = "124"), no suma.
        // Para que muestre la suma haría falta paréntesis: (indiceFinal + 4).
        Debug.Log("inicio = " + inicio + " | final = " + indiceFinal+4 + " | longitud del array = " + respuestaIA.Length);

        string jsonLimpiado = "";
        // El +4 puede pasarse del final del texto: en ese caso se devuelve todo lo extraído
        if (indiceFinal + 4 > extraido.Length)
            jsonLimpiado = extraido.Substring(0);
        else
            jsonLimpiado = extraido.Substring(0, indiceFinal + 4);
        Debug.Log("Respuesta limpia guardada correctamente.");

        return jsonLimpiado;
    }

    /// <summary>
    /// Devuelve la posición de la ÚLTIMA aparición de la marca en el texto (o -1 si no está).
    /// </summary>
    private static int ConseguirInicio(string respuestaIA, string marcaInicio)
    {
        int inicio = respuestaIA.LastIndexOf(marcaInicio);
        Debug.Log("inicio: " + inicio);

        if (inicio == -1)
            Debug.LogWarning("No se encontro el inicio del JSON. Con marcaInicio: " + marcaInicio);

        return inicio;
    }
}