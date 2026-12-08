using UnityEngine;
using System.Linq;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Prepara el prompt de sistema que se le da a la IA (para que genere el JSON de la sala)
/// y la lista de objetos disponibles. Se inicia al final de la carga (StartManager.LoadThenStartSystems).
/// </summary>
public class ChatSample : MonoBehaviour
{
	// ---------- Referencias (Inspector) ----------

	/// <summary>Fichero de texto con las instrucciones base del prompt.</summary>
	[SerializeField] private TextAsset systemPromptFile;
	/// <summary>Texto del menú auxiliar donde se muestra la lista de objetos.</summary>
	[SerializeField] public TextMeshProUGUI textAuxMenu;

	// ---------- Estado ----------

	// Prompt final (fichero + lista de objetos permitidos)
	string systemPrompt = "Empty string";

	/// <summary>Nombres de todos los objetos disponibles (propios + personalizados). Lo usa SearchButton.</summary>
	public static List<string> AllObjectsList = new List<string>();

	// ---------- Métodos ----------

	/// <summary>
	/// Construye la lista de objetos disponibles y el prompt de sistema completo.
	/// Debe llamarse DESPUÉS de que CustomObjectsLoader haya terminado.
	/// </summary>
	public void StartChatSample()
	{
		// Objetos propios (Resources/Objetos3D) y personalizados (caché de la carpeta externa)
		GameObject[] prefabs = Resources.LoadAll<GameObject>("Objetos3D");
		string nombres = string.Join(", ", prefabs.Select(p => p.name).ToArray());

		string nombresExternos = string.Join(", ", CustomObjectsLoader.prefabCache.Select(go => go.name));

		// Rellenar la lista global (se limpia en vez de recrearla para mantener la misma referencia:
		// SearchButton guarda esta lista en un campo)
		AllObjectsList.Clear();
		for (int i = 0; i < prefabs.Length; i++) { AllObjectsList.Add(prefabs[i].name); }
		for (int i = 0; i < CustomObjectsLoader.prefabCache.Count; i++) { AllObjectsList.Add(CustomObjectsLoader.prefabCache[i].name); }

		// Prompt = instrucciones del fichero + lista cerrada de "type" permitidos
		systemPrompt = systemPromptFile.text +
			"\n Here are all the objects you are allowed to use; you cannot invent new ones. It is imperative that the \"type\" in the JSON is one of the following: "
			+ nombres + ", " + nombresExternos;

		// Mostrar la lista en el menú
		textAuxMenu.text = "items: " + nombres + ", " + nombresExternos;

		Debug.Log("systemPrompt: " + systemPrompt);
	}

	/// <summary>
	/// Copia el prompt al portapapeles (botón "copiar prompt" del menú) para pegarlo en la IA.
	/// </summary>
	public void CopiarTexto()
	{
		GUIUtility.systemCopyBuffer = systemPrompt + "\n \n \n \n Escribe aquí tu temática a enseñar: ";
		Debug.Log("systemPrompt copiado al portapapeles");
	}
}