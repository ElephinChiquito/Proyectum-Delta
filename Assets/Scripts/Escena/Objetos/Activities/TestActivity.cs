using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controla una actividad tipo test dentro de Unity.
/// Muestra una pregunta con 4 opciones (A-D), colorea la respuesta
/// al pulsar un botón y avanza a la siguiente pregunta si se acierta.
/// <para/>
/// La primera "pregunta" siempre es "¿Comenzar el test?" (la añade Awake) y no se guarda en el JSON.
/// GeneradorDeEscena3D añade el resto con AddNewQuestion al crear la actividad.
/// </summary>
public class TestActivity : MonoBehaviour
{
	#region Referencias y estado

	// ---------- Referencias a objetos de la UI (se asignan desde el Inspector) ----------

	/// <summary>Botón de la opción A (índice 0).</summary>
	public GameObject buttonA;
	/// <summary>Botón de la opción B (índice 1).</summary>
	public GameObject buttonB;
	/// <summary>Botón de la opción C (índice 2).</summary>
	public GameObject buttonC;
	/// <summary>Botón de la opción D (índice 3).</summary>
	public GameObject buttonD;
	/// <summary>Objeto de texto donde se muestra el enunciado de la pregunta.</summary>
	public GameObject enunciado;

	// Array con todos los componentes de texto, en el mismo orden que
	// los índices de Pregunta (enunciado, A, B, C, D). Se rellena en Start().
	private GameObject[] componentes;

	// Lista con todas las preguntas del test.
	// NonSerialized: evita que Unity intente serializarla en el Inspector.
	[System.NonSerialized] public List<Pregunta> allQuestions;

	/// <summary>Índice (0-3) de la respuesta correcta de la pregunta que se está mostrando.</summary>
	public int currentAnswer;
	/// <summary>Índice de la pregunta actual dentro de la lista de preguntas.</summary>
	public int progress;

	// NOTA: estas constantes no se usan en ningún sitio (los botones pasan directamente 0-3 a AnswerWithWait).
	// Se pueden borrar o usarlas en el Inspector como documentación.
	const int resA = 0;
	const int resB = 1;
	const int resC = 2;
	const int resD = 3;

	/// <summary>Texto de la pregunta inicial. Se usa también para excluirla al guardar.</summary>
	// NOTA: está escrita en español fijo; no cambia con el idioma de la interfaz.
	public const string PREGUNTA_INICIAL = "¿Comenzar el test?";

	// true mientras se muestra el resultado; bloquea pulsaciones extra
	private bool esperando = false;
	// Confetti
	[SerializeField] public ParticleSystem confetti;

	#endregion

	#region Unity

	void Awake()
	{
		// Crear la lista y añadir la pregunta inicial (Sí / No, la correcta es la A)
		allQuestions = new List<Pregunta>();
		allQuestions.Add(new Pregunta(PREGUNTA_INICIAL, "Sí", "No", "", "", 0));
	}

	// Start se llama una vez, antes del primer Update, al crearse el MonoBehaviour
	void Start()
	{
		// Orden importante: debe coincidir con los índices de Pregunta
		// (0 = enunciado, 1 = A, 2 = B, 3 = C, 4 = D)
		componentes = new GameObject[] { enunciado, buttonA, buttonB, buttonC, buttonD };

		// Empezamos en la primera pregunta y con los botones en gris
		progress = 0;
		SetPregunta(0);
		Colorear(-1);
	}

	#endregion

	#region Gestión de preguntas

	/// <summary>
	/// Preguntas a guardar en el JSON, sin la pregunta inicial (la añade Awake).
	/// </summary>
	// NOTA: se excluye comparando el texto, así que una pregunta real con ese mismo enunciado también se perdería.
	public Pregunta[] PreguntasParaGuardar()
	{
		List<Pregunta> resultado = new List<Pregunta>();
		foreach (Pregunta p in allQuestions)
		{
			if (p.question != PREGUNTA_INICIAL)
				resultado.Add(p);
		}
		return resultado.ToArray();
	}

	/// <summary>
	/// Añade una pregunta nueva al final de la lista del test.
	/// </summary>
	/// <param name="pregunta">Texto del enunciado.</param>
	/// <param name="opcionA">Texto de la opción A.</param>
	/// <param name="opcionB">Texto de la opción B.</param>
	/// <param name="opcionC">Texto de la opción C (puede ir vacío).</param>
	/// <param name="opcionD">Texto de la opción D (puede ir vacío).</param>
	/// <param name="answerNumber">Índice de la respuesta correcta (0 = A, 1 = B, 2 = C, 3 = D).</param>
	public void AddNewQuestion
	(string pregunta, string opcionA, string opcionB,
	 string opcionC, string opcionD, int answerNumber)
	{
		allQuestions.Add(new Pregunta(
			pregunta, opcionA, opcionB, opcionC, opcionD, answerNumber
		));
	}

	/// <summary>
	/// Añade una pregunta nueva al final de la lista (versión con array de opciones, la que usa el generador).
	/// </summary>
	public void AddNewQuestion
	(string pregunta, string[] options, int answerNumber)
	{
		allQuestions.Add(new Pregunta(
			pregunta, options, answerNumber
		));
	}

	/// <summary>
	/// Elimina la pregunta que está en la posición indicada de la lista.
	/// </summary>
	/// <param name="i">Posición de la pregunta a eliminar (empieza en 0).</param>
	// NOTA: nadie la usa en los scripts que me has pasado. Cuidado: eliminar la posición 0 borra la pregunta inicial.
	public void EraseQuestion(int i)
	{
		allQuestions.RemoveAt(i);
	}

