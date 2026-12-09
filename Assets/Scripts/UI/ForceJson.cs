using TMPro;
using UnityEngine;
using System.Linq;

/// <summary>
/// Botón "forzar JSON" del menú: toma la respuesta de la IA pegada en el campo de texto,
/// extrae el JSON, enseña un resumen en pantalla (Clippy) y, si es válido, lo guarda como historial.
/// </summary>
public class ForceJson : MonoBehaviour
{
	// ---------- Referencias (Inspector) ----------

	/// <summary>Campo de texto donde el usuario pega la respuesta de la IA.</summary>
	[SerializeField] public TMP_InputField tmpro;
	/// <summary>Texto donde se muestra el resumen o el error.</summary>
	[SerializeField] public TextMeshProUGUI clippyDisplay;
	/// <summary>Muestra temporalmente un aviso tras cargar.</summary>
	[SerializeField] public ObjectTimer objectTimer;

	// ---------- Estado ----------

	// True si ClippyScript pudo leer el JSON
	private bool success = false;

	// JSON extraído de la respuesta (null si no se encontró)
	string respuestaLimpia;

	// True si hubo un error que impide cargar el JSON
	// NOTA: es static sin necesidad (solo se usa en esta clase). Podría ser un campo normal.
	static bool errorNoCargarJson = false;

	// ---------- Métodos ----------

	/// <summary>
	/// Flujo del botón: extrae el JSON -> muestra el resumen -> guarda el historial si no hubo error.
	/// </summary>
	public void ForceJsonCreation()
	{
		respuestaLimpia = ExtraccionJSON.ExtraerObjetos(tmpro.text);
		Debug.Log("respuestaLimpia: " + respuestaLimpia);
		ClippyScript();

		if (!errorNoCargarJson)
		{
			// NOTA: GuardarRespuestaForzada vuelve a ejecutar ExtraerObjetos sobre el texto original,
			// o sea que la extracción se hace dos veces.
			GestorHistorialIA.GuardarRespuestaForzada(tmpro.text);
		}
		else
		{
			Debug.LogWarning("ErrorNoCargarJson " + errorNoCargarJson);
		}
		if (success)
		{
			// Vaciar el campo y mostrar el aviso temporal
			tmpro.SetTextWithoutNotify("");
			objectTimer.IniciarMostrado();
		}
	}

	/// <summary>
	/// Valida el JSON extraído y escribe en pantalla un resumen (objetos con su posición y la actividad)
	/// o un mensaje de error. Si algún "type" no existe, lo avisa pero NO impide guardar.
	/// </summary>
	public void ClippyScript()
	{
		success = false;
		errorNoCargarJson = false;

		string res = "Objects: \n";

		Debug.Log($"respuestaLimpia == null ¿? -> {respuestaLimpia}");

		// ---- Caso 1: no se encontró JSON ----
		if (respuestaLimpia == null)
		{
			// NOTA: VariablesLoader.IsEnglish() ya hace esta comprobación.
			if (VariablesLoader.Data.language.Equals("english"))
			{
				clippyDisplay.SetText("Seems like there's a problem with the response you are trying to push. \n The response wasn't correctly formatted or did not contain the Json. Please make sure the response is complete");
			}
			else
			{
				clippyDisplay.text = "Parece que hubo un problema al intentar cargar la respuesta de la IA que estás intentado meter. \n La respuesta no tiene el formato correcto o no contiene el Json. Por favor asegurese de que la respuesta de la IA está completa";
			}
			errorNoCargarJson = true;
		}
		// ---- Caso 2: hay JSON, resumirlo ----
		else
		{
			// NOTA: si el JSON está mal formado, Cargar puede lanzar excepción. Se podría envolver en try/catch.
			Escena3D escena = Escena3D.Cargar(respuestaLimpia);

			foreach (Objeto3D objeto in escena.objects)
			{
				// NOTA: aquí se compara el type tal cual con mainObjects, pero CrearObjeto lo pasa a minúsculas.
				// Un type "Tree" daría aviso aquí aunque luego se crearía bien. Conviene unificar el criterio.
				if (GeneradorDeEscena3D.mainObjects.Contains(objeto.type) || GeneradorDeEscena3D.customObjects.Contains(objeto.type))
				{
					res += " - " + objeto.type + "  x: " + objeto.position.x + "  y: " + objeto.position.y + "  z: " + objeto.position.z + "\n";
				}
				else
				{
					// Objeto inexistente: el aviso se pone al principio del texto
					if (VariablesLoader.Data.language.Equals("english"))
					{
						res = "WARNING, you are trying to load an object that does not exist: " + objeto.type + "\n" + res;
					}
					else
					{
						res = "¡ERROR!, estás intentado cargar un objeto que no existe: " + objeto.type + "\n" + res;
					}
				}
			}

			// La actividad del JSON no es un objeto de la lista: se muestra aparte
			if (!escena.ActivityEmpty())
			{
				Activity activity = escena.activity;
				res += "Activity: \n - " + activity.type + "  x: " + activity.position.x + "  y: " + activity.position.y + "  z: " + activity.position.z + "\n";
			}

			clippyDisplay.text = res;
			success = true;
		}
	}
}