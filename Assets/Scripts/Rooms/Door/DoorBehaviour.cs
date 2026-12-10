using UnityEngine;
using System.IO;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// Comportamiento de una puerta ("door 1" a "door 4"). Dos funciones:
/// - ToggleShow: en el menú, crea o quita la puerta de la habitación actual (se guarda en DoorExists).
/// - Travel: al hacer clic sobre ella en la sala, viaja a la habitación vecina (guarda la actual, la limpia,
///   mueve la cámara, carga la nueva y actualiza qué puertas se ven).
/// <para/>
/// Numeración (ver DoorExists): 1 = norte (Y+), 2 = X-, 3 = X+, 4 = sur (Y-).
/// El número de puerta sale del NOMBRE del objeto raíz ("door N"); si renombras las puertas, esto se rompe.
/// </summary>
public class DoorBehaviour : MonoBehaviour
{
    #region Campos (Inspector)

    [SerializeField] TextMeshProUGUI UITextPosition;   // texto "ROOM x: y:"
    [SerializeField] Image xImage;                     // "X" de esta puerta en el menú
    [SerializeField] Camera cam;
    [SerializeField] DoorChapuza doorChapuza;          // controla las 4 "X" a la vez
	[SerializeField] private CharacterController playerController; // Para desplazar el player en phi

    #endregion

    #region Inicio

    /// <summary>
    /// Al arrancar, la puerta se oculta y solo se muestra si existe en la sala (0,0).
    /// </summary>
    // NOTA: consulta DoorExists.doors, que se rellena en DoorExists.Start. Si ese Start no se ha ejecutado
    // todavía, la lista estará vacía (ver nota en DoorExists).
    public void Start()
    {
        this.transform.root.gameObject.SetActive(false);
        xImage.gameObject.SetActive(false);

        // "door N" -> N (desde el carácter 5 en adelante)
        int doorNumber = int.Parse(this.transform.root.name.Substring(5));
        if (DoorExists.exists(new Vector3(0, 0, doorNumber)))
        {
            this.transform.root.gameObject.SetActive(true);
            xImage.gameObject.SetActive(true);
        }
    }

    #endregion

    #region Crear / quitar puerta (menú)

    /// <summary>
    /// Alterna la existencia de esta puerta en la sala actual: la muestra/oculta, muestra/oculta su "X"
    /// y la añade/quita de DoorExists (con su puerta recíproca).
    /// </summary>
    public void ToggleShow()
    {
        Vector3 selectedDoor = new Vector3(Map2D.x, Map2D.y, WhichDoor());
        if (this.transform.root.gameObject.activeSelf)
        {
            this.transform.root.gameObject.SetActive(false);
            xImage.gameObject.SetActive(false);
            DoorExists.remove(selectedDoor);
        }
        else
        {
            this.transform.root.gameObject.SetActive(true);
            xImage.gameObject.SetActive(true);
            DoorExists.add(selectedDoor);
        }
    }

    /// <summary>Número de la puerta (1-4) según el nombre de su objeto raíz; -1 si el nombre no es válido.</summary>
    // NOTA: Start usa int.Parse sobre el nombre y aquí un switch: la misma información leída de dos maneras.
    // Basta con un único método (o un campo [SerializeField] int doorNumber en el Inspector).
    public int WhichDoor()
    {
        switch (this.transform.root.gameObject.name)
        {
            case "door 1": return 1;
            case "door 4": return 4;
            case "door 3": return 3;
            case "door 2": return 2;
            default: return -1;
        }
    }

    /// <summary>Dirección cardinal de la puerta como texto.</summary>
    // NOTA: aquí 2 = "east" y 3 = "west", pero en Travel (y en DoorExists.add) la puerta 2 va a X-1 (oeste del mapa)
    // y la 3 a X+1 (este). Si este método se usa en algún sitio, comprueba que no esté intercambiado.
    public string WhichDoorString()
    {
        switch (WhichDoor())
        {
            case 1: return "north";
            case 2: return "east";
            case 3: return "west";
            case 4: return "south";
            default: return "north";
        }
    }

    #endregion

    #region Viajar