	/// <summary>
	/// Muestra en la UI la pregunta indicada (enunciado y 4 opciones)
	/// y guarda cuál es su respuesta correcta en <c>currentAnswer</c>.
	/// </summary>
	/// <param name="num">Posición de la pregunta en la lista (empieza en 0).</param>
	public void SetPregunta(int num)
	{
		progress = num;
		Pregunta preguntaActual = allQuestions[num];
		string[] options = preguntaActual.getOptions();

		// Actualizar los textos de los botones.
		// Recorre desde OPCIONA (1) hasta OPCIOND (4); las opciones están en options[0..3]
		// NOTA: si options tiene menos de 4 elementos, esto lanza IndexOutOfRange.
		for (int i = Pregunta.OPCIONA; i <= Pregunta.OPCIOND; i++)
		{
			componentes[i].GetComponentInChildren<TextMeshProUGUI>().SetText(options[i - 1]);
		}

		// Enunciado
		string question = preguntaActual.getQuestion();
		componentes[Pregunta.QUESTION].GetComponentInChildren<TextMeshProUGUI>().SetText(question);

		currentAnswer = preguntaActual.getcorrectAnswer();
	}

	#endregion

	#region Responder

	/// <summary>
	/// Método que deben llamar los botones (OnClick) al responder.
	/// Si ya hay una respuesta en curso, se ignora la pulsación.
	/// </summary>
	/// <param name="res">Opción pulsada: 0 = A, 1 = B, 2 = C, 3 = D.</param>
	// NOTA: una opción vacía ("") también se puede pulsar. Se podría desactivar el botón si su texto está vacío.
	public void AnswerWithWait(int res)
	{
		if (esperando) return;

		StartCoroutine(Answer(res));
	}

	/// <summary>
	/// Corrutina que procesa una respuesta: colorea los botones, espera
	/// 1 segundo y pasa a la siguiente pregunta si se ha acertado
	/// (si se falla, se repite la misma). Tras la última vuelve a la primera.
	/// </summary>
	/// <param name="res">Opción pulsada: 0 = A, 1 = B, 2 = C, 3 = D.</param>
	/// <returns>Enumerador de la corrutina (se usa con StartCoroutine).</returns>
	// NOTA: puede ser private; solo se usa desde AnswerWithWait.
	public IEnumerator Answer(int res)
	{
		esperando = true;

		Pregunta preguntaActual = allQuestions[progress];
		// Muestra verde/rojo según el acierto
		Colorear(res);
		// Dormir 1 segundo
		yield return new WaitForSeconds(1f);

		// Solo se avanza si se ha acertado; si no, se repite la misma pregunta.
		// El módulo hace que al terminar la última se vuelva a la primera.
		if (preguntaActual.getcorrectAnswer() == res)
		{
			progress = (progress + 1) % allQuestions.Count;
		}

		// Carga en pantalla la pregunta (nueva o la misma) y limpia colores
		SetPregunta(progress);
		// Celebrar responder todas
		if(progress == 0)
		{
			confetti.Play();
		}

		Colorear(-1);
		esperando = false;
	}

	/// <summary>
	/// Colorea los 4 botones según la respuesta dada:
	/// la correcta en verde, la pulsada (si es incorrecta) en rojo y el resto en gris.
	/// </summary>
	/// <param name="res">Opción pulsada (0-3), o -1 para dejar todos los botones en gris.</param>
	// NOTA: GetComponent<Image>() se ejecuta en cada llamada. Se pueden guardar las 4 imágenes una vez en Start.
	private void Colorear(int res)
	{
		GameObject[] botones = { buttonA, buttonB, buttonC, buttonD };

		for (int i = 0; i < botones.Length; i++)
		{
			Image imagen = botones[i].GetComponent<Image>();

			if (res == -1)
				imagen.color = Color.grey;

			else if (i == currentAnswer)
				imagen.color = Color.green;

			else if (i == res)
				imagen.color = Color.red;

			else
				imagen.color = Color.grey;
		}
	}

	public List<String> GetQuestionsList()
	{
		List<string> resultado = new List<string>();

		foreach (Pregunta p in PreguntasParaGuardar())
		{
			string pregunta = p.getQuestion();
			string respuesta = p.getOptions()[p.getcorrectAnswer()];

			resultado.Add(pregunta + ": " + respuesta);
		}

		return resultado;
	}

	#endregion

	/*
	Ejemplo de formato JSON que se podría usar para cargar actividades
	y objetos de la escena desde un fichero externo:

{
    "objects": [
        {
            "type": "tree",
            "position": { "x": 0, "y": 0, "z": 0 },
            "scale": 1,
            "rotation": "north",
            "physics": false
        },
        {
            "type": "npc",
            "position": { "x": 4, "y": 0, "z": 2 },
            "scale": 1,
            "rotation": "east",
            "dialog": "¡Hola! Acércate al panel para hacer el test.",
            "physics": true
        }
    ],
    "activity": {
		"type": "TestActivity",
		"position": { "x": 6, "y": 0, "z": 2 },
		"scale": 1,
		"rotation": "south",
		"physics": false,
		"questions": [
			{
				"question": "¿Qué absorben los árboles?",
				"options": ["Oxígeno", "Dióxido de carbono", "Helio", ""],
				"correctAnswer": 1
			},
			{
				"question": "¿Qué producen los árboles?",
				"options": ["Oxígeno", "Metano", "Hidrógeno", "Nitrógeno"],
				"correctAnswer": 0
			}
		]
	}
}

	*/
}