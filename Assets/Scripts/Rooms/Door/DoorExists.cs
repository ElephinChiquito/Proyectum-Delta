using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Envoltorio para poder serializar una lista de Vector3 con JsonUtility
/// (JsonUtility no serializa listas sueltas en la raíz del JSON).
/// </summary>
[Serializable]
public class Vector3ListWrapper
{
    public List<Vector3> list;
}

/// <summary>
/// Registro de las puertas que existen en el mapa de habitaciones. Cada puerta es un Vector3 donde
/// (x, y) son las coordenadas de la habitación (Map2D) y z es el NÚMERO DE PUERTA:
/// 1 = norte (y+1), 2 = x-1, 3 = x+1, 4 = sur (y-1).
/// <para/>
/// Al añadir una puerta se añade automáticamente la puerta contraria de la habitación vecina
/// (por ejemplo, la 1 de (0,0) crea la 4 de (0,1)), y al quitarla se quitan las dos.
/// Se guarda en PermanentInfo/DoorList.json.
/// </summary>
public class DoorExists : MonoBehaviour
{
    // ---------- Estado ----------
    /// <summary>Todas las puertas existentes (incluidas las recíprocas).</summary>
    // NOTA: Contains en una List recorre toda la lista; con pocas puertas no importa.
    public static List<Vector3> doors = new List<Vector3>();
    private static string folderPath;
    private static string filePath;

    // ---------- Carga ----------

    // NOTA: las rutas y la lista se rellenan en Start, pero DoorBehaviour.Start ya consulta "doors".
    // Unity no garantiza el orden entre los Start de scripts distintos: si DoorBehaviour se ejecuta primero,
    // verá la lista vacía y las puertas de la sala 0,0 no aparecerían. Se arregla con un método Init llamado
    // desde StartManager (como ya haces con StartFlyCamera) o con Script Execution Order.
    void Start()
    {
        folderPath = Path.Combine(Application.persistentDataPath, "PermanentInfo");
        filePath = Path.Combine(folderPath, "DoorList.json");
        Directory.CreateDirectory(folderPath);

        if (File.Exists(filePath))
        {
            string json = File.ReadAllText(filePath);
            Vector3ListWrapper wrapper = JsonUtility.FromJson<Vector3ListWrapper>(json);

            if (wrapper != null && wrapper.list != null)
            {
                doors = wrapper.list;
                Debug.Log("Puertas cargadas: " + doors.Count);
            }
            else
            {
                Debug.LogWarning("Archivo JSON vacío o malformado.");
                doors = new List<Vector3>();
            }
        }
        else
        {
            doors = new List<Vector3>();
            SaveDoors(filePath); // crear archivo vacío
        }
    }

    // ---------- Consulta y modificación ----------

    /// <summary>True si existe la puerta (x, y, número de puerta).</summary>
    public static bool exists(Vector3 xyz) => doors.Contains(xyz);

    /// <summary>Añade una puerta y la puerta recíproca de la habitación vecina, y guarda.</summary>
    public static void add(Vector3 xyz)
    {
        if (!doors.Contains(xyz))
        {
            doors.Add(xyz);
            // Puerta contraria en la habitación de al lado
            switch (xyz.z)
            {
                case 1: doors.Add(new Vector3(xyz.x, xyz.y + 1, 4)); break;
                case 2: doors.Add(new Vector3(xyz.x - 1, xyz.y, 3)); break;
                case 3: doors.Add(new Vector3(xyz.x + 1, xyz.y, 2)); break;
                case 4: doors.Add(new Vector3(xyz.x, xyz.y - 1, 1)); break;
            }
            // NOTA: aquí se vuelve a construir la ruta, mientras que remove usa el campo filePath.
            // Mejor usar siempre filePath (y asegurarse de que está inicializado).
            SaveDoors(Path.Combine(Application.persistentDataPath, "PermanentInfo", "DoorList.json"));
        }
    }

    /// <summary>Quita una puerta y su recíproca, y guarda.</summary>
    public static void remove(Vector3 xyz)
    {
        if (doors.Contains(xyz))
        {
            doors.Remove(xyz);
            switch (xyz.z)
            {
                case 1: doors.Remove(new Vector3(xyz.x, xyz.y + 1, 4)); break;
                case 2: doors.Remove(new Vector3(xyz.x - 1, xyz.y, 3)); break;
                case 3: doors.Remove(new Vector3(xyz.x + 1, xyz.y, 2)); break;
                case 4: doors.Remove(new Vector3(xyz.x, xyz.y - 1, 1)); break;
            }
            SaveDoors(filePath);
        }
    }

    // ---------- Guardado ----------

    // NOTA: el parámetro "filePath" tiene el mismo nombre que el campo estático y lo oculta (shadowing).
    // Funciona, pero confunde; renómbralo (por ejemplo, ruta).
    private static void SaveDoors(string filePath)
    {
        Vector3ListWrapper wrapper = new Vector3ListWrapper { list = doors };
        string json = JsonUtility.ToJson(wrapper, true);
        File.WriteAllText(filePath, json);
        Debug.Log("Guardado DoorList.json con " + doors.Count + " puertas.");
    }
}