    /// <summary>
    /// Viaja a la habitación vecina: guarda y limpia la actual, mueve la cámara a la entrada de la nueva,
    /// carga su fichero (si existe) y actualiza qué puertas están visibles.
    /// </summary>
    public void Travel()
    {
        // Guardar la sala actual y borrar lo generado.
        // NOTA: CleanScene usa Destroy, que se aplica al final del frame; CrearEscena se ejecuta en este mismo frame,
        // así que los objetos de la sala vieja siguen existiendo un momento. Si una actividad Pedestal busca su objetivo
        // por nombre, podría enlazar con un objeto de la sala anterior que tenga el mismo nombre.
        GeneradorDeEscena3D.SaveScene();
        GeneradorDeEscena3D.CleanScene();

        // Posición de entrada de la cámara en la sala nueva, según la puerta usada
        // NOTA: estos números a mano (y la altura 1.824083f, repetida en FlyCamera) se pueden sustituir por
        // objetos vacíos en la escena (puntos de entrada) o por constantes compartidas.
        Vector3 camOffsetTravelNorth = new Vector3(0.000000f, 1.824083f, -10.39104f); // 0.000000  1.824083 -10.39104
        Vector3 camOffsetTravelSouth = new Vector3(0.000000f, 1.824083f, 10.74686f);  // 0.000000  1.824083  10.74686
        Vector3 camOffsetTravelWest = new Vector3(10.74686f, 1.824083f, 0.000000f);   // 10.74686  1.824083  0.000000
        Vector3 camOffsetTravelEast = new Vector3(-10.39104f, 1.824083f, 0.000000f); //-10.39104  1.824083  0.000000

        // Hacia dónde mira la cámara al entrar
        Quaternion camRotationTravelNorth = Quaternion.LookRotation(Vector3.forward);
        Quaternion camRotationTravelSouth = Quaternion.LookRotation(Vector3.back);
        Quaternion camRotationTravelEast = Quaternion.LookRotation(Vector3.right);
        Quaternion camRotationTravelWest = Quaternion.LookRotation(Vector3.left);

        // Actualizar las coordenadas del mapa y colocar la cámara.
        // NOTA 1: FlyCamera reescribe la rotación cada frame desde sus propios yaw/pitch, así que esta rotación
        // se pierde salvo que FlyCamera también actualice esos valores (por ejemplo, con un método público).
        // NOTA 2: en modo alumno, si el CharacterController está activo, asignar transform.position puede ser
        // revertido; hay que desactivarlo un instante, mover y reactivarlo.
		// Nota 3: el player controller se debe desactivar antes de mover
		// Desactivar temporalmente el controlador en modo Phi
		if (playerController != null && !VariablesLoader.Data.freeCamera)
			playerController.enabled = false;
        switch (this.transform.root.gameObject.name)
        {
            case "door 1":
                Map2D.y++;
                cam.transform.root.position = new Vector3(0, 0, 0) + camOffsetTravelNorth;
                cam.transform.root.rotation = camRotationTravelNorth;
                break;
            case "door 4":
                Map2D.y--;
                cam.transform.root.position = new Vector3(0, 0, 0) + camOffsetTravelSouth;
                cam.transform.root.rotation = camRotationTravelSouth;
                break;
            case "door 3":
                Map2D.x++;
                cam.transform.root.position = new Vector3(0, 0, 0) + camOffsetTravelEast;
                cam.transform.root.rotation = camRotationTravelEast;
                break;
            case "door 2":
                Map2D.x--;
                cam.transform.root.position = new Vector3(0, 0, 0) + camOffsetTravelWest;
                cam.transform.root.rotation = camRotationTravelWest;
                break;
        }
		// Reactivar el controlador en modo Phi
		if (playerController != null && !VariablesLoader.Data.freeCamera)
			playerController.enabled = true;

        // Cargar la sala nueva si ya tiene fichero (si no, queda vacía)
        string ruta = Path.Combine(Application.persistentDataPath, "escena " + Map2D.x + "_" + Map2D.y + ".json");
        if (File.Exists(ruta))
        {
            GeneradorDeEscena3D.CrearEscena(Map2D.x, Map2D.y);
        }
        UITextPosition.text = "ROOM x:" + Map2D.x + " y:" + Map2D.y;

        // Actualizar qué puertas se ven en la sala nueva.
        // NOTA: Resources.FindObjectsOfTypeAll<GameObject>() devuelve TODOS los GameObject cargados (también
        // inactivos y, en el editor, assets de prefabs). Es muy costoso y SetActive podría tocar prefabs reales.
        // Mejor guardar las 4 puertas en un array del Inspector y recorrerlo.
        GameObject[] doors = Resources.FindObjectsOfTypeAll<GameObject>();
        foreach (GameObject obj in doors)
        {
            GameObject aux = obj.transform.root.gameObject;

            if (obj.transform.name.Equals("door 1") || obj.transform.name.Equals("door 2") || obj.transform.name.Equals("door 3") || obj.transform.name.Equals("door 4"))
            {
                int doorNumber = int.Parse(obj.transform.name.Substring(5)); // desde el carácter 5 en adelante
                aux.SetActive(false);
                doorChapuza.setXImage(false, doorNumber);

                // Solo se reactiva si la puerta existe en la sala nueva
                if (DoorExists.exists(new Vector3(Map2D.x, Map2D.y, doorNumber)))
                {
                    aux.SetActive(true);
                    doorChapuza.setXImage(true, doorNumber);
                }

                Debug.Log("Puerta " + doorNumber + " Existe ? " + DoorExists.exists(new Vector3(Map2D.x, Map2D.y, doorNumber)));
            }
            // Escena de RV: reposicionar el XR Origin.
            // NOTA: la condición mira el nombre de la RAÍZ, pero se mueve "obj" (cada objeto de la jerarquía del rig),
            // así que todos sus hijos (cámara, mandos...) acabarían en la misma posición. Seguramente se quería mover
            // solo la raíz (aux). Además, buscarlo con FindObjectsOfTypeAll para esto es innecesario.
            if (obj.transform.root.name.Equals("XR Origin (XR Rig)"))
                obj.transform.SetPositionAndRotation(new Vector3(0, 0.1f, 0), Quaternion.identity);
        }
    }

    #endregion
}