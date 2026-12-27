using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Text.RegularExpressions;
using System.Linq;

/// <summary>
/// Diálogo de un NPC. El texto completo se divide en frases (cada punto separa una frase) y cada
/// interacción muestra la siguiente en un globo sobre el NPC (mirando hacia la cámara) y la lee en voz alta.
/// Al llegar a la última frase, vuelve a empezar.
/// Lo llama FlyCamera.CheckInteractionWithMouseLeft (clic sobre el NPC).
/// </summary>
public class NpcDialog : MonoBehaviour
{
	#region Campos

	/// <summary>Texto completo del diálogo (lo rellena GeneradorDeEscena3D desde el JSON).</summary>
	[TextArea(2, 5)] public string textoDialogo;

	// ---------- Referencias (Inspector) ----------
	[SerializeField] Canvas canvas;                 // canvas en el mundo con el globo de texto
	[SerializeField] TextMeshProUGUI stepsTMP;      // contador "frase actual / total"
	public TextMeshProUGUI textoUI;                 // texto de la frase actual

	// ---------- Estado ----------
	GameObject camPlayer;                           // cámara hacia la que se orienta el globo
	private string[] segmentos;                     // frases del diálogo
	private int step = 0;                           // frase que toca mostrar
	private bool showingDialog = false;             // true mientras el globo está visible

	#endregion

	#region Unity

	private void Start()
	{
		// Por defecto, el globo está oculto
		// NOTA: el RawImage está en el mismo GameObject que el Canvas, así que esto equivale a
		// canvas.gameObject.SetActive(false) (y lo mismo en MostrarDialogo y OcultarDialogo).
		textoUI.text = "";
		canvas.GetComponent<RawImage>().gameObject.SetActive(false);

		// NOTA: GameObject.Find por nombre es frágil (y no sirve si la cámara se llama distinto en la escena de RV).
		// Mejor una referencia serializada, o la cámara principal.
		camPlayer = GameObject.Find("Flying UI Camera");
	}

	// NOTA: los mensajes de Unity (Update, Start...) no necesitan ser public.
	public void Update()
	{
		// Mientras el globo es visible, orientarlo para que el texto se lea desde la cámara
		if (showingDialog)
		{
			Vector3 direccion = canvas.gameObject.transform.position - camPlayer.transform.position;
			canvas.gameObject.transform.rotation = Quaternion.LookRotation(direccion);
		}
	}

	// NOTA: FlyCamera ya llama a Interact() al hacer clic sobre el NPC. Si OnMouseDown también se dispara
	// (con el cursor bloqueado puede detectar el centro de la pantalla), cada clic avanzaría DOS frases.
	// Conviene probarlo y dejar solo uno de los dos caminos.
	private void OnMouseDown()
	{
		Interact();
	}

	#endregion

	#region Diálogo

	/// <summary>
	/// Punto de entrada de la interacción: parte el diálogo en frases, lo lee en voz alta,
	/// muestra la frase actual y avanza a la siguiente (o vuelve a la primera tras la última).
	/// </summary>
	public void Interact()
	{
		PartirDialogo();

		// NOTA: WindowsVoice solo funciona en Windows. En la escena de RV (Android/visor) habrá que sustituirlo.
		WindowsVoice.speak(segmentos[step]);
		MostrarDialogo();
		if (segmentos.Length - 1 > step) step++;
		else step = 0;
	}

	/// <summary>
	/// Muestra la frase actual en el globo y lo oculta pasado un tiempo proporcional al número de palabras.
	/// </summary>
	public void MostrarDialogo()
	{
		Debug.Log("NPC dice: " + segmentos[step]);
		canvas.GetComponent<RawImage>().gameObject.SetActive(true);
		textoUI.text = segmentos[step];
		// NOTA: se escribe "\\" (una barra invertida), así que muestra "1\3". Seguramente querías "/".
		stepsTMP.text = (step + 1) + "\\" + segmentos.Length;
		CancelInvoke(nameof(OcultarDialogo));

		int numPalabras = segmentos[step].Split(' ').Length;
		// NOTA: el comentario original decía 0.3 s por palabra, pero el valor real es 0.37 s.
		float duracion = numPalabras * 0.37f;
		showingDialog = true;

		Invoke(nameof(OcultarDialogo), duracion);
	}

	/// <summary>Oculta el globo de texto.</summary>
	void OcultarDialogo()
	{
		if (textoUI != null)
			textoUI.text = "";
		canvas.GetComponent<RawImage>().gameObject.SetActive(false);
		showingDialog = false;
	}

	/// <summary>
	/// Divide textoDialogo en frases usando el punto como separador (cada frase conserva su punto).
	/// Si no hay ningún punto, usa el texto entero como una sola frase.
	/// </summary>
	// NOTA 1: la expresión [^.]+\. solo captura trozos que TERMINAN en punto. Si el texto acaba sin punto
	// ("Hola. Adiós") el último trozo se pierde, y los decimales ("3.5") se parten en dos.
	// NOTA 2: se vuelve a calcular en cada interacción. Se podría hacer una sola vez (y solo si cambia el texto).
	void PartirDialogo()
	{
		segmentos = Regex.Matches(textoDialogo, @"[^.]+\.")
					 .Cast<Match>()
					 .Select(m => m.Value.Trim())
					 .ToArray();

		if (segmentos.Length == 0)
			segmentos = new string[] { textoDialogo }; // si no hay puntos
	}

	public void SetDialogo(string nuevoDialogo)
	{
		textoDialogo = nuevoDialogo;
		step = 0;
	}

	#endregion
}