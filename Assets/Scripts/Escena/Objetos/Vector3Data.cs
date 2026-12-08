using System;

/// <summary>
/// Vector 3D propio y serializable para el JSON de las salas.
/// Se usa en lugar de UnityEngine.Vector3 para controlar exactamente
/// el formato que escribe/lee JsonUtility: { "x": 0, "y": 0, "z": 0 }.
/// </summary>
[Serializable]
public class Vector3Data
{
    // ---------- Datos (se serializan al JSON) ----------
    public float x;
    public float y;
    public float z;

    // ---------- Constructor ----------

    /// <summary>Constructor por comodidad: crea el vector a partir de sus tres componentes.</summary>
    public Vector3Data(float x, float y, float z)
    {
        this.x = x;
        this.y = y;
        this.z = z;
    }

    // ---------- Conversiones ----------

    /// <summary>Convierte este dato a un Vector3 de Unity (para colocar objetos en escena).</summary>
    public UnityEngine.Vector3 ToVector3()
    {
        return new UnityEngine.Vector3(x, y, z);
    }

    /// <summary>Crea un Vector3Data a partir de un Vector3 de Unity (para guardar la escena).</summary>
    public static Vector3Data FromVector3(UnityEngine.Vector3 vector)
    {
        return new Vector3Data(vector.x, vector.y, vector.z);
    }
}