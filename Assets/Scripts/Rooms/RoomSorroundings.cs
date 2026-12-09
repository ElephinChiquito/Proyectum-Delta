using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gestiona los "alrededores" de la sala: varios decorados hijos de un objeto contenedor, de los que
/// solo uno está activo a la vez. El elegido se guarda en VariablesLoader.Data.roomNumber.
/// StartManager lo inicia y lo configura con el último valor guardado.
/// </summary>
// NOTA: "Sorroundings" tiene una errata (Surroundings). Si lo corriges, hazlo desde el editor/IDE para no
// perder las referencias del Inspector.
public class RoomSorroundings : MonoBehaviour
{
	/// <summary>Objeto padre cuyos hijos son los distintos decorados.</summary>
	[SerializeField] GameObject surroundingRooms;

	// Lista con los hijos de surroundingRooms (se rellena en Start)
	private List<GameObject> roomsList;

	// NOTA: es un Start "de Unity" que además se llama a mano desde StartManager, así que se ejecuta dos veces.
	// Conviene renombrarlo a Init (y llamarlo solo desde StartManager).
	/// <summary>Construye la lista de decorados a partir de los hijos del contenedor.</summary>
	public void Start()
	{
		Debug.Log("starting RoomSorrounding and roomsList");
		roomsList = new List<GameObject>();
		foreach (Transform child in surroundingRooms.transform)
		{
			roomsList.Add(child.gameObject);
		}
	}

	/// <summary>
	/// Activa el decorado indicado y desactiva los demás. Guarda la elección como dato permanente.
	/// </summary>
	/// <param name="roomNumber">Índice del decorado (posición del hijo en el contenedor).</param>
	// NOTA 1: si roomsList es null solo se avisa y el código sigue, así que lanzaría NullReferenceException en el foreach.
	// Después del aviso debería haber un "return" (o inicializar la lista).
	// NOTA 2: si roomNumber es mayor o igual que el número de decorados (por ejemplo, un valor guardado de una
	// versión con más decorados), roomsList[roomNumber] lanza IndexOutOfRange. Conviene validar el rango.
	public void setSorroundingRoom(int roomNumber)
	{
		if (roomsList == null) { Debug.Log("roomList IS NULL"); }
		foreach (GameObject child in roomsList)
		{
			child.SetActive(false);
		}
		roomsList[roomNumber].SetActive(true);
		VariablesLoader.Data.roomNumber = roomNumber;
		VariablesLoader.Save();
	}
}