using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Modelo de datos de una sala completa: lista de objetos + una actividad opcional.
/// Sabe cargarse desde un JSON (Cargar) y volcarse a JSON (ToJson).
/// <para/>
/// PROBLEMA QUE RESUELVE: JsonUtility no soporta polimorfismo. Si "activity" fuese un campo
/// serializado de tipo Activity, se perderían los datos de TestActivityData / PedestalActivityData.
/// Solución: "activity" se marca [NonSerialized] y se lee/escribe a mano en Cargar y ToJson.
/// </summary>
[Serializable]
public class Escena3D
{
    // ---------- Datos ----------

    /// <summary>Objetos decorativos, físicos y NPCs de la sala. JsonUtility los gestiona solo.</summary>
    public List<Objeto3D> objects = new List<Objeto3D>();

    /// <summary>Actividad de la sala (como máximo una). No se serializa automáticamente: ver Cargar/ToJson.</summary>
    [NonSerialized] public Activity activity;

    // ---------- Wrappers privados de lectura ----------
    // Clases mínimas cuyo único fin es que JsonUtility lea SOLO la parte "activity" del JSON
    // con el tipo concreto que queramos.

    /// <summary>Lee solo el campo "type" de la actividad.</summary>
    [Serializable] class TipoActivity { public string type; }
    /// <summary>Envuelve el "activity" para leer solo su type.</summary>
    [Serializable] class WrapTipo     { public TipoActivity activity; }
    /// <summary>Envuelve el "activity" leyéndolo como actividad de test.</summary>
    [Serializable] class WrapTest     { public TestActivityData activity; }
    /// <summary>Envuelve el "activity" leyéndolo como actividad de pedestal.</summary>
    [Serializable] class WrapPedestal { public PedestalActivityData activity; }

    // ---------- Carga ----------

    /// <summary>
    /// Crea una Escena3D a partir de un JSON. Lo hace en 3 pasos:
    /// 1) deserializa los objetos (la actividad se ignora por ser [NonSerialized]);
    /// 2) lee solo el "type" de la actividad;
    /// 3) según el type, vuelve a leer la actividad con su clase concreta y la asigna a mano.
    /// </summary>
    /// <param name="json">JSON ya limpio (salida de ExtraccionJSON).</param>
    /// <returns>La escena cargada. Si no hay actividad en el JSON, escena.activity queda en null.</returns>
    public static Escena3D Cargar(string json)
    {
        // Paso 1: objetos
        Escena3D escena = JsonUtility.FromJson<Escena3D>(json);

        // Paso 2: leer solo el type de la actividad (si no hay "activity" en el JSON, tipo será null)
        string tipo = JsonUtility.FromJson<WrapTipo>(json).activity?.type;
        Debug.Log("type de la actividad: " + tipo);

        // Paso 3: leer la actividad con su clase concreta
        // NOTA: cada actividad nueva necesita un wrapper nuevo y un case nuevo aquí.
        switch (tipo)
        {
            case TestActivityData.TYPE:
                TestActivityData aux = JsonUtility.FromJson<WrapTest>(json).activity;
                escena.activity = aux;
                break;

            case PedestalActivityData.TYPE:
                PedestalActivityData aux2 = JsonUtility.FromJson<WrapPedestal>(json).activity;
                escena.activity = aux2;
                break;

            default:
                if (!string.IsNullOrEmpty(tipo))
                    UnityEngine.Debug.LogWarning("Tipo de actividad desconocido: " + tipo);
                break;   // sin "activity" en el JSON, escena.activity queda en null
        }
        return escena;
    }

    // ---------- Guardado ----------

    /// <summary>
    /// Convierte la escena a JSON. Como "activity" no se serializa sola,
    /// se serializa aparte (con su tipo real, así sale "questions" u "objectiveGo")
    /// y se pega antes de la última llave del JSON de los objetos.
    /// </summary>
    public string ToJson()
    {
        // Objetos: "activity" no sale porque es [NonSerialized]
        string json = JsonUtility.ToJson(this, true);
        if (activity == null) return json;

        // A nivel raíz, ToJson usa el tipo real, así que sí incluye los campos de la subclase
        string actJson = JsonUtility.ToJson(activity, true);

        // NOTA: este "pegado" a mano depende de que el JSON termine en '}'.
        // Funciona porque JsonUtility siempre genera ese formato, pero es frágil si cambiase.
        int fin = json.LastIndexOf('}');
        return json.Substring(0, fin).TrimEnd() + ",\n\"activity\": " + actJson + "\n}";
    }

    // ---------- Utilidades ----------

    /// <summary>True si la escena no tiene actividad (null o sin type).</summary>
    public bool ActivityEmpty() { return activity == null || string.IsNullOrEmpty(activity.type); }
}