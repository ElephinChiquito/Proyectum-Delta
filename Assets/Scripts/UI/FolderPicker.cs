using UnityEngine;
using SFB; // StandaloneFileBrowser
using System.Diagnostics;
using TMPro;

/// <summary>
/// Esto te lo pregunta siempre al iniciar, estaria bien guardar en un json la ruta cuando se cargue, despues, otorgar la posibilidad de cambiar la carpeta con 
/// un boton, pero esto requeriria decirle al usuario que debe cerrar y volver a abrir el proyecto u hacerlo automaticamente con: 
/// using UnityEngine;
/* using System.Diagnostics;
using System.IO;

public class AppRestarter : MonoBehaviour
{
    public static void RestartApplication()
    {
#if UNITY_STANDALONE_WIN
        string exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;

        Process.Start(exePath); // Start a new instance
        Application.Quit();     // Quit the current one
#endif
    }
} */
/// Lo que pasa es que solo es para windows, (aunq a ver, hace mucho se perdio la compatibilidad no?) pero si se quiere, se puede hacer que si no es windows, no se cerraria 
/// pero ponemos un mensaje en grande de que hay que reiniciar la aplicacion y bloquear todo tipo de accion.
/// </summary>
/// <returns></returns>

/// <summary>
/// Gestiona la carpeta de objetos personalizados (modelos .obj / .glb / .gltf del usuario):
/// abre el selector de carpetas, guarda la ruta en PermanentData y permite elegirla de nuevo.
/// Segundo paso de la cadena de arranque (ver StartManager).
/// </summary>
// NOTA: se usa UnityEngine.Debug explícitamente porque "using System.Diagnostics" también tiene una clase Debug.
// NOTA: StandaloneFileBrowser solo funciona en escritorio. En la escena de RV (por ejemplo, en un visor Android)
// habrá que usar otro mecanismo para elegir la carpeta.
public class FolderPicker : MonoBehaviour
{
	// ---------- Referencias y estado ----------

	/// <summary>Texto de la UI donde se muestra la ruta elegida.</summary>
	[SerializeField] public TextMeshProUGUI folderPathTextInstance;
	/// <summary>Copia estática del texto anterior (se asigna en Awake) para usarla desde métodos estáticos.</summary>
	public static TextMeshProUGUI folderPathText;
	/// <summary>Resultado del selector de carpetas (vacío si el usuario cancela).</summary>
	public static string[] directoryPath;

	// Mensaje de aviso que se muestra/oculta (ver CycleMessageForRepickFolderPath)
	[SerializeField] GameObject messageForRepickFolderPath;

	// Ideas pendientes sobre la carpeta (antes en un comentario largo):
	// - Guardar la ruta en JSON al elegirla (YA hecho con VariablesLoader).
	// - Permitir cambiarla con un botón, lo que obliga a reiniciar el programa: ahora se hace
	//   con RePickFolderPath, solo en Windows. En otros sistemas habría que mostrar un mensaje
	//   grande de "reinicia la aplicación" y bloquear cualquier acción.

	// ---------- Unity ----------

	void Awake()
	{
		folderPathText = folderPathTextInstance;
		messageForRepickFolderPath.SetActive(false);
	}

	// ---------- Selección de carpeta ----------

	/// <summary>
	/// Si todavía no se eligió carpeta, abre el selector y guarda la ruta en VariablesLoader.
	/// Si ya se eligió, no hace nada.
	/// </summary>
	public static void InitializeForGettingFolderPath()
	{
		if (!VariablesLoader.Data.folderPicked)
		{
			directoryPath = StandaloneFileBrowser.OpenFolderPanel("Selecciona la carpeta con sus modelos personales", "", false);
			if (directoryPath.Length > 0)
			{
				VariablesLoader.Data.folderPicked = true;
				VariablesLoader.Data.folderPath = directoryPath[0];
				VariablesLoader.Save();

				UnityEngine.Debug.Log("Ruta seleccionada: " + directoryPath[0] + " Y tambien guardada en: " + VariablesLoader.filePath);
			}
			// NOTA: si el usuario cancela, folderPicked sigue en false y se usa la ruta por defecto,
			// pero no hay aviso alguno en este caso (el log de abajo se escribe siempre).
		}
		else
		{
			UnityEngine.Debug.Log("Carpeta ya existente y seleccionada.");
		}

		// NOTA: este log está fuera del if/else, así que se escribe SIEMPRE, incluso si sí se eligió carpeta.
		// Debería ir dentro de "if (directoryPath.Length > 0) ... else".
		UnityEngine.Debug.Log("No se seleccionó ninguna carpeta.");
	}

	/// <summary>
	/// Marca la carpeta como "no elegida" y reinicia el programa para que vuelva a preguntar.
	/// Solo funciona en Windows (en el editor de Unity no hace nada).
	/// </summary>
	public void RePickFolderPath()
	{
		VariablesLoader.Data.folderPicked = false;
		VariablesLoader.Save();

#if UNITY_STANDALONE_WIN
		string exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;

		Process.Start(exePath); // abrir una instancia nueva
		Application.Quit();     // cerrar la actual
#endif
	}

	/// <summary>Muestra u oculta el mensaje que avisa de que hay que reiniciar para cambiar la carpeta.</summary>
	public void CycleMessageForRepickFolderPath()
	{
		messageForRepickFolderPath.SetActive(!messageForRepickFolderPath.activeSelf);
	}

	/// <summary>Escribe en la UI la ruta guardada de la carpeta.</summary>
	public static void DisplayPathOnText()
	{
		folderPathText.text = VariablesLoader.Data.folderPath;
	}
}