using System;
using UnityEngine;

/// <summary>
/// Modelo de datos de un objeto de la sala tal y como se guarda en el JSON.
/// Es la clase base: Activity (y sus subclases) heredan de ella.
/// Lo escribe la IA (con "rotation" en texto) o lo escribe SaveScene (con "rotationExacta").
/// </summary>
[Serializable]
public class Objeto3D
{
    // ---------- Datos (se serializan al JSON) ----------

    /// <summary>Nombre del prefab (sin "(Clone)"). Es lo que usa el generador para instanciarlo.</summary>
    public string type;

    /// <summary>Posición del objeto en el mundo.</summary>
    public Vector3Data position;

    /// <summary>Escala uniforme (un solo número, se aplica igual a X, Y y Z).</summary>
    public float scale;

    /// <summary>Orientación en texto: "north" / "east" / "south" / "west". La escribe la IA.</summary>
    public string rotation;

    /// <summary>Rotación exacta en Quaternion. La escribe SaveScene porque un objeto con físicas puede acabar con cualquier giro.</summary>
    public Quaternion rotationExacta;

    /// <summary>Texto del diálogo. Solo lo usan los NPCs.</summary>
    public string dialog;

    /// <summary>Si el objeto tiene físicas activadas (se puede agarrar/mover en modo alumno).</summary>
    public bool physics;

    // NOTA: este campo no se usa en ningún script que me has pasado.
    // Si es un resto de una versión antigua, se puede borrar (así el JSON queda más limpio).
    public string[] test;

    // ---------- Propiedades ----------

    /// <summary>
    /// Rotación final que se aplica en escena. Prioridad:
    /// 1) si hay texto en "rotation", se traduce a Euler (north = 0º, east = 90º, south = 180º, west = 270º);
    /// 2) si no, se usa "rotationExacta";
    /// 3) si tampoco hay dato (todo a 0, que no es un Quaternion válido), se devuelve identity.
    /// </summary>
    public Quaternion Rotation
    {
        get
        {
            // Caso 1: rotación en texto (viene de la IA)
            if (!string.IsNullOrEmpty(rotation))
            {
                switch (rotation.ToLower())
                {
                    case "east":  return Quaternion.Euler(0, 90, 0);
                    case "south": return Quaternion.Euler(0, 180, 0);
                    case "west":  return Quaternion.Euler(0, 270, 0);
                    default:      return Quaternion.identity;   // "north" y cualquier valor desconocido
                }
            }

            // Caso 2 y 3: rotación exacta (viene de SaveScene).
            // Si el JSON no la trae, JsonUtility la deja en (0,0,0,0), que no es un Quaternion válido.
            bool sinDato = rotationExacta.x == 0 && rotationExacta.y == 0
                        && rotationExacta.z == 0 && rotationExacta.w == 0;
            return sinDato ? Quaternion.identity : rotationExacta;
        }
    }

    // ---------- Constructores ----------

    /// <summary>Constructor vacío. Necesario para que JsonUtility pueda crear el objeto al deserializar.</summary>
    public Objeto3D() {}

    /// <summary>Constructor base: tipo, posición, escala y físicas (sin rotación).</summary>
    public Objeto3D(string type, Vector3Data position, float scale, bool physics)
    {
        this.type = type; this.position = position;
        this.scale = scale; this.physics = physics;
    }

    /// <summary>Con rotación en texto ("north", "east"...).</summary>
    public Objeto3D(string type, Vector3Data position, float scale, string rotation, bool physics)
    : this(type, position, scale, physics)
    { this.rotation = rotation; }

    /// <summary>Con rotación en grados Euler (se convierte a Quaternion).</summary>
    public Objeto3D(string type, Vector3Data position, float scale, Vector3Data rotation, bool physics)
    : this(type, position, scale, physics)
    { rotationExacta = Quaternion.Euler(rotation.x, rotation.y, rotation.z); }

    /// <summary>Con rotación Euler y diálogo (NPC).</summary>
    public Objeto3D(string type, Vector3Data position, float scale, Vector3Data rotation, string dialog, bool physics)
    : this(type, position, scale, rotation, physics)
    { this.dialog = dialog; }

    /// <summary>Con rotación en texto y diálogo (NPC).</summary>
    public Objeto3D(string type, Vector3Data position, float scale, string rotation, string dialog, bool physics)
    : this(type, position, scale, rotation, physics)
    { this.dialog = dialog; }
}