using System.IO;
using TMPro;
using UnityEngine;

/// <summary>
/// Datos permanentes del usuario (se guardan en VariablesLoader.json y sobreviven entre sesiones):
/// carpeta de objetos, estado del tutorial, idioma, modos de movimiento, última sala...
/// </summary>
[System.Serializable]
public class PermanentData
{
	/// <summary>True si el usuario ya eligió la carpeta de objetos personalizados.</summary>
	public bool folderPicked;
	/// <summary>Ruta de la carpeta de objetos personalizados.</summary>
	public string folderPath;

	// La idea: al principio se muestra el tutorial; al completarlo pasa a true.
	// Para repetirlo, se pone a false (igual que con folderPicked) y se reinicia la ventana.
	/// <summary>True si el tutorial ya se completó o se saltó.</summary>
	public bool tutorialPlayed;

	// NOTA: idioma y modos son strings ("español"/"english", "relative"/"absolute", "hold"/"not hold").
	// Funciona, pero un typo no da error de compilación. Un enum o un bool sería más seguro.
	/// <summary>Idioma de la interfaz: "español" o "english".</summary>
	public string language;
	/// <summary>Modo de movimiento en el editor: "relative" o "absolute".</summary>
	public string movementType;
	/// <summary>Si mantener la tecla repite el movimiento: "hold" o "not hold".</summary>
	public string movementHold;
	/// <summary>Última sala en la que estuvo el usuario (índice de RoomSorroundings).</summary>
	public int roomNumber;
	/// <summary>True = modo editor (cámara libre); false = modo alumno (primera persona con físicas).</summary>
	public bool freeCamera;

	/// <summary>Valores por defecto para la primera vez que se abre el programa.</summary>
	public static PermanentData GenerateFirstInstance()
	{
		return new PermanentData
		{
			folderPicked = false,
			folderPath = Application.persistentDataPath, // por defecto, donde se guardan los demás JSON
			tutorialPlayed = false,
			language = "español",
			movementType = "relative",
			movementHold = "not hold",
			freeCamera = true,
			roomNumber = 0
		};
	}
}

/// <summary>
/// Carga y guarda PermanentData en Application.persistentDataPath/PermanentInfo/VariablesLoader.json.
/// Mantiene una copia estática (Data) accesible desde cualquier script.
/// Primer paso de la cadena de arranque (ver StartManager).
/// </summary>
// NOTA: la clase solo tiene miembros estáticos; declararla "static class" evita instanciarla por error.
public class VariablesLoader
{
	// ---------- Rutas ----------
	private static string folderPath = Path.Combine(Application.persistentDataPath, "PermanentInfo");
	public static string filePath = Path.Combine(folderPath, "VariablesLoader.json");

	/// <summary>Datos cargados. Será null hasta que se llame a LoadOrCreate.</summary>
	public static PermanentData Data;

	// ---------- Carga y guardado ----------

	/// <summary>
	/// Si existe el fichero, lo carga; si no, crea uno nuevo con los valores por defecto.
	/// </summary>
	public static void LoadOrCreate()
	{
		if (Data != null) { return; }
		
		Directory.CreateDirectory(folderPath);

		if (File.Exists(filePath))
		{
			string json = File.ReadAllText(filePath);
			Data = JsonUtility.FromJson<PermanentData>(json);

			// Siempre se arranca en modo editor
			Data.freeCamera = true;

			// NOTA: si añades un campo nuevo a PermanentData, un fichero antiguo no lo tendrá y JsonUtility
			// lo dejará en su valor por defecto de C# (null, 0, false), NO el de GenerateFirstInstance.
			// Ejemplo: un "language" null haría fallar IsEnglish(). Conviene rellenar los vacíos tras cargar.
			Debug.Log("Archivo de variables permanentes cargado correctamente.");
		}
		else
		{
			Data = PermanentData.GenerateFirstInstance();
			Save(); // guardar los valores por defecto
			Debug.Log("Archivo de variables permanentes creado por primera vez.");
		}
	}

	/// <summary>Guarda Data en el fichero (se llama cada vez que cambia algo permanente).</summary>
	public static void Save()
	{
		string json = JsonUtility.ToJson(Data, true);
		File.WriteAllText(filePath, json);
		Debug.Log("Archivo de variables permanentes guardado.");
	}

	// ---------- Idioma ----------

	/// <summary>True si el idioma actual es inglés (cualquier valor distinto de "español").</summary>
	public static bool IsEnglish()
	{
		if (Data.language.Equals("español"))
			return false;
		else
			return true;
	}

	/// <summary>
	/// Pone en un texto de la UI la versión inglesa o española según el idioma actual.
	/// </summary>
	// NOTA: el parámetro "español" lleva ñ; es válido en C#, pero conviene evitar caracteres no ASCII en identificadores.
	public static void ChangeAccordingToLanguage(TextMeshProUGUI TMP, string english, string español)
	{
		if (IsEnglish())
			TMP.text = english;
		else
			TMP.text = español;
	}
}